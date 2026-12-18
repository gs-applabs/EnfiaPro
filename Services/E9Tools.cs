using System.Text;
using EnfiaPro.Models;
namespace EnfiaPro.Services;

/// Μία διαφορά ανάμεσα σε δύο καταστάσεις Ε9 με τον προτεινόμενο κωδικό μεταβολής (στήλη 24 / 22 του εντύπου).
public record E9Change(string Key, string Code, string Description, List<string> Fields, PropertyItem? Previous, PropertyItem? Current);

public static class E9Tools
{
    /// Κλειδί αντιστοίχισης γραμμών: ΑΤΑΚ, αλλιώς νομός|δήμος|οδός|είδος.
    public static string KeyOf(PropertyItem p) =>
        !string.IsNullOrWhiteSpace(p.Atak) ? "ATAK:" + p.Atak.Trim()
        : $"{E9Excel.Caps(p.Unit)}|{E9Excel.Caps(p.Municipality)}|{E9Excel.Caps(p.Street)}|{p.Kind}";

    static IEnumerable<(string Label, string A, string B)> Diffs(PropertyItem a, PropertyItem b)
    {
        if (a.Kind != b.Kind)
        {
            yield return ("Είδος ακινήτου", a.Kind.ToString(), b.Kind.ToString());
            yield break;
        }
        bool field = a.Kind == PropKind.Field;
        var spec = field ? E9Excel.Table2 : E9Excel.Table1;
        var old = field ? E9Excel.Row2(a) : E9Excel.Row1(a);
        var next = field ? E9Excel.Row2(b) : E9Excel.Row1(b);
        // Compare the actual exported data, including all land and field attributes,
        // not just a subset of common building fields. The last column is the change code.
        for (int i = 1; i < spec.Length - 1; i++)
            yield return ($"({spec[i].No}) {spec[i].Group} {spec[i].Title}".Trim(), old[i], next[i]);
    }

    /// Σύγκριση προηγούμενης και τρέχουσας κατάστασης: νέα ακίνητα → κωδικός 1, αλλαγμένα → 2, διαγραμμένα → 3.
    public static List<E9Change> Compare(IEnumerable<PropertyItem> previous, IEnumerable<PropertyItem> current)
    {
        static Dictionary<string, PropertyItem> Index(IEnumerable<PropertyItem> rows)
        {
            var groups = rows.GroupBy(KeyOf, StringComparer.Ordinal).ToArray();
            if (groups.Any(g => g.Count() != 1))
                throw new InvalidOperationException("Υπάρχουν μη μοναδικές αντιστοιχίσεις ακινήτων. Ελέγξτε τους ΑΤΑΚ και τα στοιχεία πριν δημιουργήσετε μεταβολές.");
            return groups.ToDictionary(g => g.Key, g => g.Single(), StringComparer.Ordinal);
        }
        var prev = Index(previous);
        var cur = Index(current);
        var res = new List<E9Change>();
        foreach (var (k, c) in cur)
        {
            if (!prev.TryGetValue(k, out var p)) { res.Add(new(k, "1", "Νέο ακίνητο", new(), null, c)); continue; }
            var f = Diffs(p, c).Where(d => d.A != d.B).Select(d => $"{d.Label}: {d.A} → {d.B}").ToList();
            if (f.Count > 0) res.Add(new(k, "2", "Μεταβολή στοιχείων", f, p, c));
        }
        foreach (var (k, p) in prev) if (!cur.ContainsKey(k)) res.Add(new(k, "3", "Διαγραφή ακινήτου", new(), p, null));
        return res.OrderBy(r => r.Code).ThenBy(r => r.Key).ToList();
    }

    /// Γραμμές Ε9 «μεταβολών» για το έτος: νέα και αλλαγμένα (κωδικός 1/2 από την τρέχουσα) και διαγραμμένα (αντίγραφο της προηγούμενης με κωδικό 3).
    public static List<PropertyItem> ChangeDeclaration(IEnumerable<E9Change> changes)
    {
        var list = new List<PropertyItem>();
        foreach (var c in changes)
        {
            var src = c.Code == "3" ? c.Previous! : c.Current!;
            var copy = ProjectFile.Clone(src); copy.ChangeCode = c.Code; list.Add(copy);
        }
        return list;
    }

    /// Read-only comparison of local yearly snapshots. Only unique nonblank ATAK
    /// identifiers are matched automatically; incomplete/ambiguous rows must be reviewed.
    public sealed record AnnualComparisonCounts(int Added, int Removed, int Changed, int Same, int ReviewRows);

    public static string AnnualComparison(E9Declaration previous, E9Declaration current) => AnnualComparison(previous, current, out _);

    public static string AnnualComparison(E9Declaration previous, E9Declaration current, out AnnualComparisonCounts counts)
    {
        if (previous.Year >= current.Year) throw new ArgumentException("Επιλέξτε δύο διαφορετικά έτη, από το παλαιότερο στο νεότερο.");
        if (!string.IsNullOrWhiteSpace(previous.Afm) && !string.IsNullOrWhiteSpace(current.Afm) &&
            previous.Afm.Trim() != current.Afm.Trim()) throw new ArgumentException("Οι δηλώσεις έχουν διαφορετικό ΑΦΜ.");
        static Dictionary<string, PropertyItem[]> Group(E9Declaration d) => d.Properties.GroupBy(p => p.Atak?.Trim() ?? "", StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.ToArray(), StringComparer.Ordinal);
        var a = Group(previous); var b = Group(current);
        var report = new StringBuilder();
        var detail = new StringBuilder();
        int added = 0, removed = 0, changed = 0, same = 0, review = 0;
        foreach (var key in a.Keys.Union(b.Keys, StringComparer.Ordinal).OrderBy(k => k, StringComparer.Ordinal))
        {
            var old = a.GetValueOrDefault(key) ?? Array.Empty<PropertyItem>();
            var next = b.GetValueOrDefault(key) ?? Array.Empty<PropertyItem>();
            if (key.Length == 0 || old.Length > 1 || next.Length > 1)
            {
                review += old.Length + next.Length;
                detail.AppendLine($"Προς έλεγχο: {(key.Length == 0 ? "χωρίς ΑΤΑΚ" : "ΑΤΑΚ " + key)} ({old.Length} → {next.Length} γραμμές).");
                continue;
            }
            if (old.Length == 0) { added++; detail.AppendLine($"Προσθήκη: ΑΤΑΚ {key}"); continue; }
            if (next.Length == 0) { removed++; detail.AppendLine($"Απουσία στο νεότερο έτος: ΑΤΑΚ {key}"); continue; }
            var p = old[0]; var n = next[0];
            if (p.Kind != n.Kind) { changed++; detail.AppendLine($"Μεταβολή: ΑΤΑΚ {key} — είδος {p.Kind} → {n.Kind}"); continue; }
            bool field = p.Kind == PropKind.Field;
            var spec = field ? E9Excel.Table2 : E9Excel.Table1;
            var x = field ? E9Excel.Row2(p) : E9Excel.Row1(p);
            var y = field ? E9Excel.Row2(n) : E9Excel.Row1(n);
            var differences = new List<string>();
            // Exclude the historical change code itself, not the underlying property data.
            for (int i = 1; i < spec.Length - 1; i++)
                if (!string.Equals(x[i], y[i], StringComparison.Ordinal))
                    differences.Add($"  ({spec[i].No}) {spec[i].Group} {spec[i].Title}: {x[i]} → {y[i]}");
            if (differences.Count == 0) { same++; continue; }
            changed++;
            detail.AppendLine($"Μεταβολή: ΑΤΑΚ {key}");
            foreach (var line in differences) detail.AppendLine(line);
        }
        report.AppendLine($"Σύγκριση τοπικών Ε9: {previous.Year} ({previous.Kind}) → {current.Year} ({current.Kind})");
        report.AppendLine($"Γραμμές: {previous.Properties.Count} → {current.Properties.Count}");
        report.AppendLine($"Προσθήκες: {added} | Απουσίες: {removed} | Μεταβολές: {changed} | Ίδια: {same} | Γραμμές προς έλεγχο: {review}");
        if (string.IsNullOrWhiteSpace(previous.Afm) || string.IsNullOrWhiteSpace(current.Afm))
            report.AppendLine("Προσοχή: λείπει ΑΦΜ σε μία ή και στις δύο δηλώσεις· επιβεβαιώστε ότι αφορούν τον ίδιο υπόχρεο.");
        report.AppendLine("Αφορά μόνο τις τοπικές εικόνες και τα διαθέσιμα πεδία εξαγωγής. Δεν αποτελεί δήλωση μεταβολών ή οδηγία υποβολής.");
        counts = new(added, removed, changed, same, review);
        return report.AppendLine().Append(detail).ToString();
    }

    // ---------- φύλλο μεταφοράς για συμπλήρωση στο myAADE ----------
    /// Λίστα (αρ. στήλης Ε9, τίτλος, τιμή) με τη σειρά του εντύπου, μόνο για τα συμπληρωμένα πεδία.
    public static List<(string No, string Title, string Value)> Fields(PropertyItem p)
    {
        bool f = p.Kind == PropKind.Field;
        var spec = f ? E9Excel.Table2 : E9Excel.Table1; var cells = f ? E9Excel.Row2(p) : E9Excel.Row1(p);
        var res = new List<(string, string, string)>();
        for (int i = 0; i < spec.Length; i++)
            if (cells[i] != "") res.Add((spec[i].No, (spec[i].Group != "" ? spec[i].Group + " – " : "") + spec[i].Title, cells[i]));
        return res;
    }

    /// Οδηγός πεδίο-πεδίο (για αντιγραφή/επικόλληση στη φόρμα του myAADE) – ένα ακίνητο ανά ενότητα.
    public static string FieldGuide(IEnumerable<PropertyItem> props)
    {
        var sb = new StringBuilder(); int n = 0;
        foreach (var p in props)
        {
            n++; sb.AppendLine($"=== Ακίνητο {n}: {(string.IsNullOrWhiteSpace(p.Description) ? p.Atak : p.Description)} – {(p.Kind == PropKind.Field ? "Πίνακας 2 (γήπεδα)" : "Πίνακας 1 (οικόπεδα/κτίσματα)")} ===");
            foreach (var (no, title, val) in Fields(p)) sb.AppendLine($"({no,-3}) {title}: {val}");
            sb.AppendLine();
        }
        return sb.ToString();
    }

    /// Γραμμές TSV με τη σειρά των στηλών του εντύπου (επικόλληση σε Excel/φύλλο).
    public static string Tsv(IEnumerable<PropertyItem> props, bool fields)
    {
        var spec = fields ? E9Excel.Table2 : E9Excel.Table1; var sb = new StringBuilder();
        sb.AppendLine(string.Join("\t", spec.Select(c => "(" + c.No + ")")));
        foreach (var p in props.Where(x => (x.Kind == PropKind.Field) == fields))
        {
            // Clipboard TSV does not have a reliable quoting convention across
            // spreadsheet applications. Flatten embedded delimiters in this
            // projection only, and prevent text cells from becoming formulas.
            var cells = fields ? E9Excel.Row2(p) : E9Excel.Row1(p);
            sb.AppendLine(string.Join("\t", cells.Select(v =>
                E9Draft.NeutralizeSpreadsheetText(v.Replace('\t',' ').Replace('\r',' ').Replace('\n',' ')))));
        }
        return sb.ToString();
    }
}
