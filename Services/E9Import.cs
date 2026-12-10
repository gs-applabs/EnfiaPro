using System.IO;
using System.IO.Compression;
using System.Globalization;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
namespace EnfiaPro.Services;

/// Εισαγωγή Ε9 από αρχείο Excel με τη διάταξη του εντύπου (Πίνακας 1 / Πίνακας 2 με αριθμημένες στήλες «(1) (27) (3)…»),
/// π.χ. αρχεία που παράγει η ίδια η εφαρμογή. Η εισαγωγή είναι μόνο ανάγνωση αρχείου – δεν επικοινωνεί με το myAADE.
public static class E9Import
{
    static readonly Regex NumCell = new(@"^\(\s*(\d+[α-γ]?)\s*\)$");

    // Limit untrusted workbook processing before ClosedXML materializes cells.
    private const long MaxFileBytes = 32L * 1024 * 1024;
    private const long MaxExpandedBytes = 128L * 1024 * 1024;
    private const int MaxSheets = 32, MaxRows = 20000, MaxColumns = 256, MaxProperties = 20000;
    internal static void ValidateWorkbookArchive(Stream stream)
    {
        if (stream.Length is <= 0 or > MaxFileBytes)
            throw new InvalidDataException("Μη αποδεκτό μέγεθος αρχείου Ε9.");
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
        if (zip.Entries.Count is < 1 or > 2048) throw new InvalidDataException("Μη αποδεκτή δομή αρχείου Ε9.");
        long total = 0;
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in zip.Entries)
        {
            if (entry.FullName.Length > 512 || !names.Add(entry.FullName) ||
                entry.Length < 0 || entry.Length > MaxExpandedBytes - total)
                throw new InvalidDataException("Υπερβολικά μεγάλο ή διπλό περιεχόμενο Ε9.");
            total += entry.Length;
            if (entry.FullName.StartsWith("xl/externalLinks/", StringComparison.OrdinalIgnoreCase) ||
                entry.FullName.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Δεν επιτρέπονται μακροεντολές ή εξωτερικές συνδέσεις στο Ε9.");
        }
    }

    public static E9ImportResult FromExcel(string path)
    {
        var warn = new List<string>(); var dec = new E9Declaration { Source = Path.GetFileName(path) };
        using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        ValidateWorkbookArchive(input);
        input.Position = 0;
        using var wb = new XLWorkbook(input);
        if (wb.Worksheets.Count > MaxSheets) throw new InvalidDataException("Υπερβολικά πολλά φύλλα Ε9.");
        var t1 = E9Excel.Table1.Select(c => c.No).ToArray(); var t2 = E9Excel.Table2.Select(c => c.No).ToArray();
        foreach (var ws in wb.Worksheets)
        {
            if ((ws.LastRowUsed()?.RowNumber() ?? 0) > MaxRows ||
                (ws.LastColumnUsed()?.ColumnNumber() ?? 0) > MaxColumns)
                throw new InvalidDataException("Υπερβολικές διαστάσεις φύλλου Ε9.");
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
                dec.Properties.Add(is1 ? E9Rows.FromRow1(cells) : E9Rows.FromRow2(cells));
            }
        }
        if (dec.Properties.Count == 0) warn.Add("Δεν βρέθηκαν γραμμές ακινήτων στο αρχείο.");
        if (dec.Year == 0) { dec.Year = DateTime.Now.Year - 1; warn.Add($"Δεν βρέθηκε έτος δήλωσης· χρησιμοποιήθηκε το {dec.Year} – διορθώστε το αν χρειάζεται."); }
        return new E9ImportResult(dec, warn);
    }

    static string Cell(IXLCell c)
    {
        // A tax declaration import consumes literal values, never evaluates formulas.
        if (c.HasFormula) throw new InvalidDataException("Το Ε9 περιέχει τύπο Excel. Επικολλήστε πρώτα μόνο τις τιμές.");
        if (c.IsEmpty()) return "";
        var s = c.DataType == XLDataType.Number ? c.GetDouble().ToString(CultureInfo.InvariantCulture) : c.GetString();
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
