using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using EnfiaPro.Models;
using EnfiaPro.Services;
namespace EnfiaPro;

/// Αρχική σελίδα: σύνοψη του φακέλου πελάτη με κάρτες και γρήγορες ενέργειες.
public class DashboardView : UserControl
{
    public DashboardView(IList<PropertyItem> props, Rules rules, int year, HouseholdInfo household, ObservableCollection<E9Declaration> e9, string? file,
                         Action<string> go, Action e9Check, Action lawCheck, IReadOnlyList<string>? recent = null, Action<string>? openRecent = null)
    {
        var root = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        int h = DateTime.Now.Hour; string hello = h < 12 ? "Καλημέρα" : h < 18 ? "Καλό απόγευμα" : "Καλησπέρα";
        root.Children.Add(new TextBlock { Text = hello + "!", FontSize = 22, FontWeight = FontWeights.SemiBold });
        root.Children.Add(Ui.Muted(new TextBlock { Text = file == null ? "Φάκελος χωρίς τίτλο – αποθηκεύστε τον με Ctrl+S." : "Φάκελος: " + Path.GetFileName(file), Margin = new Thickness(0, 2, 0, 14) }));

        var law = LawWatchService.LoadState(); int pend = law.PendingCount;
        if (pend > 0 || LawReviewOverdue(law.LastRun, DateTime.Now))
        {
            var b = new Border { Padding = new Thickness(12), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 0, 14), Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(40, 230, 150, 0)), BorderThickness = new Thickness(1), BorderBrush = System.Windows.Media.Brushes.Orange };
            b.Child = new TextBlock { TextWrapping = TextWrapping.Wrap, Text = pend > 0 ? $"⚠ {pend} μη ελεγμένες αλλαγές νομοθεσίας – τα αποτελέσματα μπορεί να είναι ανακριβή. Ανοίξτε «Βάση κανόνων → Έλεγχος τροποποιήσεων»." : "⚠ Δεν έχει γίνει έλεγχος τροποποιήσεων νομοθεσίας τις τελευταίες 30 ημέρες." };
            root.Children.Add(b);
        }

        var cards = ResponsivePanel(285, 4);
        int b1 = props.Count(p => p.Kind == PropKind.Building), l1 = props.Count(p => p.Kind == PropKind.Land), f1 = props.Count(p => p.Kind == PropKind.Field);
        cards.Children.Add(Card("🏠", "Ακίνητα", props.Count.ToString(), $"{b1} κτίσματα · {l1} οικόπεδα · {f1} γήπεδα", () => go("props")));
        decimal value = props.Where(p => p.Kind != PropKind.Field).Sum(p => Money.D(p.ObjectiveValue) * Money.D(p.OwnershipPct) / 100m);
        cards.Children.Add(Card("💶", "Αντικειμενική αξία (με ποσοστά)", value.ToString("N0") + " €", "άθροισμα όσων έχουν συμπληρωθεί", () => go("props")));
        string enfia = "—", enfiaSub = "δεν υπάρχουν ακίνητα";
        if (props.Count > 0)
            try
            {
                var r = new EnfiaCalculator(rules).Calculate(props, year, household);
                enfia = r.Final.ToString("N2") + " €"; enfiaSub = $"έτος {year} · έκπτωση {r.DiscountPct}% · προσαύξηση {r.SurchargePct}%" + (r.LowIncomePct > 0 ? $" · μείωση {r.LowIncomePct}%" : "");
            }
            catch (Exception ex) { enfiaSub = "σφάλμα: " + ex.Message; }
        cards.Children.Add(Card("🧮", $"ΕΝΦΙΑ {year} (ενδεικτικά)", enfia, enfiaSub, () => go("enfia")));
        cards.Children.Add(Card("📅", "Δηλώσεις Ε9 ανά έτος", e9.Count.ToString(), e9.Count == 0 ? "καμία τοπική εικόνα" : string.Join(", ", e9.Select(x => x.Year).Distinct().OrderByDescending(x => x)), () => go("e9y")));
        cards.Children.Add(Card("⚖", "Νομοθεσία", LawReviewStatus(pend, law.LastRun, DateTime.Now), law.LastRun == default ? "δεν έχει γίνει έλεγχος" : "τελευταίος έλεγχος " + law.LastRun.ToString("dd/MM/yyyy HH:mm"), () => go("rules")));
        var audit = new E9AuditService(rules); var warns = props.SelectMany(p => audit.Completeness(p, year)).Concat(audit.FolderChecks(props)).ToList();
        cards.Children.Add(Card("✅", "Πληρότητα στοιχείων Ε9", warns.Count == 0 ? (props.Count == 0 ? "—" : "ΟΚ") : warns.Count + " ελλείψεις", warns.Count == 0 ? "δεν βρέθηκαν ελλείψεις" : warns[0], () => e9Check()));
        root.Children.Add(cards);

        if (recent is { Count: > 0 } && openRecent != null)
        {
            root.Children.Add(new TextBlock { Text = "Πρόσφατοι φάκελοι πελατών", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 4) });
            var rp = ResponsivePanel(200, 6);
            foreach (var f in recent.Take(6)) { var path = f; rp.Children.Add(Tile("📂", Path.GetFileNameWithoutExtension(path), Path.GetDirectoryName(path) ?? "", () => openRecent(path))); }
            root.Children.Add(rp);
        }
        root.Children.Add(new TextBlock { Text = "Γρήγορες ενέργειες", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 10, 0, 4) });
        var acts = ResponsivePanel(200, 6);
        acts.Children.Add(Tile("＋", "Νέο ακίνητο", "Καταχώριση κτίσματος, οικοπέδου ή γηπέδου", () => go("props:new")));
        acts.Children.Add(Tile("📥", "Εισαγωγή Ε9", "Δηλώσεις Ε9 ανά έτος από αρχείο", () => go("e9y")));
        acts.Children.Add(Tile("🧮", "Υπολογισμός ΕΝΦΙΑ", "Ανάλυση βημάτων και σύγκριση ετών 2014–2026", () => go("enfia")));
        acts.Children.Add(Tile("📊", "Ε9 → Excel", "Έντυπο ΑΑΔΕ για αντιπαραβολή με το myAADE", () => go("cmd:e9excel")));
        acts.Children.Add(Tile("📄", "Αναφορά πελάτη", "HTML/PDF με ακίνητα, ΕΝΦΙΑ και σύγκριση ετών", () => go("cmd:report")));
        acts.Children.Add(Tile("🖨", "Εκτύπωση Ε9", "Στη διάταξη του εντύπου (Α4/Α3)", () => go("cmd:e9print")));
        acts.Children.Add(Tile("🔎", "Έλεγχος Ε9", "Πληρότητα, ΕΝΦΙΑ, πρόστιμα και τόκοι", e9Check));
        acts.Children.Add(Tile("⚖", "Έλεγχος νόμων", "Νέες τροποποιήσεις και εγκύκλιοι", lawCheck));
        acts.Children.Add(Tile("📜", "Κληρονομιά", "Φόρος αποδοχής με τον νόμο της ημερομηνίας θανάτου (από 1995)", () => go("inh")));
        acts.Children.Add(Tile("🎁", "Δωρεά / Γονική παροχή", "Κλίμακες ανά εποχή, μισός φόρος γονικής παροχής", () => go("don")));
        acts.Children.Add(Tile("🤝", "Μεταβίβαση", "ΦΜΑ, πλειστηριασμός, απαλλαγή πρώτης κατοικίας", () => go("tx")));
        acts.Children.Add(Tile("⌨", "Παλέτα εντολών", "Αναζήτηση οποιασδήποτε λειτουργίας (Ctrl+K)", () => go("cmd:palette")));
        root.Children.Add(acts);
        Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = root };
    }

    internal static bool LawReviewOverdue(DateTime lastRun, DateTime now) =>
        lastRun == default || lastRun > now || (now - lastRun).TotalDays > 30;

    internal static string LawReviewStatus(int pending, DateTime lastRun, DateTime now) =>
        pending > 0 ? pending + " εκκρεμούν" : lastRun == default ? "Δεν ελέγχθηκε" :
        LawReviewOverdue(lastRun, now) ? "Έλεγχος απαιτείται" : "ΟΚ";

    // Reuse the existing themed buttons, wrapping equally sized cards across the
    // available viewport. Reserve their existing 12 DIP right margin.
    internal static double DashboardCardWidth(double available, double preferred, int maxColumns, int count)
    {
        if (!double.IsFinite(available) || available <= 12) return 1;
        int columns = Math.Clamp((int)Math.Min(int.MaxValue, Math.Floor(available / (preferred + 12))),
            1, Math.Max(1, Math.Min(maxColumns, count)));
        return Math.Max(1, Math.Floor(available / columns) - 12);
    }

    private static WrapPanel ResponsivePanel(double preferred, int maxColumns)
    {
        var panel = new WrapPanel();
        void Reflow()
        {
            if (panel.ActualWidth <= 0) return;
            var width = DashboardCardWidth(panel.ActualWidth, preferred, maxColumns, panel.Children.Count);
            foreach (var button in panel.Children.OfType<Button>())
                if (Math.Abs(button.Width - width) > .5) button.Width = width;
        }
        panel.Loaded += (_, _) => Reflow();
        panel.SizeChanged += (_, e) => { if (e.WidthChanged) Reflow(); };
        return panel;
    }

    /// Πλακίδιο γρήγορης ενέργειας: μεγάλο εικονίδιο, τίτλος και σύντομη περιγραφή.
    static Button Tile(string icon, string title, string desc, Action click)
    {
        var sp = new StackPanel();
        var ic = new TextBlock { Text = icon, FontSize = 38, Margin = new Thickness(0, 0, 0, 6) }; ic.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
        sp.Children.Add(ic); sp.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        sp.Children.Add(Ui.Muted(new TextBlock { Text = desc, FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) }));
        var b = ActionButton(sp,title,desc,200,150,click);
        return b;
    }

    static Button Card(string icon, string title, string big, string sub, Action click)
    {
        var sp = new StackPanel();
        var top = new DockPanel();
        var glyph = new TextBlock { Text = icon, FontSize = 18, Margin = new Thickness(0, 0, 8, 0) }; DockPanel.SetDock(glyph, Dock.Left); top.Children.Add(glyph); top.Children.Add(Ui.Muted(new TextBlock { Text = title, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap }));
        sp.Children.Add(top); sp.Children.Add(new TextBlock { Text = big, TextWrapping = TextWrapping.Wrap, FontSize = 26, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 2) });
        sp.Children.Add(Ui.Muted(new TextBlock { Text = sub, FontSize = 12, TextWrapping = TextWrapping.Wrap }));
        var b = ActionButton(sp,title,big+" · "+sub,285,118,click);
        return b;
    }
    internal static Button ActionButton(UIElement content, string title, string description, double width, double minHeight, Action click)
    {
        var b = new Button { Width = width, MinHeight = minHeight, Margin = new Thickness(0,0,12,12), Content = content, ToolTip = description };
        b.SetResourceReference(FrameworkElement.StyleProperty, "DashboardActionButton");
        System.Windows.Automation.AutomationProperties.SetName(b,title);
        System.Windows.Automation.AutomationProperties.SetHelpText(b,description);
        b.Click += (_,_) => click();
        return b;
    }

}
