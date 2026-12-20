using ClosedXML.Excel;
using EnfiaPro.Models;
namespace EnfiaPro.Services;

/// Στοιχεία της πρώτης σελίδας του εντύπου Ε9 (Α.1035/2023).
public class E9Header
{
    public string Doy { get; set; } = "";               // Προς τον Προϊστάμενο της Δ.Ο.Υ.
    public string Year { get; set; } = "";              // έτος δήλωσης (μεταβολές από 1/1 έως 31/12 του έτους)
    public string Kind { get; set; } = "Αρχική";        // Αρχική | Τροποποιητική | Με επιφύλαξη
    public string DeclarationNumber { get; set; } = ""; // συμπληρώνεται από την υπηρεσία
    public string Name { get; set; } = "";              // όνομα υπόχρεου
    public string Patronymic { get; set; } = "";
    public string LegalType { get; set; } = "";         // είδος/κατηγορία νομικού προσώπου
    public string Notes { get; set; } = "";             // σημειώσεις φορολογούμενου
    public string RepCapacity { get; set; } = ""; public string RepAfm { get; set; } = ""; public string RepSurname { get; set; } = "";
    public string RepName { get; set; } = ""; public string RepPatronymic { get; set; } = ""; public string RepId { get; set; } = "";
}

/// Εξαγωγή σε Excel με τη μορφή του εντύπου Ε9 της ΑΑΔΕ: σελίδα 1 (στοιχεία υπόχρεου), Πίνακας 1 (οικόπεδα και κτίσματα, 40 στήλες),
/// Πίνακας 2 (γήπεδα, 33 στήλες) με την αρίθμηση στηλών του επίσημου υποδείγματος, και φύλλο οδηγιών/κωδικών.
/// ΔΕΝ αποτελεί αρχείο υποβολής· η υποβολή γίνεται μόνο από το myAADE/myPROPERTY.
public static class E9Excel
{
    static readonly XLColor Head = XLColor.FromHtml("#D9D9D9");

    // ---- Πίνακας 1: (αριθμός στήλης στο έντυπο, τίτλος, ομάδα) με τη σειρά του εντύπου ----
    public static readonly (string No, string Title, string Group)[] Table1 =
    {
        ("1", "ΑΡΙΘΜΟΣ ΤΑΥΤΟΤΗΤΑΣ ΑΚΙΝΗΤΟΥ (*)", ""), ("27", "ΚΑΕΚ / Κωδ. ακινήτου", ""),
        ("3", "ΝΟΜΟΣ", "ΔΙΕΥΘΥΝΣΗ ΑΚΙΝΗΤΟΥ"), ("4", "ΔΗΜΟΣ ή ΚΟΙΝΟΤΗΤΑ", "ΔΙΕΥΘΥΝΣΗ ΑΚΙΝΗΤΟΥ"), ("4α", "ΔΗΜΟΤΙΚΟ ή ΚΟΙΝΟΤΙΚΟ ΔΙΑΜΕΡΙΣΜΑ", "ΔΙΕΥΘΥΝΣΗ ΑΚΙΝΗΤΟΥ"),
        ("5", "ΟΔΟΣ - ΑΡΙΘΜΟΣ", "ΔΙΕΥΘΥΝΣΗ ΑΚΙΝΗΤΟΥ"), ("25", "Τ.Κ.", "ΔΙΕΥΘΥΝΣΗ ΑΚΙΝΗΤΟΥ"),
        ("6", "Π.", "ΥΠΟΛΟΙΠΟΙ ΔΡΟΜΟΙ ΟΙΚΟΔΟΜΙΚΟΥ ΤΕΤΡΑΓΩΝΟΥ - ΠΡΟΣΟΨΕΙΣ"), ("7", "ΟΔΟΣ", "ΥΠΟΛΟΙΠΟΙ ΔΡΟΜΟΙ ΟΙΚΟΔΟΜΙΚΟΥ ΤΕΤΡΑΓΩΝΟΥ - ΠΡΟΣΟΨΕΙΣ"),
        ("6", "Π.", "ΥΠΟΛΟΙΠΟΙ ΔΡΟΜΟΙ ΟΙΚΟΔΟΜΙΚΟΥ ΤΕΤΡΑΓΩΝΟΥ - ΠΡΟΣΟΨΕΙΣ"), ("7", "ΟΔΟΣ", "ΥΠΟΛΟΙΠΟΙ ΔΡΟΜΟΙ ΟΙΚΟΔΟΜΙΚΟΥ ΤΕΤΡΑΓΩΝΟΥ - ΠΡΟΣΟΨΕΙΣ"),
        ("6", "Π.", "ΥΠΟΛΟΙΠΟΙ ΔΡΟΜΟΙ ΟΙΚΟΔΟΜΙΚΟΥ ΤΕΤΡΑΓΩΝΟΥ - ΠΡΟΣΟΨΕΙΣ"), ("7", "ΟΔΟΣ", "ΥΠΟΛΟΙΠΟΙ ΔΡΟΜΟΙ ΟΙΚΟΔΟΜΙΚΟΥ ΤΕΤΡΑΓΩΝΟΥ - ΠΡΟΣΟΨΕΙΣ"),
        ("6", "Π.", "ΥΠΟΛΟΙΠΟΙ ΔΡΟΜΟΙ ΟΙΚΟΔΟΜΙΚΟΥ ΤΕΤΡΑΓΩΝΟΥ - ΠΡΟΣΟΨΕΙΣ"),
        ("28", "ΠΛΗΘΟΣ ΠΡΟΣΟΨΕΩΝ", ""), ("8", "ΑΡΙΘΜΟΣ ΟΙΚΟΔΟΜΙΚΟΥ ΤΕΤΡΑΓΩΝΟΥ", ""), ("26", "ΕΝΔΕΙΞΗ ΑΠΑΑ", ""), ("9", "ΚΑΤΗΓΟΡΙΑ ΑΚΙΝΗΤΟΥ", ""),
        ("10", "ΕΙΔΙΚΩΝ ΣΥΝΘΗΚΩΝ", ""), ("11", "ΟΡΟΦΟΣ", ""),
        ("12", "ΚΥΡΙΟΙ ΧΩΡΟΙ", "ΚΤΙΣΜΑ - ΕΠΙΦΑΝΕΙΑ (τ.μ.)"), ("13", "ΒΟΗΘΗΤΙΚΟΙ ΧΩΡΟΙ", "ΚΤΙΣΜΑ - ΕΠΙΦΑΝΕΙΑ (τ.μ.)"),
        ("29", "ΜΗΚΟΣ ΠΡΟΣΟΨΗΣ", "ΚΤΙΣΜΑ"), ("14", "ΕΤΟΣ ΚΑΤΑΣΚΕΥΗΣ", "ΚΤΙΣΜΑ"), ("15", "ΕΙΔΟΣ ΔΙΚΑΙΩΜΑΤΟΣ", "ΚΤΙΣΜΑ"), ("16", "ΠΟΣΟΣΤΟ ΣΥΝΙΔΙΟΚΤΗΣΙΑΣ", "ΚΤΙΣΜΑ"),
        ("17", "ΕΤΟΣ ΓΕΝ. ΕΠΙΚΑΡΠΩΤΗ", "ΚΤΙΣΜΑ"), ("34", "ΑΦΜ ΕΠΙΚΑΡΠΩΤΗ", "ΚΤΙΣΜΑ"),
        ("18", "ΕΠΙΦΑΝΕΙΑ", "ΟΙΚΟΠΕΔΟ"), ("29", "ΜΗΚΟΣ ΠΡΟΣΟΨΗΣ", "ΟΙΚΟΠΕΔΟ"), ("19", "ΕΙΔΟΣ ΔΙΚΑΙΩΜΑΤΟΣ", "ΟΙΚΟΠΕΔΟ"), ("20", "ΠΟΣΟΣΤΟ ΣΥΝΙΔΙΟΚΤΗΣΙΑΣ", "ΟΙΚΟΠΕΔΟ"),
        ("21", "ΕΤΟΣ ΓΕΝ. ΕΠΙΚΑΡΠΩΤΗ", "ΟΙΚΟΠΕΔΟ"), ("35", "ΑΦΜ ΕΠΙΚΑΡΠΩΤΗ", "ΟΙΚΟΠΕΔΟ"),
        ("22", "ΣΥΝΟΛΙΚΗ ΕΠΙΦΑΝΕΙΑ ΚΤΙΣΜΑΤΩΝ ΣΤΟ ΟΙΚΟΠΕΔΟ", ""), ("30", "ΤΟ ΑΚΙΝΗΤΟ ΕΙΝΑΙ ΗΛΕΚΤΡΟΔΟΤΟΥΜΕΝΟ", ""),
        ("31", "ΑΡΙΘΜΟΣ ΠΑΡΟΧΗΣ ΗΛΕΚΤΡΙΚΟΥ / ΕΡΓΟΤΑΞΙΑΚΟΥ ΡΕΥΜΑΤΟΣ", ""), ("32", "ΕΙΔΙΚΗ ΚΑΤΗΓΟΡΙΑ", ""), ("33", "ΧΡΗΣΗ ΚΤΙΣΜΑΤΟΣ / ΟΙΚΟΠΕΔΟΥ", ""), ("24", "ΚΩΔΙΚΟΣ ΜΕΤΑΒΟΛΗΣ", "")
    };

    // ---- Πίνακας 2 (γήπεδα) ----
    public static readonly (string No, string Title, string Group)[] Table2 =
    {
        ("1", "ΑΡΙΘΜΟΣ ΤΑΥΤΟΤΗΤΑΣ ΑΚΙΝΗΤΟΥ", ""), ("27", "ΚΑΕΚ / Κωδ. ακινήτου", ""),
        ("3", "ΝΟΜΟΣ", "ΔΙΕΥΘΥΝΣΗ ΑΚΙΝΗΤΟΥ"), ("4", "ΔΗΜΟΣ ή ΚΟΙΝΟΤΗΤΑ", "ΔΙΕΥΘΥΝΣΗ ΑΚΙΝΗΤΟΥ"), ("4α", "ΔΗΜΟΤΙΚΟ ή ΚΟΙΝΟΤΙΚΟ ΔΙΑΜΕΡΙΣΜΑ", "ΔΙΕΥΘΥΝΣΗ ΑΚΙΝΗΤΟΥ"),
        ("5", "ΟΔΟΣ - ΑΡΙΘΜΟΣ ή ΘΕΣΗ", "ΔΙΕΥΘΥΝΣΗ ΑΚΙΝΗΤΟΥ"), ("25", "Τ.Κ.", "ΔΙΕΥΘΥΝΣΗ ΑΚΙΝΗΤΟΥ"),
        ("6", "Η ΕΔΑΦΙΚΗ ΕΚΤΑΣΗ ΕΧΕΙ ΠΡΟΣΟΨΗ ΣΕ ΟΔΟ", ""), ("7", "ΑΠΟΣΤΑΣΗ ΑΠΟ ΘΑΛΑΣΣΑ (μέχρι 800 μ.)", ""),
        ("8", "Η ΕΔΑΦΙΚΗ ΕΚΤΑΣΗ ΕΙΝΑΙ ΑΠΑΛΛΟΤΡΙΩΤΕΑ", ""), ("9", "Η ΕΔΑΦΙΚΗ ΕΚΤΑΣΗ ΕΙΝΑΙ ΑΡΔΕΥΟΜΕΝΗ", ""),
        ("10", "ΜΟΝΟΕΤΗΣ ΚΑΛΛΙΕΡΓΕΙΑ", "ΕΠΙΦΑΝΕΙΑ ΣΕ ΤΕΤΡΑΓΩΝΙΚΑ ΜΕΤΡΑ"), ("11", "ΕΛΙΕΣ (ΠΟΛΥΕΤΗΣ ΚΑΛΛΙΕΡΓΕΙΑ)", "ΕΠΙΦΑΝΕΙΑ ΣΕ ΤΕΤΡΑΓΩΝΙΚΑ ΜΕΤΡΑ"),
        ("12", "ΛΟΙΠΕΣ ΔΕΝΔΡΟΚΑΛΛΙΕΡΓΕΙΕΣ (ΠΟΛΥΕΤΗΣ ΚΑΛΛΙΕΡΓΕΙΑ)", "ΕΠΙΦΑΝΕΙΑ ΣΕ ΤΕΤΡΑΓΩΝΙΚΑ ΜΕΤΡΑ"),
        ("13", "ΒΟΣΚΟΤΟΠΟΣ / ΧΕΡΣΕΣ ΜΗ ΚΑΛΛΙΕΡΓΗΣΙΜΕΣ ΕΚΤΑΣΕΙΣ", "ΕΠΙΦΑΝΕΙΑ ΣΕ ΤΕΤΡΑΓΩΝΙΚΑ ΜΕΤΡΑ"), ("14", "ΔΑΣΙΚΗ ΕΚΤΑΣΗ", "ΕΠΙΦΑΝΕΙΑ ΣΕ ΤΕΤΡΑΓΩΝΙΚΑ ΜΕΤΡΑ"),
        ("15", "ΜΕΤΑΛΛΕΥΤΙΚΗ ή ΛΑΤΟΜΙΚΗ", "ΕΠΙΦΑΝΕΙΑ ΣΕ ΤΕΤΡΑΓΩΝΙΚΑ ΜΕΤΡΑ"), ("16", "ΥΠΑΙΘΡΙΑ ΕΚΘΕΣΗ ή ΧΩΡΟΣ ΣΤΑΘΜΕΥΣΗΣ", "ΕΠΙΦΑΝΕΙΑ ΣΕ ΤΕΤΡΑΓΩΝΙΚΑ ΜΕΤΡΑ"),
        ("17α", "ΚΑΤΟΙΚΙΕΣ", "ΕΠΙΦΑΝΕΙΑ ΚΤΙΣΜΑΤΩΝ ΠΟΥ ΒΡΙΣΚΟΝΤΑΙ ΣΤΟ ΑΓΡΟΤΕΜΑΧΙΟ ΚΑΙ ΕΙΝΑΙ"), ("17β", "ΑΠΟΘΗΚΕΣ - ΓΕΩΡΓΙΚΑ ΚΤΙΣΜΑΤΑ", "ΕΠΙΦΑΝΕΙΑ ΚΤΙΣΜΑΤΩΝ ΠΟΥ ΒΡΙΣΚΟΝΤΑΙ ΣΤΟ ΑΓΡΟΤΕΜΑΧΙΟ ΚΑΙ ΕΙΝΑΙ"),
        ("17γ", "ΕΠΑΓΓΕΛΜΑΤΙΚΑ ή ΕΙΔΙΚΑ ΚΤΙΡΙΑ", "ΕΠΙΦΑΝΕΙΑ ΚΤΙΣΜΑΤΩΝ ΠΟΥ ΒΡΙΣΚΟΝΤΑΙ ΣΤΟ ΑΓΡΟΤΕΜΑΧΙΟ ΚΑΙ ΕΙΝΑΙ"),
        ("17", "ΣΥΝΟΛΙΚΗ ΕΠΙΦΑΝΕΙΑ ΚΤΙΣΜΑΤΩΝ ΠΟΥ ΒΡΙΣΚΟΝΤΑΙ ΣΤΟ ΓΗΠΕΔΟ", ""), ("29", "ΕΙΔΙΚΕΣ ΧΡΗΣΕΙΣ ΓΗΣ", ""),
        ("18", "ΕΙΔΟΣ ΔΙΚΑΙΩΜΑΤΟΣ", ""), ("19", "ΠΟΣΟΣΤΟ ΣΥΝΙΔΙΟΚΤΗΣΙΑΣ", ""), ("20", "ΕΤΟΣ ΓΕΝ. ΕΠΙΚΑΡΠΩΤΗ", ""), ("30", "ΑΦΜ ΕΠΙΚΑΡΠΩΤΗ", ""),
        ("23", "ΤΟ ΑΚΙΝΗΤΟ ΕΙΝΑΙ ΗΛΕΚΤΡΟΔΟΤΟΥΜΕΝΟ", ""), ("24", "ΑΡΙΘΜΟΣ ΠΑΡΟΧΗΣ ΗΛΕΚΤΡΙΚΟΥ / ΕΡΓΟΤΑΞΙΑΚΟΥ ΡΕΥΜΑΤΟΣ", ""),
        ("26", "ΕΙΔΙΚΗ ΚΑΤΗΓΟΡΙΑ", ""), ("28", "ΧΡΗΣΗ ΓΗΠΕΔΟΥ", ""), ("22", "ΚΩΔΙΚΟΣ ΜΕΤΑΒΟΛΗΣ", "")
    };

    // ---------- δημιουργία γραμμών δεδομένων ----------
    /// Κεφαλαία χωρίς τόνους, όπως συμπληρώνονται τα στοιχεία στο Ε9 («με κεφαλαία»).
    public static string Caps(string? t)   // κεφαλαία χωρίς τόνους (όπως στο έντυπο Ε9)
    {
        if (string.IsNullOrEmpty(t)) return "";
        var d = t.Normalize(System.Text.NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder();
        foreach (var ch in d) if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark) sb.Append(ch);
        return sb.ToString().Normalize(System.Text.NormalizationForm.FormC).ToUpperInvariant();
    }

    static string Pct(double v) => v.ToString("0.00000", System.Globalization.CultureInfo.GetCultureInfo("el-GR"));
    static string Num(double v) => v == 0 ? "" : v.ToString("0.00", System.Globalization.CultureInfo.GetCultureInfo("el-GR"));
    static string YesNo(bool v) => v ? "ΝΑΙ" : "ΟΧΙ";
    static string X(bool v) => v ? "Χ" : "";

    public static string EffectiveCategory(PropertyItem p) =>
        !string.IsNullOrWhiteSpace(p.CategoryCode) ? p.CategoryCode : p.Kind == PropKind.Land ? "4" : "1";
    public static string EffectiveFloor(PropertyItem p) => !string.IsNullOrWhiteSpace(p.FloorCode) ? p.FloorCode : E9Codes.DefaultFloorCode(p.Floor);
    public static string EffectiveSpecialCondition(PropertyItem p) => !string.IsNullOrWhiteSpace(p.SpecialConditionCode) ? p.SpecialConditionCode : p.Unfinished ? "99" : "";
    public static string EffectiveRight(PropertyItem p) => string.IsNullOrWhiteSpace(p.RightCode) ? "1" : p.RightCode;
    public static string EffectiveUse(PropertyItem p) => string.IsNullOrWhiteSpace(p.UseCode) ? "1" : p.UseCode;
    public static string EffectiveChange(PropertyItem p) => string.IsNullOrWhiteSpace(p.ChangeCode) ? "1" : p.ChangeCode;

    /// 40 κελιά του Πίνακα 1 για ένα κτίσμα ή οικόπεδο.
    public static string[] Row1(PropertyItem p)
    {
        bool bld = p.Kind == PropKind.Building, plot = p.Kind == PropKind.Land;
        bool hasStreet = !string.IsNullOrWhiteSpace(p.Street) && p.Frontage != Frontage.None;
        int fronts = p.Frontage == Frontage.None ? 0 : p.Frontage == Frontage.One ? 1 : 2;
        var others = new[] { p.Street2, p.Street3, p.Street4 };
        bool right2 = EffectiveRight(p) == "2";
        var c = new string[40]; for (int i = 0; i < 40; i++) c[i] = "";
        c[0] = p.Atak; c[1] = p.Kaek; c[2] = Caps(p.Unit); c[3] = Caps(p.Municipality); c[4] = Caps(p.Community); c[5] = Caps(p.Street); c[6] = p.PostalCode;
        c[7] = X(hasStreet);
        for (int k = 0; k < 3; k++) { c[8 + 2 * k] = Caps(others[k]); c[9 + 2 * k] = X(!string.IsNullOrWhiteSpace(others[k])); }
        c[14] = fronts.ToString(); c[15] = p.BlockNumber; c[16] = plot ? p.ApaaCode : ""; c[17] = EffectiveCategory(p); c[18] = EffectiveSpecialCondition(p);
        c[19] = bld ? EffectiveFloor(p) : "";
        if (bld)
        {
            c[20] = Num(p.Area); c[21] = Num(p.AuxArea); c[22] = Num(p.FrontLength); c[23] = p.BuildYear > 0 ? p.BuildYear.ToString() : "";
            c[24] = EffectiveRight(p); c[25] = Pct(p.OwnershipPct); c[26] = right2 ? p.UsufructYear : ""; c[27] = right2 ? p.UsufructAfm : "";
            c[35] = YesNo(p.Electrified);
        }
        else if (plot)
        {
            c[28] = Num(p.Area); c[29] = Num(p.FrontLength); c[30] = EffectiveRight(p); c[31] = Pct(p.OwnershipPct); c[32] = right2 ? p.UsufructYear : ""; c[33] = right2 ? p.UsufructAfm : "";
        }
        c[36] = p.PowerSupplyNo; c[37] = p.SpecialCategoryCode; c[38] = EffectiveUse(p); c[39] = EffectiveChange(p);
        return c;
    }

    /// 33 κελιά του Πίνακα 2 για ένα γήπεδο.
    public static string[] Row2(PropertyItem p)
    {
        var c = new string[Table2.Length]; for (int i = 0; i < c.Length; i++) c[i] = "";
        c[0] = p.Atak; c[1] = p.Kaek; c[2] = Caps(p.Unit); c[3] = Caps(p.Municipality); c[4] = Caps(p.Community); c[5] = Caps(p.Street); c[6] = p.PostalCode;
        c[7] = p.FieldRoadCode; c[8] = p.FieldSeaDistance > 0 ? p.FieldSeaDistance.ToString("0") : ""; c[9] = X(p.FieldExpropriated); c[10] = X(p.FieldIrrigated);
        int idx = int.TryParse(p.FieldAreaType, out var col) && col is >= 10 and <= 16 ? 11 + (col - 10) : -1;   // στήλες 10–16 → c[11..17]
        if (p.E9FieldAreas is { } areas)
        {
            if (areas.Length != 7 || areas.Any(a => a < 0) || areas.Count(a => a > 0) < 2)
                throw new System.IO.InvalidDataException("Μη έγκυρες κατηγορίες επιφάνειας γηπέδου Ε9.");
            for (int i = 0; i < areas.Length; i++)
                if (areas[i] > 0) c[11 + i] = areas[i].ToString("0.00##########################", System.Globalization.CultureInfo.GetCultureInfo("el-GR"));
        }
        else if (idx >= 0) c[idx] = Num(p.Area);
        c[21] = Num(p.FieldBuildingsArea); c[22] = p.FieldSpecialUse;
        c[23] = EffectiveRight(p); c[24] = Pct(p.OwnershipPct); c[25] = EffectiveRight(p) == "2" ? p.UsufructYear : ""; c[26] = EffectiveRight(p) == "2" ? p.UsufructAfm : "";
        c[27] = YesNo(p.Electrified); c[28] = p.PowerSupplyNo; c[29] = p.FieldSpecialCategory; c[30] = p.FieldUseCode; c[31] = EffectiveChange(p);
        return c;
    }

    // ---------- Excel ----------
    public static void Export(string path, IEnumerable<PropertyItem> props, string surname, string afm, E9Header h)
    {
        var list = props.ToList();
        using var wb = new XLWorkbook();
        Page1(wb.AddWorksheet("Ε9 - Σελίδα 1"), surname, afm, h);
        Table(wb.AddWorksheet("Πίνακας 1"), "ΠΙΝΑΚΑΣ 1: ΣΤΟΙΧΕΙΑ ΟΙΚΟΠΕΔΩΝ (ΕΝΤΟΣ ΣΧΕΔΙΟΥ Ή ΟΙΚΙΣΜΟΥ) ΚΑΙ ΚΤΙΣΜΑΤΩΝ (ΕΝΤΟΣ & ΕΚΤΟΣ ΣΧΕΔΙΟΥ)", Table1,
              list.Where(p => p.Kind != PropKind.Field).Select(Row1).ToList());
        Table(wb.AddWorksheet("Πίνακας 2"), "ΠΙΝΑΚΑΣ 2: ΣΤΟΙΧΕΙΑ ΓΗΠΕΔΩΝ", Table2, list.Where(p => p.Kind == PropKind.Field).Select(Row2).ToList());
        Codes(wb.AddWorksheet("Οδηγίες - Κωδικοί"));
        wb.SaveAs(path);
    }

    static void Box(IXLRange r, bool bold = false, bool fill = false)
    {
        r.Style.Border.OutsideBorder = XLBorderStyleValues.Thin; r.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        r.Style.Alignment.WrapText = true; r.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center; r.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        if (bold) r.Style.Font.Bold = true; if (fill) r.Style.Fill.BackgroundColor = Head;
    }

    static void Page1(IXLWorksheet ws, string surname, string afm, E9Header h)
    {
        ws.Style.Font.FontName = "Arial"; ws.Style.Font.FontSize = 10;
        ws.Column(1).Width = 18; ws.Column(2).Width = 22; ws.Column(3).Width = 22; ws.Column(4).Width = 22; ws.Column(5).Width = 22; ws.Column(6).Width = 20;
        ws.Range("A1:B2").Merge().Value = "Ε9"; Box(ws.Range("A1:B2"), true); ws.Range("A1:B2").Style.Font.FontSize = 20;
        var t = ws.Range("C1:F1").Merge(); t.Value = "ΔΗΛΩΣΗ ΣΤΟΙΧΕΙΩΝ ΑΚΙΝΗΤΩΝ"; t.Style.Font.Bold = true; t.Style.Font.FontSize = 16; t.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        var y = ws.Range("C2:F2").Merge();
        y.Value = $"έτους {h.Year}   —   αφορά μεταβολές περιουσιακής κατάστασης που πραγματοποιούνται από 1/1/{h.Year} έως 31/12/{h.Year}";
        y.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center; y.Style.Alignment.WrapText = true;
        ws.Row(2).Height = 30;
        ws.Range("D4:E4").Merge().Value = "ΑΡΙΘΜΟΣ ΔΗΛΩΣΗΣ *"; ws.Range("D4:E4").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        ws.Cell("F4").Value = h.DeclarationNumber; Box(ws.Range("F4:F4"));
        ws.Range("A6:B6").Merge().Value = "Προς τον Προϊστάμενο της Δ.Ο.Υ."; ws.Range("C6:D6").Merge().Value = Caps(h.Doy); Box(ws.Range("C6:D6")); ws.Cell("E6").Value = "*"; Box(ws.Range("E6:E6"));
        ws.Range("D8:F8").Merge().Value = "ΕΙΔΟΣ ΔΗΛΩΣΗΣ ΕΤΟΥΣ"; ws.Range("D8:F8").Style.Font.Bold = true; ws.Range("D8:F8").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Cell("D9").Value = "ΑΡΧΙΚΗ"; ws.Cell("E9").Value = "ΤΡΟΠΟΠΟΙΗΤΙΚΗ"; ws.Cell("F9").Value = "ΜΕ ΕΠΙΦΥΛΑΞΗ"; Box(ws.Range("D9:F9"));
        ws.Cell("D10").Value = X(h.Kind == "Αρχική"); ws.Cell("E10").Value = X(h.Kind == "Τροποποιητική"); ws.Cell("F10").Value = X(h.Kind == "Με επιφύλαξη"); Box(ws.Range("D10:F10")); ws.Row(10).Height = 22;

        ws.Range("A12:F12").Merge().Value = "ΣΤΟΙΧΕΙΑ ΤΟΥ ΥΠΟΧΡΕΟΥ (Με κεφαλαία)"; ws.Range("A12:F12").Style.Font.Bold = true; ws.Range("A12:F12").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Cell("A13").Value = "ΑΦΜ"; ws.Range("B13:D13").Merge().Value = "ΕΠΩΝΥΜΟ ή ΕΠΩΝΥΜΙΑ"; ws.Cell("E13").Value = "ΟΝΟΜΑ"; ws.Cell("F13").Value = "ΠΑΤΡΩΝΥΜΟ"; Box(ws.Range("A13:F13"), true, true);
        ws.Cell("A14").Value = "'" + afm; ws.Range("B14:D14").Merge().Value = Caps(surname); ws.Cell("E14").Value = Caps(h.Name); ws.Cell("F14").Value = Caps(h.Patronymic); Box(ws.Range("A14:F14")); ws.Row(14).Height = 24;

        ws.Range("A16:F16").Merge().Value = "ΕΙΔΟΣ/ΚΑΤΗΓΟΡΙΑ ΝΟΜΙΚΟΥ ΠΡΟΣΩΠΟΥ:"; ws.Range("A16:F16").Style.Font.Bold = true;
        ws.Range("A17:F17").Merge().Value = Caps(h.LegalType); Box(ws.Range("A17:F17")); ws.Row(17).Height = 22;

        ws.Range("A19:F19").Merge().Value = "ΣΤΟΙΧΕΙΑ ΝΟΜΙΜΟΥ ΕΚΠΡΟΣΩΠΟΥ ή ΑΝΤΙΚΛΗΤΟΥ"; ws.Range("A19:F19").Style.Font.Bold = true; ws.Range("A19:F19").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        string[] rh = { "ΙΔΙΟΤΗΤΑ", "ΑΦΜ", "ΕΠΩΝΥΜΟ", "ΟΝΟΜΑ", "ΠΑΤΡΩΝΥΜΟ", "ΑΡΙΘΜ. ΤΑΥΤΟΤΗΤΑΣ" };
        for (int i = 0; i < 6; i++) ws.Cell(20, i + 1).Value = rh[i]; Box(ws.Range("A20:F20"), true, true);
        string[] rv = { h.RepCapacity, h.RepAfm, h.RepSurname, h.RepName, h.RepPatronymic, h.RepId };
        for (int i = 0; i < 6; i++) ws.Cell(21, i + 1).Value = i == 1 && rv[i] != "" ? "'" + rv[i] : rv[i]; Box(ws.Range("A21:F22")); ws.Row(21).Height = 22; ws.Row(22).Height = 22;

        ws.Range("A24:F24").Merge().Value = "ΣΗΜΕΙΩΣΕΙΣ ΦΟΡΟΛΟΓΟΥΜΕΝΟΥ:"; ws.Range("A24:F24").Style.Font.Bold = true;
        var n = ws.Range("A25:F30").Merge(); n.Value = h.Notes; n.Style.Alignment.WrapText = true; n.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top; Box(n); n.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left; n.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;

        ws.Range("A32:F32").Merge().Value = "ΟΔΗΓΙΕΣ ΓΙΑ ΤΗ ΣΥΜΠΛΗΡΩΣΗ ΤΗΣ ΣΕΛΙΔΑΣ"; ws.Range("A32:F32").Style.Font.Bold = true; ws.Range("A32:F32").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        string[] ins =
        {
            "Προς τον Προϊστάμενο της Δ.Ο.Υ.: Αναγράφεται η Δ.Ο.Υ. στην οποία υποβάλλεται η δήλωση.",
            "ΣΤΟΙΧΕΙΑ ΤΟΥ ΥΠΟΧΡΕΟΥ: Συμπληρώνονται με κεφαλαία τα στοιχεία του υπόχρεου.",
            "ΕΙΔΟΣ/ΚΑΤΗΓΟΡΙΑ ΝΟΜΙΚΟΥ ΠΡΟΣΩΠΟΥ: Συμπληρώνεται το είδος και η κατηγορία του νομικού προσώπου (π.χ. νομικό πρόσωπο μη κερδοσκοπικού χαρακτήρα κ.λπ.).",
            "ΣΤΟΙΧΕΙΑ ΕΚΠΡΟΣΩΠΟΥ: Συμπληρώνονται τα στοιχεία του εκπροσώπου (κηδεμόνα, αντιπροσώπου, προσωρινού διαχειριστή κ.λπ.)."
        };
        for (int i = 0; i < ins.Length; i++) { var r = ws.Range(33 + i, 1, 33 + i, 6).Merge(); r.Value = ins[i]; r.Style.Font.FontSize = 8; r.Style.Alignment.WrapText = true; ws.Row(33 + i).Height = 22; }
        ws.Range("A38:F38").Merge().Value = "* Όσα τετραγωνίδια έχουν αστερίσκο θα συμπληρωθούν από την υπηρεσία";
        ws.Range("A38:F38").Style.Font.Italic = true; ws.Range("A38:F38").Style.Font.FontSize = 8;
        ws.Range("A40:F40").Merge().Value = "ΣΗΜΕΙΩΣΗ: Αρχείο που παρήχθη από την εφαρμογή «ΕΝΦΙΑ Pro» με τη μορφή του εντύπου Ε9 (Α.1035/2023). Δεν είναι αρχείο υποβολής· η υποβολή γίνεται μόνο από το myAADE / myPROPERTY.";
        ws.Range("A40:F40").Style.Font.FontSize = 8; ws.Range("A40:F40").Style.Font.FontColor = XLColor.Gray; ws.Range("A40:F40").Style.Alignment.WrapText = true; ws.Row(40).Height = 26;
        ws.PageSetup.PageOrientation = XLPageOrientation.Portrait; ws.PageSetup.PaperSize = XLPaperSize.A4Paper; ws.PageSetup.FitToPages(1, 1);
    }

    static void Table(IXLWorksheet ws, string title, (string No, string Title, string Group)[] cols, List<string[]> rows)
    {
        ws.Style.Font.FontName = "Arial"; ws.Style.Font.FontSize = 9;
        int n = cols.Length;
        var tt = ws.Range(1, 1, 1, Math.Min(n, 14)).Merge(); tt.Value = title; tt.Style.Font.Bold = true; tt.Style.Font.FontSize = 12;
        // γραμμή 3: ομάδες (συγχώνευση διαδοχικών ίδιων), γραμμή 4: τίτλοι, γραμμή 5: αριθμοί στηλών
        int i = 0;
        while (i < n)
        {
            int j = i; while (j + 1 < n && cols[j + 1].Group == cols[i].Group && cols[i].Group != "") j++;
            if (cols[i].Group == "") { var r0 = ws.Range(3, i + 1, 4, i + 1).Merge(); r0.Value = cols[i].Title; }
            else { ws.Range(3, i + 1, 3, j + 1).Merge().Value = cols[i].Group; }
            i = j + 1;
        }
        for (int c = 0; c < n; c++)
        {
            if (cols[c].Group != "") ws.Cell(4, c + 1).Value = cols[c].Title;
            ws.Cell(5, c + 1).Value = "(" + cols[c].No + ")";
            ws.Column(c + 1).Width = cols[c].Title.Length > 28 ? 20 : cols[c].Title.Length > 14 ? 14 : 10;
        }
        Box(ws.Range(3, 1, 4, n), true, true); Box(ws.Range(5, 1, 5, n), true, true); ws.Row(4).Height = 52; ws.Row(3).Height = 30;
        for (int r = 0; r < Math.Max(rows.Count, 1); r++)
            for (int c = 0; c < n; c++)
            {
                var cell = ws.Cell(6 + r, c + 1);
                var v = r < rows.Count ? rows[r][c] : "";
                if (v != "") cell.SetValue(v);
                cell.Style.NumberFormat.Format = "@";
            }
        Box(ws.Range(6, 1, 5 + Math.Max(rows.Count, 1), n));
        ws.SheetView.FreezeRows(5);
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape; ws.PageSetup.PaperSize = XLPaperSize.A3Paper; ws.PageSetup.FitToPages(1, 0);
        ws.PageSetup.SetRowsToRepeatAtTop(3, 5);
    }

    static void Codes(IXLWorksheet ws)
    {
        ws.Style.Font.FontName = "Arial"; ws.Style.Font.FontSize = 9; ws.Column(1).Width = 12; ws.Column(2).Width = 110;
        int r = 1; ws.Cell(r, 1).Value = "ΟΔΗΓΙΕΣ ΓΙΑ ΤΗ ΣΥΜΠΛΗΡΩΣΗ ΤΟΥ ΕΝΤΥΠΟΥ Ε9 – ΚΩΔΙΚΟΙ (Α.1035/2023, ΦΕΚ Β΄1831/23.3.2023)"; ws.Cell(r, 1).Style.Font.Bold = true; r += 2;
        void Section(string head, (string Code, string Label)[] list)
        {
            ws.Cell(r, 1).Value = head; ws.Cell(r, 1).Style.Font.Bold = true; r++;
            foreach (var (c, l) in list) { if (c == "") continue; ws.Cell(r, 1).SetValue(c); ws.Cell(r, 2).Value = l; r++; }
            r++;
        }
        Section("ΣΤΗΛΗ 9 – Κατηγορία ακινήτου", E9Codes.Category);
        Section("ΣΤΗΛΗ 10 – Ειδικών συνθηκών", E9Codes.SpecialCondition);
        Section("ΣΤΗΛΕΣ 15/19 (Πίνακας 1), 18 (Πίνακας 2) – Είδος δικαιώματος", E9Codes.Right);
        Section("ΣΤΗΛΗ 26 (Πίνακας 1) – Ένδειξη ΑΠΑΑ", E9Codes.Apaa);
        Section("ΣΤΗΛΗ 32 (Πίνακας 1) – Ειδική κατηγορία", E9Codes.SpecialCategory);
        Section("ΣΤΗΛΗ 33 (Πίνακας 1) / 28 (Πίνακας 2) – Χρήση", E9Codes.Use);
        Section("ΣΤΗΛΗ 24 (Πίνακας 1) / 22 (Πίνακας 2) – Κωδικός μεταβολής", E9Codes.Change);
        Section("ΠΙΝΑΚΑΣ 2, ΣΤΗΛΗ 6 – Πρόσοψη γηπέδου", E9Codes.FieldRoad);
        Section("ΠΙΝΑΚΑΣ 2, ΣΤΗΛΗ 29 – Ειδικές χρήσεις γης", E9Codes.FieldSpecialUse);
        Section("ΠΙΝΑΚΑΣ 2, ΣΤΗΛΗ 26 – Ειδική κατηγορία γηπέδου", E9Codes.FieldSpecialCategory);
        Section("ΣΤΗΛΗ 11 – Όροφος", E9Codes.Floor);
        ws.Cell(r, 1).Value = "Σημειώσεις: στήλη 6 (Πίνακας 1) = Χ όταν το ακίνητο έχει πρόσοψη στην οδό· στήλες 16/20 και 19 = ποσοστό συνιδιοκτησίας με πέντε δεκαδικά· στήλες 17/21 και 34/35 συμπληρώνονται μόνο για ψιλή κυριότητα (έτος γέννησης επικαρπωτή ή ΝΠ και ΑΦΜ επικαρπωτή)· στήλη 29 μόνο για ισόγειες επαγγελματικές στέγες.";
        ws.Range(r, 1, r, 2).Merge().Style.Alignment.WrapText = true; ws.Row(r).Height = 40;
    }
}
