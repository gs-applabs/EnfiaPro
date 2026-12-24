using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using EnfiaPro.Models;
using EnfiaPro.Services;
using Microsoft.Win32;
namespace EnfiaPro;

/// Μικρό παράθυρο εισαγωγής κειμένου.
public class PromptWindow : Window
{
    readonly TextBox box = new() { Margin = new Thickness(0, 8, 0, 12) };
    public string Value => box.Text.Trim();
    public PromptWindow(string title, string label, string def)
    {
        Title = title; Width = 380; SizeToContent = SizeToContent.Height; WindowStartupLocation = WindowStartupLocation.CenterOwner; ResizeMode = ResizeMode.NoResize;
        SetResourceReference(BackgroundProperty, "BgBrush"); SetResourceReference(ForegroundProperty, "FgBrush"); FontFamily = new System.Windows.Media.FontFamily("Segoe UI");
        System.Windows.Automation.AutomationProperties.SetName(box, label);
        box.Text = def; var ok = new Button { Content = "ΟΚ", IsDefault = true, MinWidth = 80 }; ok.Click += (_, _) => DialogResult = true;
        var cancel = new Button { Content = "Ακύρωση", IsCancel = true, MinWidth = 80 };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; buttons.Children.Add(ok); buttons.Children.Add(cancel);
        var sp = new StackPanel { Margin = new Thickness(16) }; sp.Children.Add(new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap }); sp.Children.Add(box); sp.Children.Add(buttons);
        Content = sp; Loaded += (_, _) => { box.Focus(); box.SelectAll(); };
    }
    public static string? Ask(Window? owner, string title, string label, string def)
    { var w = new PromptWindow(title, label, def) { Owner = owner }; return w.ShowDialog() == true ? w.Value : null; }
}

/// «Ε9 ανά έτος»: τοπικές εικόνες δηλώσεων Ε9 (από αρχεία Excel ή από τη λίστα εργασίας). Δεν επικοινωνεί με το myAADE.
public class E9YearsView : UserControl
{
    readonly ObservableCollection<E9Declaration> years;
    readonly Func<IList<PropertyItem>> getWork; readonly Action<IEnumerable<PropertyItem>, bool> setWork; readonly Func<E9Header> getHeader;
    readonly Func<string> owner, afm; readonly Action dirty; readonly Action<string> status;
    readonly Rules? exportRules;
    readonly ComboBox list = new() { MinWidth = 260, Margin = new Thickness(0, 0, 10, 4) };
    readonly DataGrid grid = new() { AutoGenerateColumns = false, IsReadOnly = true, SelectionMode = DataGridSelectionMode.Extended, CanUserAddRows = false };
    readonly TextBlock info = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };

    public E9YearsView(ObservableCollection<E9Declaration> years, Func<IList<PropertyItem>> getWork, Action<IEnumerable<PropertyItem>, bool> setWork, Func<E9Header> getHeader,
                       Func<string> owner, Func<string> afm, Action dirty, Action<string> status, Rules? exportRules = null)
    {
        this.years = years; this.getWork = getWork; this.setWork = setWork; this.getHeader = getHeader; this.owner = owner; this.afm = afm; this.dirty = dirty; this.status = status; this.exportRules = exportRules;
        var root = new Grid { Margin = new Thickness(0) }; root.ColumnDefinitions.Add(new ColumnDefinition());

        System.Windows.Automation.AutomationProperties.SetName(list, "Επιλογή έτους δήλωσης Ε9");
        System.Windows.Automation.AutomationProperties.SetName(info, "Στοιχεία επιλεγμένης δήλωσης");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(info, System.Windows.Automation.AutomationLiveSetting.Polite);
        list.MinHeight = 34;
        list.ItemsSource = years; list.SelectionChanged += (_, _) => ShowSelected();

        // δεξιά: πληροφορίες, ενέργειες, γραμμές
        var right = new DockPanel();
        var banner = new Border { Padding = new Thickness(10), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 0, 8), BorderThickness = new Thickness(1) };
        banner.SetResourceReference(Border.BackgroundProperty, "CardBrush"); banner.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
        var notice = new DockPanel();
        var house = new System.Windows.Shapes.Path
        {
            Data = System.Windows.Media.Geometry.Parse("M1,14 L15,2 L29,14 M5,11 V28 H25 V11 M12,28 V18 H18 V28"),
            StrokeThickness = 2, StrokeLineJoin = System.Windows.Media.PenLineJoin.Round,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4,0,16,0)
        };
        house.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "FgBrush");
        notice.Children.Add(house);
        var copy = new StackPanel();
        copy.Children.Add(new TextBlock { Text = "Τοπικό αρχείο Ε9", FontWeight = FontWeights.SemiBold, FontSize = 16, Margin = new Thickness(0,0,0,4) });
        copy.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Text = "Οι εγγραφές εδώ είναι ΤΟΠΙΚΕΣ εικόνες που αποθηκεύονται μέσα στο αρχείο .enfia του πελάτη. Δεν συνδέονται με το myAADE και δεν αλλάζουν καμία δήλωση. Η εφαρμογή δεν ζητά ούτε αποθηκεύει κωδικούς myAADE." });
        notice.Children.Add(copy);
        banner.Child = notice;
        DockPanel.SetDock(banner, Dock.Top); right.Children.Add(banner);
        DockPanel.SetDock(info, Dock.Top); right.Children.Add(info);
        var acts = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) }; DockPanel.SetDock(acts, Dock.Top);
        acts.Children.Add(new TextBlock { Text = "Δήλωση:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 4) }); acts.Children.Add(list);
        acts.Children.Add(Btn("M9,1 V12 M4,7 L9,12 L14,7 M2,12 V17 H16 V12","Εισαγωγή από Excel…", Import_Click, "Εισαγωγή αρχείου Ε9 (Excel με τη διάταξη του εντύπου)"));
        acts.Children.Add(Btn("M2,2 H13 L16,5 V16 H2 Z M5,2 V7 H12 V2 M5,16 V11 H13 V16","Λίστα εργασίας → έτος…", Snapshot_Click, "Αποθήκευση της τρέχουσας λίστας ακινήτων ως δήλωση ενός έτους"));
        acts.Children.Add(Btn("M2,5 H16 M6,5 V2 H12 V5 M4,5 L5,17 H13 L14,5 M8,8 V14 M10,8 V14","Διαγραφή", Delete_Click, "Διαγραφή της τοπικής εικόνας (δεν επηρεάζει το myAADE)"));
        acts.Children.Add(Btn("M2,9 H16 M10,3 L16,9 L10,15","Αντιγραφή στη λίστα εργασίας", ToWork_Click, "Αντιγράφει τις γραμμές του επιλεγμένου έτους στη λίστα εργασίας"));
        acts.Children.Add(Btn("M2,5 H16 L12,1 M16,13 H2 L6,17","Σύγκριση δύο ετών…", CompareYears_Click, "Αναφορά διαφορών δύο τοπικών δηλώσεων χωρίς αλλαγή της λίστας εργασίας"));
        acts.Children.Add(Btn("M2,5 H16 L12,1 M16,13 H2 L6,17","Σύγκριση με τη λίστα εργασίας", Compare_Click, "Βρίσκει νέα, αλλαγμένα και διαγραμμένα ακίνητα και προτείνει κωδικούς μεταβολής"));
        acts.Children.Add(Btn("M2,16 V2 M2,16 H17 M6,12 V8 M10,12 V4 M14,12 V6","Εξαγωγή Ε9 Excel", Export_Click, "Εξαγωγή του επιλεγμένου έτους στη μορφή του εντύπου"));
        acts.Children.Add(Btn("M2,3 H16 V16 H2 Z M2,7 H16 M7,7 V16 M2,11 H16","Οδηγός πεδίων για myAADE", Guide_Click, "Αντιγράφει, γραμμή-γραμμή, τον αριθμό στήλης και την τιμή κάθε πεδίου για συμπλήρωση στη φόρμα του myAADE"));
        acts.Children.Add(Btn("M6,6 H16 V17 H6 Z M3,13 H2 V2 H12 V3","Γραμμές TSV", Tsv_Click, "Αντιγράφει τις γραμμές με τη σειρά στηλών του εντύπου"));
        right.Children.Add(acts);
        foreach (var (h, path) in new[] { ("ΑΤΑΚ", "Atak"), ("Είδος", "Kind"), ("Κατηγορία", "CategoryCode"), ("Νομός", "Unit"), ("Δήμος", "Municipality"), ("Οδός", "Street"), ("Εμβαδόν", "Area"), ("Κατανομή Ε9 (10–16)", "E9FieldAreasSummary"), ("Βοηθ.", "AuxArea"),
                  ("Ποσοστό %", "OwnershipPct"), ("Δικαίωμα", "RightCode"), ("Έτος κατ.", "BuildYear"), ("Κωδ. μεταβολής", "ChangeCode") })
            grid.Columns.Add(new DataGridTextColumn { Header = h, Binding = new System.Windows.Data.Binding(path), MinWidth = 70 });
        grid.FrozenColumnCount = 1;
        grid.MinRowHeight = 34;
        grid.EnableRowVirtualization = true;
        grid.EnableColumnVirtualization = true;
        grid.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
        grid.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        grid.UseLayoutRounding = true;
        grid.SetResourceReference(DataGrid.RowBackgroundProperty, "CardBrush");
        grid.SetResourceReference(DataGrid.AlternatingRowBackgroundProperty, "BgBrush");
        grid.SetResourceReference(DataGrid.HorizontalGridLinesBrushProperty, "LineBrush");
        grid.HeadersVisibility = DataGridHeadersVisibility.Column;
        grid.AlternationCount = 2;
        grid.GridLinesVisibility = DataGridGridLinesVisibility.Horizontal;
        System.Windows.Automation.AutomationProperties.SetName(grid, "Ακίνητα επιλεγμένου έτους Ε9");
        right.Children.Add(grid); root.Children.Add(right); Content = root;
        ShowSelected();
    }

    static UIElement Docked(UIElement e, System.Windows.Controls.Dock d) { DockPanel.SetDock(e, d); return e; }
    Button Btn(string geometry, string text, RoutedEventHandler h, string tip)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        var glyph = new System.Windows.Shapes.Path
        {
            Data = System.Windows.Media.Geometry.Parse(geometry),
            Width = 19, Height = 19, StrokeThickness = 1.6,
            StrokeLineJoin = System.Windows.Media.PenLineJoin.Round,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0,0,8,0)
        };
        glyph.SetBinding(System.Windows.Shapes.Shape.StrokeProperty, new System.Windows.Data.Binding("Foreground")
        {
            RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(Button), 1)
        });
        row.Children.Add(glyph);
        row.Children.Add(new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center });
        var b = new Button { Content = row, ToolTip = tip, MinHeight = 34, Margin = new Thickness(0,0,6,6), Padding = new Thickness(9,4,9,4) };
        System.Windows.Automation.AutomationProperties.SetName(b, text);
        b.Click += h;
        return b;
    }
    private static UIElement ReportViewer(TextBox report)
    {
        var tools = new WrapPanel { Margin = new Thickness(8, 0, 8, 4) };
        var size = new Slider
        {
            Minimum = 12, Maximum = 26, Value = report.FontSize, Width = 132,
            TickFrequency = 1, IsSnapToTickEnabled = true, SmallChange = 1, LargeChange = 2,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8,0,8,0)
        };
        System.Windows.Automation.AutomationProperties.SetName(size, "Μέγεθος κειμένου αναφοράς");
        var value = new TextBlock { Text = $"{size.Value:0}", MinWidth = 28, VerticalAlignment = VerticalAlignment.Center };
        size.ValueChanged += (_, e) => { report.FontSize = e.NewValue; value.Text = $"{e.NewValue:0}"; };
        var reset = new Button { Content = "Επαναφορά", Padding = new Thickness(8,4,8,4), MinHeight = 32 };
        reset.Click += (_, _) => size.Value = 14;
        var wrap = new CheckBox { Content = "Αναδίπλωση γραμμών", IsChecked = true, Margin = new Thickness(12,4,8,4), VerticalAlignment = VerticalAlignment.Center };
        wrap.Checked += (_, _) => { report.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled; report.TextWrapping = TextWrapping.Wrap; };
        wrap.Unchecked += (_, _) => { report.TextWrapping = TextWrapping.NoWrap; report.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto; };
        tools.Children.Add(new TextBlock { Text = "Μέγεθος κειμένου", VerticalAlignment = VerticalAlignment.Center });
        tools.Children.Add(size);
        tools.Children.Add(value);
        tools.Children.Add(reset);
        tools.Children.Add(wrap);
        var viewer = new DockPanel();
        viewer.Children.Add(Docked(tools, Dock.Top));
        viewer.Children.Add(report);
        return viewer;
    }

    private static void StyleComparison(TextBox report)
    {
        report.Padding = new Thickness(16, 12, 16, 12);
        report.UseLayoutRounding = true;
        System.Windows.Automation.AutomationProperties.SetName(report, "Αναφορά σύγκρισης Ε9");
        report.FontSize = 14;
        report.FontFamily = new System.Windows.Media.FontFamily("Consolas");
        report.IsInactiveSelectionHighlightEnabled = true;
        report.SetResourceReference(Control.BackgroundProperty, "CardBrush");
        report.SetResourceReference(Control.ForegroundProperty, "FgBrush");
        report.SetResourceReference(Control.BorderBrushProperty, "LineBrush");
    }

    E9Declaration? Sel => list.SelectedItem as E9Declaration;
    void Warn(string m) => Dlg.Show(m, "ΕΝΦΙΑ Pro", MessageBoxButton.OK, MessageBoxImage.Information);

    internal static string MaskAfm(string? value) => string.IsNullOrEmpty(value) ? "" :
        value.Length == 9 && value.All(char.IsAsciiDigit) ? "•••••••" + value[^2..] : "•••••••••";

    bool ConfirmClipboard() => Dlg.Show("Τα στοιχεία ακινήτων μπορεί να περιέχουν προσωπικά δεδομένα. Η αντιγραφή στο πρόχειρο μπορεί να τα καταστήσει διαθέσιμα σε άλλες εφαρμογές ή στο ιστορικό του προχείρου. Συνέχεια;",
        "ΕΝΦΙΑ Pro", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    void ShowSelected()
    {
        var d = Sel; grid.ItemsSource = d?.Properties;
        info.Text = d == null ? (years.Count == 0 ? "Δεν υπάρχουν δηλώσεις. Εισαγάγετε αρχείο Ε9 από Excel ή αποθηκεύστε τη λίστα εργασίας ως έτος." : "Επιλέξτε ένα έτος.")
            : $"Έτος {d.Year} · {d.Kind} · {d.Properties.Count} γραμμές · πηγή: {d.Source} · εισήχθη {d.ImportedAt:dd/MM/yyyy HH:mm}" + (d.Afm != "" ? $" · ΑΦΜ {MaskAfm(d.Afm)}" : "");
    }

    internal static bool TryDeclarationYear(string? value, out int year) =>
        int.TryParse(value, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out year) && year is > 1990 and < 2100;

    bool Add(E9Declaration d)
    {
        var existing = years.FirstOrDefault(x => x.Year == d.Year && x.Kind == d.Kind);
        if (existing != null)
        {
            if (Dlg.Show($"Υπάρχει ήδη δήλωση {d.Kind} για το {d.Year}. Αντικατάσταση;", "ΕΝΦΙΑ Pro", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return false;
            years.Remove(existing);
        }
        years.Add(d); var sorted = years.OrderByDescending(x => x.Year).ThenBy(x => x.Kind).ToList(); years.Clear(); foreach (var x in sorted) years.Add(x);
        list.SelectedItem = d; dirty(); return true;
    }

    void Import_Click(object s, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", Title = "Εισαγωγή Ε9 από Excel (ένα ή περισσότερα αρχεία)", Multiselect = true }; if (dlg.ShowDialog() != true) return;
        foreach (var file in dlg.FileNames)
        {
            var name = Path.GetFileName(file);
            try
            {
                var r = E9Import.FromExcel(file);
                var yr = PromptWindow.Ask(Window.GetWindow(this), "Έτος δήλωσης — " + name, $"Έτος μεταβολών της δήλωσης (βρέθηκε: {r.Declaration.Year}):", r.Declaration.Year.ToString());
                if (yr == null) return;
                if (!TryDeclarationYear(yr, out var y)) { Warn($"{name}: μη έγκυρο έτος δήλωσης (1991–2099). Δεν εισήχθησαν δεδομένα."); continue; }
                r.Declaration.Year = y;
                if (!ReviewImport(name, r)) continue;
                if (r.Declaration.Afm == "") r.Declaration.Afm = afm(); if (r.Declaration.Surname == "") r.Declaration.Surname = owner();
                if (!Add(r.Declaration)) continue;
                status($"Εισήχθησαν {r.Declaration.Properties.Count} γραμμές για το {r.Declaration.Year}." + (r.Warnings.Count > 0 ? " ⚠ " + string.Join(" ", r.Warnings) : ""));
            }
            catch (Exception ex) { Warn($"Αδυναμία εισαγωγής του {name}: {ex.Message}"); }
        }
    }
    /// Έλεγχος πριν από την εισαγωγή: διπλές εγγραφές και πεδία που λείπουν. Τίποτα δεν διορθώνεται αυτόματα.
    bool ReviewImport(string name, E9ImportResult r)
    {
        var findings = ImportFindings(r, exportRules);
        if (findings.Count == 0) return true;
        var text = string.Join(Environment.NewLine, findings.Take(12).Select(f => "• " + f)) + (findings.Count > 12 ? $"\n… και {findings.Count - 12} ακόμη." : "");
        return Dlg.Show($"{name}: {findings.Count} σημεία προς έλεγχο.\n\n{text}\n\nΝα εισαχθεί η δήλωση όπως είναι;", "Έλεγχος εισαγωγής Ε9", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
    }
    internal static List<string> ImportFindings(E9ImportResult r, Rules? rules)
    {
        var findings = new List<string>(r.Warnings);
        if (rules == null) return findings;
        var audit = new E9AuditService(rules);
        findings.AddRange(audit.FolderChecks(r.Declaration.Properties));
        // Το Ε9 δεν περιέχει τιμές ζώνης ή αντικειμενικές αξίες· η απουσία τους δεν είναι σφάλμα εισαγωγής.
        foreach (var p in r.Declaration.Properties)
            findings.AddRange(audit.Completeness(p, r.Declaration.Year).Where(w =>
                !w.Contains("τιμή ζώνης") && !w.Contains("αντικειμενική αξία") && !w.Contains("μοναδιαία αξία") && !w.Contains("ΔΕΝ υπολογίζεται")));
        return findings;
    }
    void Snapshot_Click(object s, RoutedEventArgs e)
    {
        var work = getWork(); if (work.Count == 0) { Warn("Η λίστα εργασίας είναι άδεια."); return; }
        var h = getHeader(); var yr = PromptWindow.Ask(Window.GetWindow(this), "Αποθήκευση ως έτος", "Έτος μεταβολών της δήλωσης:", string.IsNullOrWhiteSpace(h.Year) ? (DateTime.Now.Year - 1).ToString() : h.Year);
        if (yr == null) return;
        if (!TryDeclarationYear(yr, out var y)) { Warn("Μη έγκυρο έτος δήλωσης (1991–2099). Δεν αποθηκεύτηκαν δεδομένα."); return; }
        if (!Add(new E9Declaration { Year = y, Kind = h.Kind, Source = "Λίστα εργασίας", Surname = owner(), Afm = afm(), Name = h.Name, Patronymic = h.Patronymic, Notes = h.Notes, Properties = work.Select(ProjectFile.Clone).ToList() })) return;
        status($"Η λίστα εργασίας αποθηκεύτηκε ως δήλωση {y} ({work.Count} γραμμές).");
    }

    void Delete_Click(object s, RoutedEventArgs e)
    {
        var d = Sel; if (d == null) return;
        if (Dlg.Show($"Διαγραφή της τοπικής εικόνας {d.Year} – {d.Kind}; (Δεν επηρεάζει το myAADE.)", "ΕΝΦΙΑ Pro", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        years.Remove(d); dirty(); ShowSelected();
    }

    void ToWork_Click(object s, RoutedEventArgs e)
    {
        var d = Sel; if (d == null) { Warn("Επιλέξτε έτος."); return; }
        if (d.Properties.Any(p => p.HasMixedE9FieldAreas))
        {
            Warn("Η δήλωση περιέχει γήπεδα με πολλαπλές κατηγορίες έκτασης. Παραμένει διαθέσιμη για σύγκριση και εξαγωγή, αλλά δεν μεταφέρεται στη λίστα υπολογισμού.");
            return;
        }
        var r = Dlg.Show("Να αντικατασταθεί η λίστα εργασίας (Ναι) ή να προστεθούν οι γραμμές στο τέλος (Όχι);", "ΕΝΦΙΑ Pro", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
        if (r is not (MessageBoxResult.Yes or MessageBoxResult.No)) return;
        setWork(d.Properties.Select(ProjectFile.Clone).ToList(), r == MessageBoxResult.Yes); status($"Αντιγράφηκαν {d.Properties.Count} γραμμές του {d.Year} στη λίστα εργασίας.");
    }

    void CompareYears_Click(object s, RoutedEventArgs e)
    {
        var baseline = Sel;
        if (baseline == null) { Warn("Επιλέξτε το παλαιότερο έτος ως βάση."); return; }
        var options = years.Where(d => d.Year > baseline.Year).OrderBy(d => d.Year).ThenBy(d => d.Kind).ToList();
        if (options.Count == 0) { Warn("Δεν υπάρχει νεότερη τοπική δήλωση για σύγκριση."); return; }
        var target = new ComboBox { ItemsSource = options, SelectedIndex = 0, MinWidth = 250, Margin = new Thickness(8) };
        System.Windows.Automation.AutomationProperties.SetName(target, "Νεότερη δήλωση Ε9");
        var output = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(8) };
        System.Windows.Automation.AutomationProperties.SetName(output, "Αναφορά σύγκρισης δύο ετών Ε9");
        StyleComparison(output);
        var win = new Window { Title = $"Σύγκριση Ε9 — βάση {baseline.Year}", Width = 820, Height = 600, Owner = Window.GetWindow(this), WindowStartupLocation = WindowStartupLocation.CenterOwner };
        win.SetResourceReference(BackgroundProperty, "BgBrush"); win.SetResourceReference(ForegroundProperty, "FgBrush");
        var copy = new Button { Content = "Αντιγραφή αναφοράς", Margin = new Thickness(8) };
        var export = new Button { Content = "Αποθήκευση TXT…", Margin = new Thickness(8) };
        var chart = new StackPanel { Margin = new Thickness(8, 0, 8, 4) };
        void Refresh()
        {
            chart.Children.Clear();
            chart.Visibility = Visibility.Collapsed;
            try
            {
                if (target.SelectedItem is not E9Declaration selected) throw new InvalidOperationException("Επιλέξτε νεότερη δήλωση.");
                output.Text = E9Tools.AnnualComparison(baseline, selected, out var counts);
                var rows = new[] { ("Προσθήκες", counts.Added), ("Απουσίες", counts.Removed), ("Μεταβολές", counts.Changed), ("Ίδια", counts.Same) };
                AddComparisonBars(chart, "Σύγκριση μοναδικών ΑΤΑΚ — αριθμός εγγραφών", rows);
                chart.Children.Add(new TextBlock { Text = $"Γραμμές προς έλεγχο (χωριστά): {counts.ReviewRows}", TextWrapping = TextWrapping.Wrap });
                chart.Visibility = Visibility.Visible;
                copy.IsEnabled = export.IsEnabled = true;
            }
            catch (Exception ex) { chart.Children.Clear(); chart.Visibility = Visibility.Collapsed; output.Text = ex.Message; copy.IsEnabled = export.IsEnabled = false; }
        }
        target.SelectionChanged += (_, _) => Refresh();
        copy.Click += (_, _) => { if (!ConfirmClipboard()) return; try { Clipboard.SetText(output.Text); } catch (Exception ex) { Warn("Αδυναμία αντιγραφής: " + ex.Message); } };
        export.Click += (_, _) =>
        {
            var save = new SaveFileDialog { Filter = "Κείμενο (*.txt)|*.txt", FileName = $"E9_{baseline.Year}_{((E9Declaration)target.SelectedItem).Year}_comparison.txt" };
            if (save.ShowDialog(win) != true) return;
            try { File.WriteAllText(save.FileName, output.Text, new UTF8Encoding(true)); status("Αποθηκεύτηκε η τοπική αναφορά σύγκρισης Ε9."); }
            catch (Exception ex) { Warn("Αδυναμία αποθήκευσης: " + ex.Message); }
        };
        var bar = new WrapPanel(); bar.Children.Add(target); bar.Children.Add(copy); bar.Children.Add(export);
        var layout = new DockPanel(); DockPanel.SetDock(bar, Dock.Top); layout.Children.Add(bar);
        var summary = new Expander { Header = "Γράφημα σύγκρισης", IsExpanded = true, Content = new ScrollViewer { MaxHeight = 170, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = chart } };
        DockPanel.SetDock(summary, Dock.Top); layout.Children.Add(summary); layout.Children.Add(ReportViewer(output));
        win.Content = layout; Refresh(); win.ShowDialog();
    }

    private static void AddComparisonBars(StackPanel chart, string heading, (string Label, int Count)[] rows)
    {
        var maximum = Math.Max(1, rows.Max(r => r.Item2));
        chart.Children.Add(new TextBlock { Text = heading, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        foreach (var (label, count) in rows)
        {
            var row = new Grid { Margin = new Thickness(0, 2, 0, 2) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(125) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var caption = new TextBlock { Text = $"{label}: {count}", TextWrapping = TextWrapping.Wrap };
            var meter = new ProgressBar { Minimum = 0, Maximum = maximum, Value = count, Height = 10, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false, Focusable = false };
            System.Windows.Automation.AutomationProperties.SetName(meter, $"{label}: {count}");
            Grid.SetColumn(meter, 1); row.Children.Add(caption); row.Children.Add(meter); chart.Children.Add(row);
        }
    }

    void Compare_Click(object s, RoutedEventArgs e)
    {
        var d = Sel; if (d == null) { Warn("Επιλέξτε το έτος που θα χρησιμοποιηθεί ως βάση σύγκρισης."); return; }
        var work = getWork();
        if (!string.IsNullOrWhiteSpace(d.Afm) && !string.IsNullOrWhiteSpace(afm()) && d.Afm.Trim() != afm().Trim())
        { Warn("Η βάση σύγκρισης έχει διαφορετικό ΑΦΜ."); return; }
        List<E9Change> ch;
        try { ch = E9Tools.Compare(d.Properties, work); }
        catch (InvalidOperationException ex) { Warn(ex.Message); return; }
        var sb = new StringBuilder($"Σύγκριση: βάση = Ε9 {d.Year} ({d.Properties.Count} γραμμές) → λίστα εργασίας ({work.Count} γραμμές)\n\n");
        if (ch.Count == 0) sb.AppendLine("Δεν εντοπίστηκαν διαφορές στα διαθέσιμα πεδία των τοπικών δεδομένων.");
        foreach (var c in ch)
        {
            var p = c.Current ?? c.Previous!; var title = string.IsNullOrWhiteSpace(p.Atak) ? p.Street : "ΑΤΑΚ " + p.Atak;
            sb.AppendLine($"[{c.Code}] {c.Description}: {title}"); foreach (var f in c.Fields) sb.AppendLine("      • " + f);
        }
        sb.AppendLine().AppendLine("Κωδικός μεταβολής Ε9: 1 = νέο ακίνητο · 2 = μεταβολή στοιχείων · 3 = διαγραφή (στήλη 24 Πίνακα 1 / 22 Πίνακα 2).");
        var txt = new TextBox { Text = sb.ToString(), IsReadOnly = true, FontFamily = new System.Windows.Media.FontFamily("Consolas"), VerticalScrollBarVisibility = ScrollBarVisibility.Auto, TextWrapping = TextWrapping.Wrap };
        var apply = new Button { Content = "Ορισμός κωδικών μεταβολής στη λίστα εργασίας" }; var only = new Button { Content = "Λίστα εργασίας = μόνο οι μεταβολές" };
        StyleComparison(txt);
        System.Windows.Automation.AutomationProperties.SetName(txt, "Σύγκριση Ε9 με λίστα εργασίας");
        var win = new Window { Title = "Σύγκριση Ε9", Width = 760, Height = 560, Owner = Window.GetWindow(this), WindowStartupLocation = WindowStartupLocation.CenterOwner };
        win.SetResourceReference(BackgroundProperty, "BgBrush"); win.SetResourceReference(ForegroundProperty, "FgBrush");
        apply.Click += (_, _) =>
        { foreach (var c in ch.Where(x => x.Code != "3" && x.Current != null)) c.Current!.ChangeCode = c.Code; dirty(); status("Ορίστηκαν κωδικοί μεταβολής (1/2) στη λίστα εργασίας. Οι διαγραφές (3) δεν υπάρχουν στη λίστα – χρησιμοποιήστε «μόνο οι μεταβολές»."); win.Close(); };
        only.IsEnabled = ch.Count > 0;
        apply.IsEnabled = ch.Any(x => x.Code != "3");
        only.Click += (_, _) =>
        {
            if (MessageBox.Show(win, "Να αντικατασταθεί η λίστα εργασίας με τις προτεινόμενες μεταβολές; Ελέγξτε πρώτα τα στοιχεία.", "Επιβεβαίωση", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            var proposed = E9Tools.ChangeDeclaration(ch);
            if (proposed.Any(p => p.HasMixedE9FieldAreas))
            {
                Warn("Οι μεταβολές περιέχουν γήπεδα με πολλαπλές κατηγορίες έκτασης. Η λίστα υπολογισμού δεν τροποποιήθηκε.");
                return;
            }
            setWork(proposed, true);
            status($"Η λίστα εργασίας περιέχει {ch.Count} προτεινόμενες μεταβολές προς έλεγχο."); win.Close();
        };
        var bar = new WrapPanel { Margin = new Thickness(8) }; bar.Children.Add(apply); bar.Children.Add(only); DockPanel.SetDock(bar, Dock.Bottom);
        var dp = new DockPanel(); dp.Children.Add(bar);
        var chart = new StackPanel { Margin = new Thickness(8) };
        AddComparisonBars(chart, "Προτεινόμενες μεταβολές — αριθμός γραμμών", new[] { ("Νέες (1)", ch.Count(c => c.Code == "1")), ("Μεταβολές (2)", ch.Count(c => c.Code == "2")), ("Διαγραφές (3)", ch.Count(c => c.Code == "3")) });
        var summary = new Expander { Header = "Γράφημα προτεινόμενων μεταβολών", IsExpanded = true, Content = new ScrollViewer { MaxHeight = 150, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = chart } };
        DockPanel.SetDock(summary, Dock.Top); dp.Children.Add(summary); dp.Children.Add(ReportViewer(txt)); win.Content = dp; win.ShowDialog();
    }

    IEnumerable<PropertyItem> Chosen()
    {
        var d = Sel; if (d == null) return Array.Empty<PropertyItem>();
        var rows = grid.SelectedItems.OfType<PropertyItem>().ToList(); return rows.Count > 0 ? rows : d.Properties;
    }

    void Export_Click(object s, RoutedEventArgs e)
    {
        var d = Sel; if (d == null) { Warn("Επιλέξτε έτος."); return; }
        if (!TryDeclarationYear(d.Year.ToString(System.Globalization.CultureInfo.InvariantCulture), out _)) { Warn("Μη έγκυρο έτος δήλωσης."); return; }
        try
        {
            var notice = E9ExportPolicy.Warning(exportRules ?? RulesRepository.Load(), d.Properties, d.Year);
            if (notice is not null && Dlg.Show(notice, "ΕΝΦΙΑ Pro", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            var dlg = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = $"E9_{d.Year}.xlsx" };
            if (dlg.ShowDialog() != true) return;
            var h = E9ExportPolicy.SnapshotHeader(d);
            E9Excel.Export(dlg.FileName, d.Properties, d.Surname, d.Afm, h);
            status($"Εξήχθη το Ε9 {d.Year}: {dlg.FileName} (τοπικό υπόδειγμα, όχι αρχείο υποβολής).");
        }
        catch (Exception ex) { Warn("Αδυναμία εξαγωγής: " + ex.Message); }
    }

    void Guide_Click(object s, RoutedEventArgs e)
    {
        var rows = Chosen().ToList(); if (rows.Count == 0) { Warn("Δεν υπάρχουν γραμμές."); return; }
        if (!ConfirmClipboard()) return;
        try { Clipboard.SetText(E9Tools.FieldGuide(rows)); status($"Αντιγράφηκε ο οδηγός πεδίων για {rows.Count} ακίνητα. Επικολλήστε τον σε σημειωματάριο και συμπληρώστε τη φόρμα Ε9 στο myAADE πεδίο-πεδίο."); }
        catch (Exception ex) { Warn("Αδυναμία αντιγραφής: " + ex.Message); }
    }

    void Tsv_Click(object s, RoutedEventArgs e)
    {
        var rows = Chosen().ToList(); if (rows.Count == 0) { Warn("Δεν υπάρχουν γραμμές."); return; }
        var sb = new StringBuilder();
        if (rows.Any(r => r.Kind != PropKind.Field)) sb.AppendLine("ΠΙΝΑΚΑΣ 1").Append(E9Tools.Tsv(rows, false));
        if (rows.Any(r => r.Kind == PropKind.Field)) sb.AppendLine("ΠΙΝΑΚΑΣ 2").Append(E9Tools.Tsv(rows, true));
        if (!ConfirmClipboard()) return;
        try { Clipboard.SetText(sb.ToString()); status($"Αντιγράφηκαν {rows.Count} γραμμές (TSV) με τη σειρά στηλών του εντύπου."); } catch (Exception ex) { Warn("Αδυναμία αντιγραφής: " + ex.Message); }
    }
}
