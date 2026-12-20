using System.Globalization;
using EnfiaPro.Models;
namespace EnfiaPro.Services;

/// Τοπική «εικόνα» μιας δήλωσης Ε9 ενός έτους. Αποθηκεύεται μόνο μέσα στο αρχείο .enfia του πελάτη·
/// ΔΕΝ επικοινωνεί με το myAADE και δεν αλλάζει καμία δήλωση.
public class E9Declaration
{
    public int Year { get; set; }
    public string Kind { get; set; } = "Αρχική";
    public string Number { get; set; } = "";
    public string Source { get; set; } = "";
    public DateTime ImportedAt { get; set; } = DateTime.Now;
    public string Surname { get; set; } = "";
    public string Afm { get; set; } = "";
    public string Name { get; set; } = "";
    public string Patronymic { get; set; } = "";
    public string Notes { get; set; } = "";
    public List<PropertyItem> Properties { get; set; } = new();
    public override string ToString() => $"{Year} – {Kind} ({Properties.Count} γραμμές)";
}

public record E9ImportResult(E9Declaration Declaration, List<string> Warnings);

/// Μετατροπή γραμμών του εντύπου Ε9 (Πίνακας 1 / Πίνακας 2, στήλες με τη σειρά του εντύπου) σε ακίνητα της εφαρμογής.
public static class E9Rows
{
    public static double ParseNum(string s) => TryParseNum(s, out var value) ? value : 0;

    // Share the existing decimal convention, but let import distinguish blank
    // values from malformed or non-finite numbers instead of silently using zero.
    internal static bool TryParseNum(string? s, out double value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(s)) return true;
        if (!GreekNumber.TryParse(s, out var parsed)) return false;
        value = (double)parsed;
        return true;
    }
    static bool IsX(string s) => s.Equals("Χ", StringComparison.OrdinalIgnoreCase) || s.Equals("X", StringComparison.OrdinalIgnoreCase);

    static FloorKind FloorFromCode(string c) => c.ToUpperInvariant() switch
    {
        "Υ" or "Y" => FloorKind.Basement, "0" or "1" or "" => FloorKind.Ground1, "2" or "3" => FloorKind.F2_3, "4" or "5" => FloorKind.F4_5,
        _ => int.TryParse(c, out var n) && n >= 6 ? FloorKind.F6Plus : FloorKind.Ground1
    };
    static readonly HashSet<string> PlotCategories = new() { "4", "41", "42", "43", "44", "45", "46", "47" };

    /// 40 κελιά του Πίνακα 1 → ακίνητο (αντίστροφη της E9Excel.Row1).
    public static PropertyItem FromRow1(string[] c)
    {
        var p = new PropertyItem
        {
            Atak = c[0], Kaek = c[1], Unit = c[2], Municipality = c[3], Community = c[4], Street = c[5], PostalCode = c[6],
            Street2 = c[8], Street3 = c[10], Street4 = c[12], BlockNumber = c[15], ApaaCode = c[16], CategoryCode = c[17], SpecialConditionCode = c[18], FloorCode = c[19],
            PowerSupplyNo = c[36], SpecialCategoryCode = c[37], UseCode = c[38], ChangeCode = c[39], Electrified = c[35].Equals("ΝΑΙ", StringComparison.OrdinalIgnoreCase)
        };
        int fronts = (int)ParseNum(c[14]);
        p.Frontage = fronts <= 0 ? Frontage.None : fronts == 1 ? Frontage.One : Frontage.TwoPlus;
        bool plot = PlotCategories.Contains(c[17]) || (c[28] != "" && c[20] == "");
        if (plot)
        {
            p.Kind = PropKind.Land; p.Area = ParseNum(c[28]); p.FrontLength = ParseNum(c[29]); p.RightCode = c[30]; p.OwnershipPct = ParseNum(c[31]);
            p.UsufructYear = c[32]; p.UsufructAfm = c[33];
            if (p.CategoryCode == "") p.CategoryCode = "4";
        }
        else
        {
            p.Kind = PropKind.Building; p.Area = ParseNum(c[20]); p.AuxArea = ParseNum(c[21]); p.FrontLength = ParseNum(c[22]); p.BuildYear = (int)ParseNum(c[23]);
            p.RightCode = c[24]; p.OwnershipPct = ParseNum(c[25]); p.UsufructYear = c[26]; p.UsufructAfm = c[27];
            p.Floor = FloorFromCode(c[19]);
        }
        p.Unfinished = p.SpecialConditionCode == "99";
        p.Description = (p.Kind == PropKind.Land ? "Οικόπεδο" : "Κτίσμα") + (p.Street != "" ? " – " + p.Street : p.Atak != "" ? " – ΑΤΑΚ " + p.Atak : "");
        return p;
    }

    /// 32 κελιά του Πίνακα 2 → γήπεδο.
    public static PropertyItem FromRow2(string[] c)
    {
        var p = new PropertyItem
        {
            Kind = PropKind.Field, Atak = c[0], Kaek = c[1], Unit = c[2], Municipality = c[3], Community = c[4], Street = c[5], PostalCode = c[6],
            FieldRoadCode = c[7], FieldSeaDistance = ParseNum(c[8]), FieldExpropriated = IsX(c[9]), FieldIrrigated = IsX(c[10]),
            FieldBuildingsArea = ParseNum(c[21]), FieldSpecialUse = c[22], RightCode = c[23], OwnershipPct = ParseNum(c[24]), UsufructYear = c[25], UsufructAfm = c[26],
            Electrified = c[27].Equals("ΝΑΙ", StringComparison.OrdinalIgnoreCase), PowerSupplyNo = c[28], FieldSpecialCategory = c[29], FieldUseCode = c[30], ChangeCode = c[31]
        };
        var areas = new decimal[7];
        for (int i = 0; i < areas.Length; i++)
        {
            var cell = c[11 + i];
            if (!string.IsNullOrWhiteSpace(cell) && (!GreekNumber.TryParse(cell, out areas[i]) || areas[i] < 0))
                throw new System.IO.InvalidDataException("Μη αποδεκτή επιφάνεια γηπέδου Ε9.");
        }
        int populated = areas.Count(x => x > 0);
        if (populated > 1)
        {
            p.E9FieldAreas = areas;
            p.Area = areas.Sum(x => (double)x);
        }
        else if (populated == 1)
        {
            int i = Array.FindIndex(areas, x => x > 0);
            p.Area = (double)areas[i]; p.FieldAreaType = (10 + i).ToString();
        }
        p.Description = "Γήπεδο" + (p.Street != "" ? " – " + p.Street : p.Atak != "" ? " – ΑΤΑΚ " + p.Atak : "");
        return p;
    }
}
