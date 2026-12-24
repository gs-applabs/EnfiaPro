using System.Globalization;
using System.Text;
using EnfiaPro.Models;
namespace EnfiaPro.Services;

// R5 ENF-01 / ENF-02 (R45-ENF-01, 02, 04): συμφωνία φόρου, σενάρια και συνέπεια ετών.
// Δεν υπάρχει δεύτερος υπολογιστής φόρου: όλα περνούν από τον EnfiaCalculator.

/// Ένα ακίνητο στη συμφωνία: φόρος (κύριος + πρόσθετος) με τα παλιά στοιχεία/έτος, με τα παλιά στοιχεία/νέο έτος και με τα νέα στοιχεία/νέο έτος.
public sealed record ReconciliationLine(string Key, string Title, string Status, decimal OldTax, decimal OldDataNewYearTax, decimal NewTax,
    List<string> Changes, List<string> Notes, List<string> Missing)
{
    public decimal RuleEffect => OldDataNewYearTax - OldTax;
    public decimal DataEffect => NewTax - OldDataNewYearTax;
}

public sealed record Reconciliation(int OldYear, int NewYear, string RulesVersion, EnfiaResult Old, EnfiaResult OldDataNewYear, EnfiaResult New,
    List<ReconciliationLine> Lines, List<string> Uncertainties)
{
    public decimal Total => New.Final - Old.Final;
    /// Μεταβολή του τελικού ποσού που οφείλεται στους κανόνες του έτους (ίδια στοιχεία).
    public decimal RuleEffect => OldDataNewYear.Final - Old.Final;
    /// Μεταβολή που οφείλεται στα στοιχεία των ακινήτων (ίδιοι κανόνες).
    public decimal DataEffect => New.Final - OldDataNewYear.Final;
    /// Αλλαγή σε εκπτώσεις, προσαυξήσεις, ασφάλιση και μειώσεις συνόλου (δεν αποδίδεται σε μεμονωμένο ακίνητο).
    public decimal PortfolioLevel => Total - Lines.Sum(l => l.NewTax - l.OldTax);
}

public static class TaxReconciliation
{
    /// Τι λείπει από ένα ακίνητο ώστε ο φόρος του να είναι αξιόπιστος. Δεν συμπληρώνεται ποτέ τιμή από υπόθεση.
    public static List<string> MissingInputs(PropertyItem p)
    {
        var m = new List<string>();
        if (p.Area <= 0) m.Add("επιφάνεια");
        if (p.Kind == PropKind.Building && p.ZonePrice <= 0) m.Add("τιμή ζώνης");
        if (p.Kind == PropKind.Land && p.UnitValue <= 0) m.Add("μοναδιαία αξία οικοπέδου");
        if (p.Kind == PropKind.Field && p.FieldBaseValue <= 0) m.Add("Α.Β.Α. γηπέδου");
        if (p.Kind != PropKind.Field && p.ObjectiveValue <= 0) m.Add("αντικειμενική αξία");
        return m;
    }

    static List<(string Key, PropertyItem Item)> Keyed(IReadOnlyList<PropertyItem> rows, List<string> uncertainties, string side)
    {
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);
        var list = new List<(string, PropertyItem)>();
        foreach (var p in rows)
        {
            var key = E9Tools.KeyOf(p); var n = seen.GetValueOrDefault(key) + 1; seen[key] = n;
            if (n == 2) uncertainties.Add($"{side}: περισσότερες από μία γραμμές με την ίδια ταυτότητα «{Title(p)}»· η αντιστοίχισή τους γίνεται με τη σειρά εμφάνισης και χρειάζεται έλεγχο.");
            list.Add((n == 1 ? key : $"{key}#{n}", p));
        }
        return list;
    }

    public static string Title(PropertyItem p) =>
        !string.IsNullOrWhiteSpace(p.Atak) ? "ΑΤΑΚ " + p.Atak.Trim() + (p.Description == "" ? "" : " · " + p.Description)
        : !string.IsNullOrWhiteSpace(p.Description) ? p.Description
        : !string.IsNullOrWhiteSpace(p.Street) ? p.Street : "(χωρίς περιγραφή)";

    static List<string> Changes(PropertyItem a, PropertyItem b)
    {
        if (a.Kind != b.Kind) return new() { $"Είδος: {a.Kind} → {b.Kind}" };
        var res = new List<string>();
        void N(string label, double x, double y) { if (x != y) res.Add($"{label}: {GreekNumber.Format(x)} → {GreekNumber.Format(y)}"); }
        N("Επιφάνεια", a.Area, b.Area); N("Βοηθητικοί χώροι", a.AuxArea, b.AuxArea); N("Τιμή ζώνης", a.ZonePrice, b.ZonePrice);
        N("Μοναδιαία αξία", a.UnitValue, b.UnitValue); N("Ποσοστό", a.OwnershipPct, b.OwnershipPct); N("Αντικειμενική αξία", a.ObjectiveValue, b.ObjectiveValue);
        if (a.BuildYear != b.BuildYear) res.Add($"Έτος κατασκευής: {a.BuildYear} → {b.BuildYear}");
        if (a.Floor != b.Floor) res.Add($"Όροφος: {a.Floor} → {b.Floor}");
        if (a.Frontage != b.Frontage) res.Add($"Πρόσοψη: {a.Frontage} → {b.Frontage}");
        foreach (var (label, x, y) in new (string, bool, bool)[]
        {
            ("Κύρια κατοικία", a.IsMainResidence, b.IsMainResidence), ("Ασφαλισμένο", a.Insured, b.Insured), ("Απαλλαγή", a.Exempt, b.Exempt),
            ("Ημιτελές", a.Unfinished, b.Unfinished), ("Μικρός οικισμός", a.SmallVillage, b.SmallVillage),
        })
            if (x != y) res.Add($"{label}: {(x ? "Ναι" : "Όχι")} → {(y ? "Ναι" : "Όχι")}");
        return res;
    }

    public static Reconciliation Compare(Rules rules, IReadOnlyList<PropertyItem> oldRows, int oldYear,
        IReadOnlyList<PropertyItem> newRows, int newYear, HouseholdInfo? household = null)
    {
        var calc = new EnfiaCalculator(rules);
        var a = calc.Calculate(oldRows, oldYear, household);
        var b = calc.Calculate(oldRows, newYear, household);
        var c = calc.Calculate(newRows, newYear, household);
        var unc = new List<string>();
        var oldKeyed = Keyed(oldRows, unc, "Βάση"); var newKeyed = Keyed(newRows, unc, "Σύγκριση");
        var oldIndex = oldKeyed.Select((x, i) => (x.Key, i)).ToDictionary(x => x.Key, x => x.i, StringComparer.Ordinal);
        var newIndex = newKeyed.Select((x, i) => (x.Key, i)).ToDictionary(x => x.Key, x => x.i, StringComparer.Ordinal);
        static decimal Tax(PropertyResult r) => r.MainTax + r.AdditionalTax;
        var lines = new List<ReconciliationLine>();
        foreach (var key in oldKeyed.Select(x => x.Key).Concat(newKeyed.Select(x => x.Key)).Distinct(StringComparer.Ordinal))
        {
            var hasOld = oldIndex.TryGetValue(key, out var i); var hasNew = newIndex.TryGetValue(key, out var j);
            var p = hasOld ? oldKeyed[i].Item : null; var q = hasNew ? newKeyed[j].Item : null;
            var changes = p != null && q != null ? Changes(p, q) : new List<string>();
            var status = p == null ? "Νέο" : q == null ? "Διαγραμμένο" : changes.Count > 0 ? "Μεταβολή" : "Ίδια στοιχεία";
            var missing = new List<string>();
            if (p != null) missing.AddRange(MissingInputs(p).Select(x => x + " (βάση)"));
            if (q != null) missing.AddRange(MissingInputs(q).Select(x => x + " (σύγκριση)"));
            lines.Add(new ReconciliationLine(key, Title(q ?? p!), status, p == null ? 0 : Tax(a.Items[i]), p == null ? 0 : Tax(b.Items[i]),
                q == null ? 0 : Tax(c.Items[j]), changes, q != null ? c.Items[j].Notes : b.Items[i].Notes, missing));
        }
        var incomplete = lines.Count(l => l.Missing.Count > 0);
        if (incomplete > 0) unc.Add($"{incomplete} ακίνητα έχουν ελλιπή στοιχεία υπολογισμού· τα ποσά τους δεν είναι αξιόπιστα.");
        foreach (var w in a.Warnings.Concat(c.Warnings)) if (!unc.Contains(w)) unc.Add(w);
        return new Reconciliation(oldYear, newYear, rules.Version, a, b, c, lines, unc);
    }

    static string Eur(decimal v) => v.ToString("N2", CultureInfo.GetCultureInfo("el-GR")) + " €";
    static string Delta(decimal v) => (v > 0 ? "+" : "") + Eur(v);

    public static string Report(Reconciliation r, string oldLabel, string newLabel)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Συμφωνία ΕΝΦΙΑ: {oldLabel} (έτος {r.OldYear}) → {newLabel} (έτος {r.NewYear})");
        sb.AppendLine($"Βάση κανόνων: {r.RulesVersion}. Ενδεικτικός υπολογισμός, όχι εκκαθαριστικό ΑΑΔΕ.");
        sb.AppendLine();
        sb.AppendLine($"Τελικός φόρος: {Eur(r.Old.Final)} → {Eur(r.New.Final)}  (διαφορά {Delta(r.Total)})");
        sb.AppendLine($"  από τους κανόνες του έτους (ίδια στοιχεία): {Delta(r.RuleEffect)}");
        sb.AppendLine($"  από τα στοιχεία των ακινήτων (ίδιοι κανόνες): {Delta(r.DataEffect)}");
        sb.AppendLine($"  εκ των οποίων σε επίπεδο συνόλου (εκπτώσεις, προσαυξήσεις, ασφάλιση): {Delta(r.PortfolioLevel)}");
        sb.AppendLine();
        foreach (var l in r.Lines.OrderByDescending(l => Math.Abs(l.NewTax - l.OldTax)))
        {
            sb.AppendLine($"[{l.Status}] {l.Title}: {Eur(l.OldTax)} → {Eur(l.NewTax)}  (κανόνες {Delta(l.RuleEffect)}, στοιχεία {Delta(l.DataEffect)})");
            foreach (var c in l.Changes) sb.AppendLine("    • " + c);
            if (l.Missing.Count > 0) sb.AppendLine("    ⚠ Λείπουν: " + string.Join(", ", l.Missing));
            foreach (var n in l.Notes) sb.AppendLine("    – " + n);
        }
        sb.AppendLine().AppendLine($"Βήματα υπολογισμού {r.OldYear}:"); foreach (var s in r.Old.Steps ?? new()) sb.AppendLine("  " + s);
        sb.AppendLine($"Βήματα υπολογισμού {r.NewYear}:"); foreach (var s in r.New.Steps ?? new()) sb.AppendLine("  " + s);
        if (r.Uncertainties.Count > 0)
        {
            sb.AppendLine().AppendLine("Αβεβαιότητες και προειδοποιήσεις:");
            foreach (var u in r.Uncertainties) sb.AppendLine("  ⚠ " + u);
        }
        return sb.ToString();
    }
}

public static class E9Consistency
{
    /// Ασυνέπειες μέσα στον χρόνο ανάμεσα στις τοπικές δηλώσεις Ε9. Μόνο εξηγήσεις: καμία αυτόματη διόρθωση.
    public static List<string> Check(IEnumerable<E9Declaration> declarations)
    {
        var findings = new List<string>();
        var years = declarations.GroupBy(d => d.Year).OrderBy(g => g.Key)
            .Select(g => (Year: g.Key, Rows: g.OrderBy(d => d.ImportedAt).SelectMany(d => d.Properties).ToList())).ToList();
        if (years.Count < 2) return findings;
        var afms = declarations.Select(d => (d.Afm ?? "").Trim()).Where(a => a != "").Distinct().Count();
        if (afms > 1) findings.Add("Οι δηλώσεις αφορούν διαφορετικούς ΑΦΜ· η σύγκριση μεταξύ τους δεν έχει νόημα.");
        var history = new Dictionary<string, List<(int Year, PropertyItem Item)>>(StringComparer.Ordinal);
        foreach (var (year, rows) in years)
        {
            var noAtak = rows.Count(r => string.IsNullOrWhiteSpace(r.Atak));
            if (noAtak > 0) findings.Add($"{year}: {noAtak} γραμμές χωρίς ΑΤΑΚ δεν μπορούν να παρακολουθηθούν μεταξύ ετών.");
            foreach (var g in rows.Where(r => !string.IsNullOrWhiteSpace(r.Atak)).GroupBy(r => r.Atak.Trim()))
            {
                if (!history.TryGetValue(g.Key, out var list)) history[g.Key] = list = new();
                list.Add((year, g.Last()));
            }
        }
        var allYears = years.Select(y => y.Year).ToList();
        foreach (var (atak, list) in history.OrderBy(h => h.Key, StringComparer.Ordinal))
        {
            var present = list.Select(x => x.Year).ToHashSet();
            var gaps = allYears.Where(y => y > list[0].Year && y < list[^1].Year && !present.Contains(y)).ToList();
            if (gaps.Count > 0)
                findings.Add($"ΑΤΑΚ {atak}: λείπει από τη δήλωση του {string.Join(", ", gaps)} αλλά υπάρχει πριν και μετά. Ελέγξτε αν παραλείφθηκε.");
            for (int i = 1; i < list.Count; i++)
            {
                var (y0, a) = list[i - 1]; var (y1, b) = list[i];
                var diffs = new List<string>();
                if (a.Kind != b.Kind) diffs.Add($"είδος {a.Kind} → {b.Kind}");
                if (a.Area != b.Area) diffs.Add($"επιφάνεια {GreekNumber.Format(a.Area)} → {GreekNumber.Format(b.Area)}");
                if (a.BuildYear != b.BuildYear) diffs.Add($"έτος κατασκευής {a.BuildYear} → {b.BuildYear}");
                if (a.OwnershipPct != b.OwnershipPct) diffs.Add($"ποσοστό {GreekNumber.Format(a.OwnershipPct)} → {GreekNumber.Format(b.OwnershipPct)}");
                if ((a.RightCode ?? "") != (b.RightCode ?? "")) diffs.Add($"δικαίωμα «{a.RightCode}» → «{b.RightCode}»");
                if (diffs.Count > 0 && string.IsNullOrWhiteSpace(b.ChangeCode))
                    findings.Add($"ΑΤΑΚ {atak}: {y0} → {y1} άλλαξαν {string.Join(", ", diffs)} χωρίς κωδικό μεταβολής. Επιβεβαιώστε ποια τιμή είναι σωστή.");
            }
        }
        return findings;
    }
}
