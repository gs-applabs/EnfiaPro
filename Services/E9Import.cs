using System.IO;
using System.IO.Compression;
using System.Xml;
using System.Globalization;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
namespace EnfiaPro.Services;

/// Εισαγωγή Ε9 από αρχείο Excel με τη διάταξη του εντύπου (Πίνακας 1 / Πίνακας 2 με αριθμημένες στήλες «(1) (27) (3)…»),
/// π.χ. αρχεία που παράγει η ίδια η εφαρμογή. Η εισαγωγή είναι μόνο ανάγνωση αρχείου – δεν επικοινωνεί με το myAADE.
public static class E9Import
{
    static readonly Regex NumCell = new(@"^\(\s*(\d+[α-γ]?)\s*\)$");

    internal const int MaxWorkbookBytes = 16 * 1024 * 1024;
    private const long MaxExpandedBytes = 64L * 1024 * 1024;
    private const int MaxRows = 20000;
    private const int MaxColumns = 256;
    private const int MaxSheets = 32;
    private const int MaxProperties = 20000;

    // Review the same immutable bytes before ClosedXML sees any untrusted XML.
    // E9 is a data-only exchange; formulas, embedded objects and external relationships
    // are not required by our own exporter and must never be evaluated or followed.
    private static MemoryStream ReadReviewedWorkbook(string path)
    {
        if (!Path.GetExtension(path).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Επιτρέπονται μόνο αρχεία .xlsx χωρίς μακροεντολές.");
        using var source = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (source.Length is <= 0 or > MaxWorkbookBytes)
            throw new InvalidDataException("Το βιβλίο Excel υπερβαίνει το όριο των 16 MB ή είναι κενό.");
        var bytes = new byte[MaxWorkbookBytes + 1];
        int count = source.ReadAtLeast(bytes, bytes.Length, false);
        if (count > MaxWorkbookBytes) throw new InvalidDataException("Το βιβλίο Excel υπερβαίνει το όριο.");
        var reviewed = new MemoryStream(bytes, 0, count, writable: false);
        try
        {
            using (var zip = new ZipArchive(reviewed, ZipArchiveMode.Read, leaveOpen: true))
            {
                if (zip.Entries.Count is < 1 or > 512) throw new InvalidDataException("Μη αποδεκτός αριθμός στοιχείων Excel.");
                long total = 0;
                var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var entry in zip.Entries)
                {
                    string name = entry.FullName;
                    if (name.Length > 512 || name.Contains('\\') || name.StartsWith('/') || name.Split('/').Any(p => p is "." or "..") ||
                        !names.Add(name) || name.Contains("vbaProject", StringComparison.OrdinalIgnoreCase) ||
                        name.StartsWith("xl/externalLinks/", StringComparison.OrdinalIgnoreCase) ||
                        name.StartsWith("xl/embeddings/", StringComparison.OrdinalIgnoreCase) ||
                        name.StartsWith("xl/activeX/", StringComparison.OrdinalIgnoreCase) ||
                        name.StartsWith("xl/connections", StringComparison.OrdinalIgnoreCase) ||
                        name.StartsWith("xl/queryTables/", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Μη επιτρεπόμενο ενεργό ή εξωτερικό περιεχόμενο Excel.");
                    if (entry.Length < 0 || entry.Length > MaxExpandedBytes - total)
                        throw new InvalidDataException("Υπερβολικό αποσυμπιεσμένο μέγεθος Excel.");
                    total += entry.Length;
                    if (!name.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) &&
                        !name.EndsWith(".rels", StringComparison.OrdinalIgnoreCase)) continue;
                    using var input = entry.Open();
                    using var reader = XmlReader.Create(input, new XmlReaderSettings
                    {
                        DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null,
                        MaxCharactersInDocument = MaxExpandedBytes, MaxCharactersFromEntities = 0
                    });
                    while (reader.Read())
                    {
                        if (reader.NodeType != XmlNodeType.Element) continue;
                        if (reader.LocalName == "definedName")
                        {
                            // Our own E9 exporter repeats header rows on printed pages.
                            // Permit only a local sheet's literal row range, never named formulas,
                            // external workbooks, functions or user-defined calculation names.
                            // ClosedXML 0.105.1 emits relative row literals (3:5); Excel may use $3:$5.
                            if (reader.GetAttribute("name") != "_xlnm.Print_Titles")
                                throw new InvalidDataException("Μη επιτρεπόμενο καθορισμένο όνομα Excel.");
                            using var subtree = reader.ReadSubtree();
                            subtree.Read();
                            string range = subtree.ReadElementContentAsString();
                            if (range.Length > 512 || !Regex.IsMatch(range,
                                @"\A(?:'(?:[^'\[\]\r\n]|'')+'|[\p{L}\p{N}_ -]+)!\$?[1-9][0-9]{0,6}:\$?[1-9][0-9]{0,6}\z",
                                RegexOptions.CultureInvariant))
                                throw new InvalidDataException("Μη επιτρεπόμενη περιοχή εκτύπωσης.");
                            continue;
                        }
                        if (reader.LocalName is "f" or "formula" or "formula1" or "formula2" ||
                            string.Equals(reader.GetAttribute("TargetMode"), "External", StringComparison.OrdinalIgnoreCase) ||
                            (reader.GetAttribute("ContentType")?.Contains("macroEnabled", StringComparison.OrdinalIgnoreCase) ?? false))
                            throw new InvalidDataException("Το Ε9 δεν δέχεται τύπους, εξωτερικές συνδέσεις ή μακροεντολές.");
                    }
                }
            }
            reviewed.Position = 0;
            return reviewed;
        }
        catch { reviewed.Dispose(); throw; }
    }

    public static E9ImportResult FromExcel(string path)
    {
        var warn = new List<string>(); var dec = new E9Declaration { Source = Path.GetFileName(path) };
        using var reviewed = ReadReviewedWorkbook(path);
        using var wb = new XLWorkbook(reviewed);
        if (wb.Worksheets.Count > MaxSheets) throw new InvalidDataException("Πάρα πολλά φύλλα Excel.");
        foreach (var sheet in wb.Worksheets)
            if ((sheet.LastRowUsed()?.RowNumber() ?? 0) > MaxRows ||
                (sheet.LastColumnUsed()?.ColumnNumber() ?? 0) > MaxColumns)
                throw new InvalidDataException("Το φύλλο Ε9 υπερβαίνει τα επιτρεπόμενα όρια γραμμών/στηλών.");
        var t1 = E9Excel.Table1.Select(c => c.No).ToArray(); var t2 = E9Excel.Table2.Select(c => c.No).ToArray();
        foreach (var ws in wb.Worksheets)
        {
            var (row, col, nums) = FindNumberRow(ws);
            if (row == 0) { ReadPage1(ws, dec); continue; }
            bool is1 = nums.SequenceEqual(t1), is2 = nums.SequenceEqual(t2);
            if (!is1 && !is2) { warn.Add($"Φύλλο «{ws.Name}»: η διάταξη στηλών δεν αντιστοιχεί στον Πίνακα 1 ({t1.Length} στήλες) ούτε στον Πίνακα 2 ({t2.Length}) – αγνοήθηκε."); continue; }
            int last = ws.LastRowUsed()?.RowNumber() ?? row;
            for (int r = row + 1; r <= last; r++)
            {
                var cells = new string[nums.Length]; bool any = false;
                for (int k = 0; k < nums.Length; k++) { cells[k] = Cell(ws.Cell(r, col + k)); if (cells[k] != "") any = true; }
                if (!any) continue;
                if (dec.Properties.Count >= MaxProperties) throw new InvalidDataException("Υπερβολικά πολλές εγγραφές Ε9.");
                ValidateNumericCells(cells, is1, ws.Name, r, col);
                if (is2) ValidateFieldAreaRepresentation(cells, ws.Name, r);
                dec.Properties.Add(is1 ? E9Rows.FromRow1(cells) : E9Rows.FromRow2(cells));
            }
        }
        if (dec.Properties.Count == 0) warn.Add("Δεν βρέθηκαν γραμμές ακινήτων στο αρχείο.");
        if (dec.Year == 0) { dec.Year = DateTime.Now.Year - 1; warn.Add($"Δεν βρέθηκε έτος δήλωσης· χρησιμοποιήθηκε το {dec.Year} – διορθώστε το αν χρειάζεται."); }
        return new E9ImportResult(dec, warn);
    }

    // These are exactly the numeric fields consumed by E9Rows, not a tax-law
    // validation. Reject the entire import before returning a partial declaration.
    private static void ValidateNumericCells(string[] cells, bool table1, string sheet, int row, int firstColumn)
    {
        int[] columns = table1 ? new[] { 14, 20, 21, 22, 23, 25, 28, 29, 31 }
                               : new[] { 8, 11, 12, 13, 14, 15, 16, 17, 21, 24 };
        foreach (var k in columns)
        {
            if (!E9Rows.TryParseNum(cells[k], out var value) ||
                (table1 && (k == 14 || k == 23) && (value != Math.Truncate(value) || value < int.MinValue || value > int.MaxValue)))
                throw new InvalidDataException($"Φύλλο «{sheet}», γραμμή {row}, στήλη {firstColumn + k}: μη αποδεκτός αριθμός. Διορθώστε το αρχείο πριν από την εισαγωγή.");
        }
    }

    // The current property model and exporter represent only one area category
    // per field row. Reject unsupported rows instead of silently dropping areas
    // or inventing a tax allocation. This is a data fidelity check, not a law rule.
    private static void ValidateFieldAreaRepresentation(string[] cells, string sheet, int row)
    {
        int populated = 0;
        for (int k = 11; k <= 17; k++)
        {
            if (!E9Rows.TryParseNum(cells[k], out var area))
                throw new InvalidDataException($"Φύλλο «{sheet}», γραμμή {row}: μη αποδεκτή επιφάνεια.");
            if (area < 0 || (area > 0 && ++populated > 1))
                throw new InvalidDataException($"Φύλλο «{sheet}», γραμμή {row}: η τρέχουσα μορφή ακινήτου δεν μπορεί να αναπαραστήσει τις επιφάνειες χωρίς απώλεια στοιχείων. Η εισαγωγή ακυρώθηκε· διατηρήστε το αρχικό Ε9 για έλεγχο.");
        }
    }

    static string Cell(IXLCell c)
    {
        if (c.HasFormula) throw new InvalidDataException("Δεν επιτρέπονται τύποι στα δεδομένα Ε9.");
        if (c.IsEmpty()) return "";
        var s = c.DataType == XLDataType.Number ? GreekNumber.Format(c.GetDouble()) : c.GetString();
        return (s ?? "").Trim();
    }

    static (int Row, int Col, string[] Nums) FindNumberRow(IXLWorksheet ws)
    {
        int lastRow = Math.Min(ws.LastRowUsed()?.RowNumber() ?? 0, 40);
        for (int r = 1; r <= lastRow; r++)
        {
            int lastCol = ws.Row(r).LastCellUsed()?.Address.ColumnNumber ?? 0;
            var list = new List<(int c, string n)>();
            for (int c = 1; c <= lastCol; c++) { var m = NumCell.Match(Cell(ws.Cell(r, c))); if (m.Success) list.Add((c, m.Groups[1].Value)); }
            if (list.Count >= 8 && list[^1].c - list[0].c == list.Count - 1) return (r, list[0].c, list.Select(x => x.n).ToArray());
        }
        return (0, 0, Array.Empty<string>());
    }

    static void ReadPage1(IXLWorksheet ws, E9Declaration d)
    {
        int lastRow = Math.Min(ws.LastRowUsed()?.RowNumber() ?? 0, 60);
        for (int r = 1; r <= lastRow; r++)
        {
            int lastCol = ws.Row(r).LastCellUsed()?.Address.ColumnNumber ?? 0;
            for (int c = 1; c <= lastCol; c++)
            {
                var t = Cell(ws.Cell(r, c));
                var m = Regex.Match(t, @"έτους\s+(\d{4})");
                if (m.Success && d.Year == 0) d.Year = int.Parse(m.Groups[1].Value);
                if (t is "ΑΡΧΙΚΗ" or "ΤΡΟΠΟΠΟΙΗΤΙΚΗ" or "ΜΕ ΕΠΙΦΥΛΑΞΗ")
                {
                    var below = Cell(ws.Cell(r + 1, c));
                    if (below.Equals("Χ", StringComparison.OrdinalIgnoreCase) || below.Equals("X", StringComparison.OrdinalIgnoreCase))
                        d.Kind = t == "ΑΡΧΙΚΗ" ? "Αρχική" : t == "ΤΡΟΠΟΠΟΙΗΤΙΚΗ" ? "Τροποποιητική" : "Με επιφύλαξη";
                }
                if (t == "ΑΦΜ" && d.Afm == "")
                {
                    int surC = 0, nameC = 0, patC = 0;
                    for (int k = 1; k <= lastCol; k++)
                    { var h = Cell(ws.Cell(r, k)); if (h.StartsWith("ΕΠΩΝΥΜΟ ή")) surC = k; else if (h == "ΟΝΟΜΑ") nameC = k; else if (h == "ΠΑΤΡΩΝΥΜΟ") patC = k; }
                    if (surC > 0)
                    {
                        d.Afm = Cell(ws.Cell(r + 1, c)).TrimStart('\''); d.Surname = Cell(ws.Cell(r + 1, surC));
                        d.Name = nameC > 0 ? Cell(ws.Cell(r + 1, nameC)) : ""; d.Patronymic = patC > 0 ? Cell(ws.Cell(r + 1, patC)) : "";
                    }
                }
                if (t.StartsWith("ΣΗΜΕΙΩΣΕΙΣ ΦΟΡΟΛΟΓΟΥΜΕΝΟΥ")) d.Notes = Cell(ws.Cell(r + 1, c));
            }
        }
    }
}
