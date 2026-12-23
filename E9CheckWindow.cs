using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using EnfiaPro.Models;
using EnfiaPro.Services;
namespace EnfiaPro;

/// «Έλεγχος Ε9: φόροι & πρόστιμα» – αναζήτηση στις βάσεις δεδομένων της εφαρμογής, έλεγχος πληρότητας, ΕΝΦΙΑ και πρόστιμα/τόκοι.
public class E9CheckWindow : Window
{
    readonly Rules rules; readonly IList<PropertyItem> props; readonly ZoneService zones; readonly AdminService admin; readonly CommercialValueService cv;
    readonly HouseholdInfo household; readonly int taxYear; readonly string ownerAfm, repAfm;
    readonly TextBox tChangeYear = new() { Width = 70 }, tSubmitted = new() { Width = 100 }, tDiff = new() { Width = 90, Text = "0" }, tYears = new() { Width = 40, Text = "1" },
                     tIssued = new() { Width = 100 }, tPaid = new() { Width = 100 }, tUnpaid = new() { Width = 90, Text = "0" }, tOut = new();
    readonly CheckBox cInacc = new() { Content = "Το Ε9 είναι ανακριβές", Margin = new Thickness(0, 4, 12, 4) };

    public E9CheckWindow(Rules r, IList<PropertyItem> p, ZoneService z, AdminService a, CommercialValueService c, HouseholdInfo h, int year, string ownerAfm, string repAfm)
    {
        rules = r; props = p; zones = z; admin = a; cv = c; household = h; taxYear = year; this.ownerAfm = ownerAfm; this.repAfm = repAfm;
        Title = "Έλεγχος Ε9: φόροι και πρόστιμα"; Width = 980; Height = 760; MinWidth = 720; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SetResourceReference(BackgroundProperty, "BgBrush"); SetResourceReference(ForegroundProperty, "FgBrush"); FontFamily = new System.Windows.Media.FontFamily("Segoe UI");
        SetResourceReference(FontSizeProperty, "AppFontSize");
        tChangeYear.Text = (year - 1).ToString();

        var root = new DockPanel { Margin = new Thickness(12) };
        var wrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        TextBlock? label=null;
        void L(string t) { label=new TextBlock { Text=t,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,4,4,4) };wrap.Children.Add(label); }
        void Add(UIElement e)
        {
            if(e is FrameworkElement fe)fe.Margin=new Thickness(0,4,14,4);
            if(label!=null&&e is TextBox)
            {
                System.Windows.Automation.AutomationProperties.SetLabeledBy(e,label);
                System.Windows.Automation.AutomationProperties.SetName(e,label.Text);
            }
            label=null;wrap.Children.Add(e);
        }
        L("Έτος μεταβολής:"); Add(tChangeYear);
        L("Ημ. υποβολής Ε9 (ηη/μμ/εεεε, κενό = δεν έχει υποβληθεί):"); Add(tSubmitted);
        Add(cInacc); L("Διαφορά φόρου (€):"); Add(tDiff); L("Έτη με ίδιες μεταβολές:"); Add(tYears);
        L("Πρώτη έκδοση πράξεων ΕΝΦΙΑ (ηη/μμ/εεεε):"); Add(tIssued); L("Ημ. καταβολής (κενό = σήμερα):"); Add(tPaid);
        L("Ανεξόφλητος / εκπρόθεσμα καταβληθείς φόρος (€, 0 = ο ΕΝΦΙΑ του ελέγχου):"); Add(tUnpaid);
        var run = new Button { Content = "▶ Εκτέλεση ελέγχου" }; run.Click += (_, _) => Run(); wrap.Children.Add(run);
        var copy = new Button { Content = "Αντιγραφή αποτελέσματος" }; copy.Click += (_, _) =>
        {
            if(Dlg.Show("Το αποτέλεσμα μπορεί να περιέχει προσωπικά ή οικονομικά δεδομένα. Αντιγραφή στο πρόχειρο;","ΕΝΦΙΑ Pro",
                MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
            try { Clipboard.SetText(tOut.Text); }
            catch { Dlg.Show("Η αντιγραφή δεν ολοκληρώθηκε.","ΕΝΦΙΑ Pro",MessageBoxButton.OK,MessageBoxImage.Warning); }
        }; wrap.Children.Add(copy);
        DockPanel.SetDock(wrap, Dock.Top); root.Children.Add(wrap);
        System.Windows.Automation.AutomationProperties.SetName(tOut,"Αποτέλεσμα ελέγχου Ε9");
        tOut.IsReadOnly = true; tOut.FontFamily = new System.Windows.Media.FontFamily("Consolas"); tOut.TextWrapping = TextWrapping.Wrap; tOut.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        tOut.Text = "Συμπληρώστε τα στοιχεία (αν υπάρχουν) και πατήστε «Εκτέλεση ελέγχου».";
        root.Children.Add(tOut); Content = root;
    }

    static decimal D(string t) => Services.GreekNumber.Parse(t);
    static DateTime? Dt(string t) => DateTime.TryParseExact(t.Trim(), "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

    void Run()
    {
        var sb = new StringBuilder(); var audit = new E9AuditService(rules);
        sb.AppendLine($"ΕΛΕΓΧΟΣ Ε9 – {DateTime.Now:dd/MM/yyyy HH:mm} – έτος φορολογίας ΕΝΦΙΑ {taxYear} – κανόνες {rules.Version}");
        var pend = LawWatchService.LoadState();
        if (pend.PendingCount > 0) sb.AppendLine($"⚠ ΕΚΚΡΕΜΟΥΝ {pend.PendingCount} μη ελεγμένες αλλαγές νομοθεσίας – τα αποτελέσματα μπορεί να είναι ανακριβή.");
        if ((DateTime.Now - pend.LastRun).TotalDays > 30) sb.AppendLine("⚠ Δεν έχει γίνει έλεγχος τροποποιήσεων νομοθεσίας τις τελευταίες 30 ημέρες.");

        // 1. Αναζήτηση στις βάσεις δεδομένων της εφαρμογής
        sb.AppendLine().AppendLine("1. ΑΝΑΖΗΤΗΣΗ ΣΤΙΣ ΒΑΣΕΙΣ ΔΕΔΟΜΕΝΩΝ");
        int filled = 0;
        foreach (var p in props)
        {
            string n = string.IsNullOrWhiteSpace(p.Description) ? "(χωρίς περιγραφή)" : p.Description;
            double x = p.CoordX, y = p.CoordY;
            if ((x == 0 || y == 0) && p.TopoVertices.Count > 0) { x = p.TopoVertices.Average(v => v.X); y = p.TopoVertices.Average(v => v.Y); }
            if (x != 0 && y != 0 && zones.Files.Any())
            {
                try
                {
                    var hit = zones.LookupEgsa87(x, y, string.IsNullOrWhiteSpace(p.Unit) ? null : p.Unit);
                    if (hit == null) sb.AppendLine($"  • {n}: δεν βρέθηκε ζώνη στα αρχεία ζωνών.");
                    else
                    {
                        if (p.ZonePrice <= 0 && p.Kind == PropKind.Building) { p.ZonePrice = hit.Price; filled++; sb.AppendLine($"  • {n}: τιμή ζώνης {hit.Price:N0} €/τ.μ. ({hit.Kind}, {hit.Unit}) – συμπληρώθηκε." + (hit.OutOfZoneFallback ? " ⚠ εκτός ζώνης" : "")); }
                        else sb.AppendLine($"  • {n}: βάση ζωνών → {hit.Price:N0} €/τ.μ.; στο ακίνητο: {p.ZonePrice:N0}." + (Math.Abs(hit.Price - p.ZonePrice) > 0.5 && p.ZonePrice > 0 ? " ⚠ ΔΙΑΦΟΡΑ – ελέγξτε." : ""));
                    }
                }
                catch (Exception ex) { sb.AppendLine($"  • {n}: σφάλμα ζωνών: {ex.Message}"); }
            }
            else if (p.ZonePrice <= 0 && p.Kind == PropKind.Building) sb.AppendLine($"  • {n}: δεν υπάρχουν συντεταγμένες/αρχεία ζωνών – δώστε χειροκίνητα την τιμή ζώνης.");
            if (p.Kind == PropKind.Land && !string.IsNullOrWhiteSpace(p.Community))
            { var before = p.ObjectiveValue; cv.Estimate(p, taxYear); sb.AppendLine(p.ObjectiveValue != before ? $"  • {n}: εκτίμηση αξίας από τη βάση εμπορικών/αντικειμενικών αξιών: {p.ObjectiveValue:N0} €." : $"  • {n}: δεν υπάρχει εγγραφή στη βάση αξιών."); }
        }
        if (!zones.Files.Any()) sb.AppendLine("  (δεν υπάρχουν αρχεία ζωνών .geojson· βλ. Ρυθμίσεις → Δεδομένα)");
        if (!admin.Loaded) sb.AppendLine("  (δεν υπάρχουν όρια διοικητικών υποδιαιρέσεων)");

        // 2. Πληρότητα
        sb.AppendLine().AppendLine("2. ΠΛΗΡΟΤΗΤΑ / ΣΥΝΕΠΕΙΑ ΣΤΟΙΧΕΙΩΝ Ε9");
        if (!string.IsNullOrWhiteSpace(ownerAfm) && !E9AuditService.ValidAfm(ownerAfm)) sb.AppendLine("  ⚠ Μη έγκυρος ΑΦΜ υπόχρεου.");
        else if (string.IsNullOrWhiteSpace(ownerAfm)) sb.AppendLine("  ⚠ Δεν έχει δοθεί ΑΦΜ υπόχρεου.");
        if (!string.IsNullOrWhiteSpace(repAfm) && !E9AuditService.ValidAfm(repAfm)) sb.AppendLine("  ⚠ Μη έγκυρος ΑΦΜ εκπροσώπου.");
        var warns = props.SelectMany(p => audit.Completeness(p, taxYear)).Concat(audit.FolderChecks(props)).ToList();
        if (warns.Count == 0 && props.Count > 0) sb.AppendLine("  ✔ Δεν βρέθηκαν ελλείψεις.");
        foreach (var w in warns) sb.AppendLine("  ⚠ " + w);
        if (props.Count == 0) sb.AppendLine("  (δεν υπάρχουν ακίνητα)");

        // 3. ΕΝΦΙΑ
        sb.AppendLine().AppendLine($"3. ΕΝΦΙΑ {taxYear}");
        decimal? enfia = null;
        try
        {
            var r = new EnfiaCalculator(rules).Calculate(props, taxYear, household); enfia = r.Final;
            foreach (var i in r.Items) sb.AppendLine($"  • {i.Description}: αξία {i.Value:N0} €, κύριος {i.MainTax:N2} €, πρόσθετος {i.AdditionalTax:N2} €");
            foreach (var s in r.Steps ?? new()) sb.AppendLine("  " + s);
            foreach (var w in r.Warnings) sb.AppendLine("  ⚠ " + w);
        }
        catch (Exception ex) { sb.AppendLine("  Σφάλμα υπολογισμού: " + ex.Message); }

        // 4. Πρόστιμα και τόκοι
        sb.AppendLine().AppendLine("4. ΠΡΟΣΤΙΜΑ ΚΑΙ ΤΟΚΟΙ (ΚΦΔ ν.5104/2024, ΚΦΠ ν.5219/2025)");
        if (!enfia.HasValue)
        {
            sb.AppendLine("  Δεν υπολογίζονται πρόστιμα και τόκοι όταν ο βασικός υπολογισμός ΕΝΦΙΑ δεν είναι διαθέσιμος. Δεν χρησιμοποιείται πλασματικός μηδενικός φόρος.");
            tOut.Text = sb.ToString();
            return;
        }
        var invalid = new[] { (tChangeYear, "Έτος μεταβολής", true), (tDiff, "Διαφορά φόρου", false), (tYears, "Έτη με ίδιες μεταβολές", true), (tUnpaid, "Ανεξόφλητος φόρος", false) }
            .Where(f => !Services.GreekNumber.IsValidInput(f.Item1.Text, f.Item3)).Select(f => f.Item2)
            .Concat(new[] { (tSubmitted, "Ημερομηνία υποβολής"), (tIssued, "Ημερομηνία εκκαθαριστικού"), (tPaid, "Ημερομηνία πληρωμής") }.Where(f => f.Item1.Text.Trim() != "" && Dt(f.Item1.Text) == null).Select(f => f.Item2 + " (ηη/μμ/εεεε)")).ToList();
        if (invalid.Count > 0)
        {
            sb.AppendLine("  ⚠ Δεν υπολογίστηκαν. Διορθώστε: " + string.Join(", ", invalid) + ".");
            tOut.Text = sb.ToString();
            return;
        }
        int cy = (int)D(tChangeYear.Text); if (cy < 2000) cy = taxYear - 1;
        var unpaid = D(tUnpaid.Text) > 0 ? D(tUnpaid.Text) : 0m;
        var inp = new PenaltyInput
        {
            ChangeYear = cy, SubmittedOn = Dt(tSubmitted.Text), Inaccurate = cInacc.IsChecked == true, TaxDifference = D(tDiff.Text), TaxPerDeclaration = enfia.Value,
            YearsWithSameChanges = Math.Max(1, (int)D(tYears.Text)), EnfiaIssuedOn = Dt(tIssued.Text), PaidOn = Dt(tPaid.Text), UnpaidTax = unpaid
        };
        var pr = audit.Penalties(inp);
        foreach (var l in pr.Lines) sb.AppendLine("  • " + l);
        sb.AppendLine($"  ΣΥΝΟΛΟ προστίμων/τόκων: {pr.Total:N2} €  (πρόστιμο Ε9 {pr.E9Fine:N2} + πρόστιμο διαφοράς {pr.DifferenceFine:N2} + ψηφιακό τέλος {pr.DigitalFee:N2} + τόκοι {pr.Interest:N2})");
        if (unpaid == 0m) sb.AppendLine("  (για υπολογισμό τόκων δώστε ανεξόφλητο φόρο και ημερομηνίες)");
        sb.AppendLine().AppendLine("Ενδεικτικός έλεγχος – όχι υποκατάστατο της πράξης διοικητικού προσδιορισμού της ΑΑΔΕ. Το πρόστιμο εκπρόθεσμης υποβολής δεν επιβάλλεται στις πράξεις ΕΝΦΙΑ που συντίθενται μηχανογραφικά.");
        tOut.Text = sb.ToString();
    }
}
