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
        string N(double v) => v.ToString("0.#####", System.Globalization.CultureInfo.InvariantCulture);
        yield return ("Εμβαδόν", N(a.Area), N(b.Area)); yield return ("Βοηθητικοί χώροι", N(a.AuxArea), N(b.AuxArea));
        yield return ("Ποσοστό συνιδιοκτησίας", N(a.OwnershipPct), N(b.OwnershipPct)); yield return ("Είδος δικαιώματος", E9Excel.EffectiveRight(a), E9Excel.EffectiveRight(b));
        yield return ("Έτος κατασκευής", a.BuildYear.ToString(), b.BuildYear.ToString()); yield return ("Κατηγορία", E9Excel.EffectiveCategory(a), E9Excel.EffectiveCategory(b));
        yield return ("Όροφος", E9Excel.EffectiveFloor(a), E9Excel.EffectiveFloor(b)); yield return ("Ειδικές συνθήκες", E9Excel.EffectiveSpecialCondition(a), E9Excel.EffectiveSpecialCondition(b));
        yield return ("Οδός", E9Excel.Caps(a.Street), E9Excel.Caps(b.Street)); yield return ("Χρήση", E9Excel.EffectiveUse(a), E9Excel.EffectiveUse(b));
        yield return ("Αρ. παροχής ρεύματος", a.PowerSupplyNo, b.PowerSupplyNo); yield return ("ΑΦΜ επικαρπωτή", a.UsufructAfm, b.UsufructAfm);
        yield return ("Ηλεκτροδοτούμενο", a.Electrified.ToString(), b.Electrified.ToString()); yield return ("Ειδική κατηγορία", a.SpecialCategoryCode, b.SpecialCategoryCode);
    }

    /// Σύγκριση προηγούμενης και τρέχουσας κατάστασης: νέα ακίνητα → κωδικός 1, αλλαγμένα → 2, διαγραμμένα → 3.
    public static List<E9Change> Compare(IEnumerable<PropertyItem> previous, IEnumerable<PropertyItem> current)
    {
        // Ambiguous identity must not silently discard an E9 row.
        static Dictionary<string,PropertyItem> Index(IEnumerable<PropertyItem> rows)
        {
            var result=new Dictionary<string,PropertyItem>(StringComparer.Ordinal);
            foreach(var p in rows)
                if(!result.TryAdd(KeyOf(p),p))
                    throw new InvalidOperationException("Υπάρχουν ακίνητα με ίδιο κλειδί αντιστοίχισης. Ελέγξτε ΑΤΑΚ και διεύθυνση πριν από τη σύγκριση.");
            return result;
        }
        var prev = Index(previous);
        var cur = Index(current);
        var res = new List<E9Change>();
        foreach (var (k, c) in cur)
        {
            if (!prev.TryGetValue(k, out var p)) { res.Add(new(k, "1", "Νέο ακίνητο", new(), null, c)); continue; }
            var f = Diffs(p, c).Where(d => d.A != d.B).Select(d => $"{d.Label}: {d.A} → {d.B}").ToList();
            // Compare the remaining actual declaration columns, not only the
            // common calculator fields. The change code itself is an output.
            if(p.Kind!=c.Kind)f.Add($"Είδος: {p.Kind} → {c.Kind}");
            else
            {
                bool field=p.Kind==PropKind.Field;
                var before=field?E9Excel.Row2(p):E9Excel.Row1(p);
                var after=field?E9Excel.Row2(c):E9Excel.Row1(c);
                var spec=field?E9Excel.Table2:E9Excel.Table1;
                // The original named comparisons already cover these columns.
                var covered=field?new HashSet<int>{5,23,24,26,27,28}:
                    new HashSet<int>{5,17,18,19,20,21,23,24,25,27,28,30,31,33,35,36,37,38};
                for(int i=0;i<spec.Length-1;i++)
                    if(!covered.Contains(i)&&before[i]!=after[i])
                        f.Add($"({spec[i].No}) {spec[i].Title}: {before[i]} → {after[i]}");
            }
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
        foreach (var p in props.Where(x => (x.Kind == PropKind.Field) == fields)) sb.AppendLine(string.Join("\t", fields ? E9Excel.Row2(p) : E9Excel.Row1(p)));
        return sb.ToString();
    }
}
