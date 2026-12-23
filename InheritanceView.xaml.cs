using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using EnfiaPro.Models;
using EnfiaPro.Services;
namespace EnfiaPro;

public partial class InheritanceView : UserControl
{
    readonly Rules rules; readonly IEnumerable<PropertyItem> estate; readonly ObservableCollection<Heir> heirs = new();
    public InheritanceView(Rules r, IEnumerable<PropertyItem> props)
    { InitializeComponent(); Ui.AddResultButtons(Out, "Klironomia"); Ui.EnterToCalc(this, () => Calc(this, new RoutedEventArgs())); rules = r; estate = props; Heirs.ItemsSource = heirs; heirs.Add(new Heir { Name = "Κληρονόμος 1" }); Death_Changed(this, null!); }
    static readonly Dictionary<string, string> Hdr = new()
    {
        ["Name"] = "Ονοματεπώνυμο", ["Category"] = "Κατηγορία (Α/Β/Γ· Β2 = πατριοί/γαμπροί/πεθεροί μόνο για θανάτους 2002)", ["SharePct"] = "Μερίδα (%)", ["SpouseOrMinorChild"] = "Σύζυγος/ανήλικο τέκνο",
        ["OtherExemption"] = "Άλλη απαλλαγή (€) – π.χ. κοινοί λογαριασμοί, δωρεά γονέα που επιστρέφει (άρθρο 75 παρ.2β,δ)", ["FullyExempt"] = "Πλήρης απαλλαγή (π.χ. στρατιωτικός σε υπηρεσία, Δημόσιο – άρθρο 75)", ["FirstHome"] = "Απαλλαγή πρώτης κατοικίας", ["HomeValue"] = "Αξία κατοικίας/οικοπέδου (€)",
        ["HomeIsPlot"] = "Οικόπεδο (όχι κατοικία)", ["Married"] = "Έγγαμος / γονέας με επιμέλεια", ["Children"] = "Τέκνα (προσαύξηση)",
        ["WholeFullOwnership"] = "Εξ ολοκλήρου πλήρης κυριότητα", ["MinorAge"] = "Ηλικία ανηλίκου (καθεστώτα 1984–1991)", ["Disabled67"] = "Αναπηρία ≥67%",
        ["AgriValue"] = "Αξία γεωργικής έκτασης (€) – γεωργικά αφορολόγητα 1979–2010", ["AgriStremmata"] = "Στρέμματα έκτασης", ["Farmer"] = "Κληρονόμος αγρότης (κύριο επάγγελμα)", ["YoungFarmer"] = "Νέος αγρότης", ["DeceasedFarmer"] = "Ο θανών ήταν αγρότης", ["AgriPriorExempt"] = "Προηγούμενο αφορολόγητο έκτασης (€) – δωρεές", ["AgriPriorStremmata"] = "Προηγούμενα στρέμματα"
    };
    static readonly Dictionary<string, string> Tips = new()
    {
        ["AgriValue"] = "Αξία της γεωργικής/κτηνοτροφικής έκτασης (με τις εγκαταστάσεις που την εξυπηρετούν) που περιέρχεται σε αυτόν τον κληρονόμο.",
        ["AgriStremmata"] = "Στρέμματα της έκτασης. Απαιτούνται για το αφορολόγητο ανά στρέμμα (1979–2004).",
        ["Farmer"] = "Ασχολείται προσωπικά και κατά κύριο επάγγελμα με τη γεωργία/κτηνοτροφία (προϋπόθεση του αφορολόγητου έκτασης).",
        ["YoungFarmer"] = "Νέος αγρότης κατά το άρθρο 1 ν.2520/1997 (π.χ. έως 40 ετών, πράσινο πιστοποιητικό): 75% και μεγαλύτερο πολλαπλάσιο αφορολόγητου 1997–2004.",
        ["DeceasedFarmer"] = "Ο θανών ασχολούνταν κατά κύριο επάγγελμα με γεωργικές εργασίες – προϋπόθεση της πρόσθετης έκπτωσης Γ΄ (πολλαπλάσιο του αφορολόγητου).",
        ["AgriPriorExempt"] = "Για δωρεές: αφορολόγητο έκτασης που έχει ήδη δοθεί από τον ίδιο δωρητή στον ίδιο δωρεοδόχο (αθροιστικό όριο).",
        ["FirstHome"] = "Ειδική απαλλαγή πρώτης κατοικίας κληρονομιάς: ο κληρονόμος πληροί τις προϋποθέσεις (δεν ελέγχονται αυτόματα).",
        ["HomeValue"] = "Αξία της κατοικίας/οικοπέδου που περιέρχεται σε αυτόν τον κληρονόμο.",
        ["Disabled67"] = "Αναπηρία τουλάχιστον 67%: μείωση φόρου/πρόσθετο αφορολόγητο ανά περίοδο.",
        ["MinorAge"] = "Ηλικία ανηλίκου τέκνου του κληρονομουμένου (0–18)· δίνει μεγαλύτερη μείωση φόρου σε θανάτους 1984–1991.",
    };
    static readonly HashSet<string> HomeCols = new() { "FirstHome", "HomeValue", "HomeIsPlot", "Married", "Children", "WholeFullOwnership" };
    static readonly HashSet<string> AgriCols = new() { "AgriValue", "AgriStremmata", "Farmer", "YoungFarmer", "DeceasedFarmer", "AgriPriorExempt", "AgriPriorStremmata" };
    readonly Dictionary<string, DataGridColumn> cols = new();
    void Grp_Changed(object? s, RoutedEventArgs? e) => ApplyGroups();
    void ApplyGroups()
    {
        bool home = GrpHome?.IsChecked == true, agri = GrpAgri?.IsChecked == true;
        foreach (var (name, col) in cols) col.Visibility = HomeCols.Contains(name) ? (home ? Visibility.Visible : Visibility.Collapsed) : AgriCols.Contains(name) ? (agri ? Visibility.Visible : Visibility.Collapsed) : Visibility.Visible;
    }
    /// Αν κάποιος κληρονόμος έχει στοιχεία σε κρυμμένη ομάδα, η ομάδα εμφανίζεται (ώστε να φαίνονται οι τιμές που επηρεάζουν τον υπολογισμό).
    void RevealUsedGroups()
    {
        if (heirs.Any(h => h.FirstHome || h.HomeValue > 0 || h.Married || h.Children > 0)) GrpHome.IsChecked = true;
        if (heirs.Any(h => h.AgriValue > 0 || h.Farmer || h.YoungFarmer || h.DeceasedFarmer)) GrpAgri.IsChecked = true;
    }
    void Heirs_Column(object? s, DataGridAutoGeneratingColumnEventArgs e)
    {
        cols[e.PropertyName] = e.Column;
        if (e.PropertyName == "Relation")
            e.Column = new DataGridComboBoxColumn { Header = "Σχέση με τον θανόντα (δίνει αυτόματα την κατηγορία)", ItemsSource = Kinship.Labels, SelectedValuePath = "Key", DisplayMemberPath = "Value", SelectedValueBinding = new System.Windows.Data.Binding("Relation"), MinWidth = 220 };
        else
        {
            if (Hdr.TryGetValue(e.PropertyName, out var h)) e.Column.Header = Tips.TryGetValue(e.PropertyName, out var tip) ? new TextBlock { Text = h, TextWrapping = TextWrapping.Wrap, ToolTip = tip } : h;
            if (e.Column is DataGridTextColumn { Binding: System.Windows.Data.Binding number } && Services.GreekNumberConverter.Handles(e.PropertyType)) number.Converter = Services.GreekNumberConverter.Instance;
            e.Column.MinWidth = 90;
        }
        ApplyGroups();
    }
    /// Δείχνει αμέσως ποιο καθεστώς (νόμος) θα εφαρμοστεί για την ημερομηνία θανάτου.
    void Death_Changed(object s, TextChangedEventArgs e)
    {
        if (RegimeInfo == null) return;
        if (!DateTime.TryParseExact(Death.Text, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dd)) { RegimeInfo.Text = "Πληκτρολογήστε ημερομηνία θανάτου ηη/μμ/εεεε."; return; }
        try { var rg = new InheritanceCalculator(rules).RegimeFor(dd); RegimeInfo.Text = rg.Type == "missing" ? "⚠ " + rg.Note : "Εφαρμόζεται: " + (rg.Law != "" ? rg.Law : rg.Id) + (rg.Verify ? "  (μερικώς ανεπαλήθευτο)" : ""); }
        catch (Exception ex) { RegimeInfo.Text = "⚠ " + ex.Message; }
    }
    /// Εξ αδιαθέτου διαδοχή 1ης τάξης (σύζυγος + τέκνα): πριν 16/9/2026 ΑΚ 1820 (σύζυγος ¼)· από 16/9/2026 ν.5303/2026 (σύζυγος ⅓ με 1 τέκνο, ¼ με 2+). Δεν καλύπτει εγγόνια/άλλες τάξεις.
    void Intestate(object s, RoutedEventArgs e)
    {
        if (!DateTime.TryParseExact(Death.Text, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dd)) { Out.Text = "Μη έγκυρη ημερομηνία θανάτου."; return; }
        if (Ui.RejectInvalidNumbers(Out, (IntKids, "Τέκνα", true))) return;
        int n = (int)P(IntKids.Text); bool sp = IntSpouse.IsChecked == true;
        if (n == 0) { Out.Text = "Δώστε τουλάχιστον 1 τέκνο (η εφαρμογή καλύπτει μόνο την 1η τάξη: σύζυγος + τέκνα)."; return; }
        bool newLaw = dd >= new DateTime(2026, 9, 16); decimal spouse = !sp ? 0m : newLaw && n == 1 ? 100m / 3m : 25m;
        heirs.Clear();
        if (sp) heirs.Add(new Heir { Name = "Σύζυγος", Relation = "spouse", Category = "A", SharePct = (double)Math.Round(spouse, 4), SpouseOrMinorChild = true });
        for (int i = 1; i <= n; i++) heirs.Add(new Heir { Name = "Τέκνο " + i, Relation = "child", Category = "A", SharePct = (double)Math.Round((100m - spouse) / n, 4) });
        Out.Text = $"Μερίδες εξ αδιαθέτου ({(newLaw ? "ν.5303/2026, ισχύς 16/9/2026" : "ΑΚ 1820 πριν το ν.5303/2026")}): σύζυγος {spouse:0.##}%, κάθε τέκνο {(100m - spouse) / n:0.##}%. Ισχύει μόνο για την 1η τάξη χωρίς διαθήκη· για εγγόνια, γονείς/αδέλφια ή διαθήκη προσαρμόστε χειροκίνητα. Η μεταβατική εφαρμογή του ν.5303/2026 σε θανάτους πριν τις 16/9/2026 (αν δεν έχει ασκηθεί αγωγή διανομής) πρέπει να ελεγχθεί.";
    }
    public Action<IEnumerable<PropertyItem>>? AddToFolder { get; set; }
    /// Αντίγραφα των ακινήτων του θανόντος για έναν κληρονόμο: ποσοστό = ποσοστό θανόντος × μερίδα κληρονόμου/100 (για το Ε9 του κληρονόμου).
    public static List<PropertyItem> HeirCopies(IEnumerable<PropertyItem> estate, Heir h)
    {
        var list = new List<PropertyItem>();
        foreach (var p in estate)
        {
            var c = System.Text.Json.JsonSerializer.Deserialize<PropertyItem>(System.Text.Json.JsonSerializer.Serialize(p))!;
            c.TopoVertices = new(p.TopoVertices); c.Description = p.Description + " – κληρονομιά " + h.Name; c.OwnershipPct = Math.Round(p.OwnershipPct * h.SharePct / 100.0, 4); list.Add(c);
        }
        return list;
    }
    void ToFolder(object s, RoutedEventArgs e)
    {
        if (Heirs.SelectedItem is not Heir h) { Out.Text = "Επιλέξτε πρώτα έναν κληρονόμο στον πίνακα."; return; }
        if (AddToFolder == null) { Out.Text = "Δεν υπάρχει ενεργός φάκελος."; return; }
        var copies = HeirCopies(estate, h); if (copies.Count == 0) { Out.Text = "Ο φάκελος δεν έχει ακίνητα για μεταφορά."; return; }
        AddToFolder(copies); Out.Text = $"Προστέθηκαν {copies.Count} ακίνητα για τον κληρονόμο «{h.Name}» (ποσοστό × μερίδα {h.SharePct:0.##}%). Συμπληρώστε αιτία κτήσης/ημερομηνία στο Ε9.";
    }
    public void StartWizard() => Wizard(this, new RoutedEventArgs());
    void Wizard(object s, RoutedEventArgs e)
    {
        var w = new InheritanceWizard(Death.Text);
        if (w.ShowDialog() != true || w.Result is not { } a) return;
        Death.Text = a.Death; IntSpouse.IsChecked = a.Spouse; IntKids.Text = a.Kids.ToString(); Shares.Text = a.Listed; Other.Text = a.Other; Debts.Text = a.Debts; Late.Text = a.Late;
        Intestate(this, new RoutedEventArgs());
        if (heirs.Count > 0) Calc(this, new RoutedEventArgs());
    }
    void AddHeir(object s, RoutedEventArgs e) => heirs.Add(new Heir { Name = $"Κληρονόμος {heirs.Count + 1}", SharePct = 0 });
    static decimal P(string t) => Services.GreekNumber.Parse(t);
    void Calc(object s, RoutedEventArgs e)
    {
        if (Ui.RejectInvalidNumbers(Out, (Shares, "Εισηγμένες μετοχές", false), (Unlisted, "Μη εισηγμένες μετοχές", false), (Money, "Χρηματικά ποσά", false), (Other, "Λοιπά περιουσιακά", false),
            (Debts, "Χρέη", false), (Late, "Μήνες καθυστέρησης", true))) return;
        try
        {
            RevealUsedGroups();
            if (!DateTime.TryParseExact(Death.Text, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dd)) { Out.Text = "Μη έγκυρη ημερομηνία θανάτου."; return; }
            var r = new InheritanceCalculator(rules).Calculate(dd, estate, P(Shares.Text), P(Other.Text), P(Debts.Text), heirs, (int)P(Late.Text), P(Unlisted.Text), P(Money.Text));
            var sb = new StringBuilder($"Καθεστώς {r.Regime}\nΑκίνητα {r.RealEstate:N2}€ | Λοιπά {r.Other:N2}€ | Χρέη {r.Debts:N2}€ | Καθαρή περιουσία {r.Net:N2}€\n\n");
            foreach (var h in r.Heirs) sb.AppendLine($"{h.Name} (Κατ. {h.Category}): μερίδα {h.Share:N2}€ → φόρος {h.Tax:N2}€ + καθυστέρηση {h.LatePenalty:N2}€");
            sb.AppendLine($"\nΣΥΝΟΛΟ ΦΟΡΟΥ ≈ {r.TotalTax:N2}€");
            foreach (var w in r.Warnings) sb.AppendLine("⚠ " + w);
            if (dd >= new DateTime(2002, 1, 1))
                sb.AppendLine($"\n📅 Προθεσμία δήλωσης: {dd.AddMonths(6):dd/MM/yyyy} (6 μήνες από τον θάνατο ή τη δημοσίευση της διαθήκης)· {dd.AddYears(1):dd/MM/yyyy} (1 έτος) αν ο θανών απεβίωσε στην αλλοδαπή ή ο κληρονόμος διέμενε στην αλλοδαπή (άρθρο 62 ν.2961/2001· για θανάτους μετά το 2025 ελέγξτε τον ΚΦΠ). Η προθεσμία παρατείνεται έως 3 μήνες με αίτηση.");
            Out.Text = sb.ToString();
        }
        catch (Exception ex) { Out.Text = "Σφάλμα: " + ex.Message; }
    }
}
