using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using EnfiaPro.Models;
using EnfiaPro.Services;
using Microsoft.Win32;
namespace EnfiaPro;

/// Κωδικός φακέλου. Με επιβεβαίωση όταν ορίζεται νέος.
public class PasswordWindow : Window
{
    readonly PasswordBox first = new() { Margin = new Thickness(0, 6, 0, 8), MinHeight = 30 }, second = new() { Margin = new Thickness(0, 6, 0, 8), MinHeight = 30 };

    PasswordWindow(string title, string message, bool confirm)
    {
        if (Application.Current != null) ThemeMode = Application.Current.ThemeMode;
        Title = title; Width = 420; SizeToContent = SizeToContent.Height; ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SetResourceReference(BackgroundProperty, "BgBrush"); SetResourceReference(ForegroundProperty, "FgBrush");
        AutomationProperties.SetName(first, "Κωδικός"); AutomationProperties.SetName(second, "Επανάληψη κωδικού");
        var sp = new StackPanel { Margin = new Thickness(16) };
        sp.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap });
        sp.Children.Add(first);
        if (confirm) { sp.Children.Add(new TextBlock { Text = "Επανάληψη κωδικού:" }); sp.Children.Add(second); }
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        AutomationProperties.SetLiveSetting(error, AutomationLiveSetting.Assertive);
        sp.Children.Add(error);
        var ok = new Button { Content = "ΟΚ", IsDefault = true, MinWidth = 90, Margin = new Thickness(0, 0, 8, 0) };
        var cancel = new Button { Content = "Ακύρωση", IsCancel = true, MinWidth = 90 };
        ok.Click += (_, _) =>
        {
            if (confirm && first.Password.Length < ProjectCrypto.MinimumPasswordLength) error.Text = $"Τουλάχιστον {ProjectCrypto.MinimumPasswordLength} χαρακτήρες.";
            else if (confirm && first.Password != second.Password) error.Text = "Οι δύο κωδικοί διαφέρουν.";
            else if (first.Password.Length > 0) DialogResult = true;
        };
        var bar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        bar.Children.Add(ok); bar.Children.Add(cancel); sp.Children.Add(bar);
        Content = sp; Loaded += (_, _) => first.Focus();
    }

    public static string? Ask(Window? owner, string title, string message, bool confirm)
    { var w = new PasswordWindow(title, message, confirm) { Owner = owner }; return w.ShowDialog() == true ? w.first.Password : null; }
}

/// «Ανάλυση φακέλου»: συμφωνία φόρου, σενάρια, συνέπεια ετών, έγγραφα ακινήτων, ιστορικό (R5 ENF-01/02/03).
public class AnalysisWindow : Window
{
    readonly Rules rules; readonly Func<ProjectData> capture; readonly PropertyItem? selected; readonly int year;
    readonly List<Scenario> scenarios; readonly List<AuditEntry> audit; readonly Action changed;

    public AnalysisWindow(Rules rules, Func<ProjectData> capture, PropertyItem? selected, int year, List<Scenario> scenarios, List<AuditEntry> audit, Action changed)
    {
        this.rules = rules; this.capture = capture; this.selected = selected; this.year = year; this.scenarios = scenarios; this.audit = audit; this.changed = changed;
        if (Application.Current != null) ThemeMode = Application.Current.ThemeMode;
        Title = "Ανάλυση φακέλου"; Width = 900; Height = 640; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SetResourceReference(BackgroundProperty, "BgBrush"); SetResourceReference(ForegroundProperty, "FgBrush");
        var tabs = new TabControl { Margin = new Thickness(8) };
        tabs.Items.Add(Tab("Συμφωνία ετών", YearsTab()));
        tabs.Items.Add(Tab("Σενάρια", ScenarioTab()));
        tabs.Items.Add(Tab("Συνέπεια Ε9", ConsistencyTab()));
        tabs.Items.Add(Tab("Έγγραφα ακινήτου", EvidenceTab()));
        tabs.Items.Add(Tab("Πακέτο τεκμηρίωσης", PackTab()));
        Content = tabs;
    }

    static TabItem Tab(string header, UIElement content) => new() { Header = header, Content = content };

    static TextBox Report(string name)
    {
        var t = new TextBox
        {
            IsReadOnly = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            FontFamily = new System.Windows.Media.FontFamily("Consolas"), Padding = new Thickness(12), VerticalContentAlignment = VerticalAlignment.Top
        };
        AutomationProperties.SetName(t, name);
        t.SetResourceReference(BackgroundProperty, "CardBrush"); t.SetResourceReference(ForegroundProperty, "FgBrush");
        return t;
    }

    static Button Action(string text, Action run)
    {
        var b = new Button { Content = text, Margin = new Thickness(0, 0, 8, 6), MinHeight = 32, Padding = new Thickness(10, 4, 10, 4) };
        b.Click += (_, _) => run();
        return b;
    }

    static DockPanel Page(UIElement top, UIElement body)
    {
        var d = new DockPanel { Margin = new Thickness(8) };
        DockPanel.SetDock(top, Dock.Top); d.Children.Add(top); d.Children.Add(body);
        return d;
    }

    static ComboBox Choice(string name, double width = 260)
    {
        var c = new ComboBox { MinWidth = width, Margin = new Thickness(0, 0, 8, 6) };
        AutomationProperties.SetName(c, name);
        return c;
    }

    void Log(string action) { audit.Add(new AuditEntry { Action = action }); changed(); }
    void Info(string m) => Dlg.Show(m, "ΕΝΦΙΑ Pro", MessageBoxButton.OK, MessageBoxImage.Information);

    void SaveText(string text, string fileName)
    {
        if (string.IsNullOrEmpty(text)) return;
        var d = new SaveFileDialog { Filter = "Κείμενο (*.txt)|*.txt", FileName = fileName };
        if (d.ShowDialog(this) != true) return;
        try { File.WriteAllText(d.FileName, text, new System.Text.UTF8Encoding(true)); Log("Αποθήκευση αναφοράς: " + Path.GetFileName(d.FileName)); }
        catch (Exception ex) { Info("Αδυναμία αποθήκευσης: " + ex.Message); }
    }

    /// Μία πηγή ακινήτων προς σύγκριση: η λίστα εργασίας, μια τοπική δήλωση Ε9 ή ένα σενάριο.
    sealed record Source(string Label, List<PropertyItem> Rows, int Year)
    { public override string ToString() => Label; }

    List<Source> Sources()
    {
        var data = capture();
        var list = new List<Source> { new("Λίστα εργασίας", data.Properties, year) };
        list.AddRange(data.E9Declarations.Select(d => new Source($"Ε9 {d.Year} – {d.Kind}", d.Properties, d.Year)));
        list.AddRange(scenarios.Select(s => new Source("Σενάριο: " + s.Name, s.Properties, year)));
        return list;
    }

    string Run(Source a, int yearA, Source b, int yearB)
    {
        try
        {
            if (a.Rows.Any(p => p.HasMixedE9FieldAreas) || b.Rows.Any(p => p.HasMixedE9FieldAreas))
                return "Η δήλωση περιέχει γήπεδα με πολλαπλές κατηγορίες έκτασης, που δεν υποστηρίζονται στον υπολογισμό φόρου.";
            var r = TaxReconciliation.Compare(rules, a.Rows, yearA, b.Rows, yearB, capture().Household);
            return TaxReconciliation.Report(r, a.Label, b.Label);
        }
        catch (InvalidOperationException ex) { return ex.Message; }
    }

    UIElement YearsTab()
    {
        var from = Choice("Βάση σύγκρισης"); var to = Choice("Σύγκριση με");
        var yearA = new TextBox { Width = 70, Margin = new Thickness(0, 0, 8, 6), Text = (year - 1).ToString() };
        var yearB = new TextBox { Width = 70, Margin = new Thickness(0, 0, 8, 6), Text = year.ToString() };
        AutomationProperties.SetName(yearA, "Έτος υπολογισμού βάσης"); AutomationProperties.SetName(yearB, "Έτος υπολογισμού σύγκρισης");
        var output = Report("Αναφορά συμφωνίας φόρου");
        var sources = Sources(); from.ItemsSource = sources; to.ItemsSource = sources;
        from.SelectedIndex = sources.Count > 1 ? 1 : 0; to.SelectedIndex = 0;
        from.SelectionChanged += (_, _) => { if (from.SelectedItem is Source s) yearA.Text = s.Year.ToString(); };
        to.SelectionChanged += (_, _) => { if (to.SelectedItem is Source s) yearB.Text = s.Year.ToString(); };
        if (from.SelectedItem is Source first && sources.Count > 1) yearA.Text = first.Year.ToString();
        var bar = new WrapPanel();
        bar.Children.Add(from); bar.Children.Add(yearA); bar.Children.Add(new TextBlock { Text = "→", Margin = new Thickness(0, 6, 8, 0) }); bar.Children.Add(to); bar.Children.Add(yearB);
        bar.Children.Add(Action("Υπολογισμός", () =>
        {
            if (from.SelectedItem is not Source a || to.SelectedItem is not Source b || !int.TryParse(yearA.Text, out var y0) || !int.TryParse(yearB.Text, out var y1))
            { Info("Επιλέξτε δύο πηγές και έγκυρα έτη."); return; }
            output.Text = Run(a, y0, b, y1);
        }));
        bar.Children.Add(Action("Αποθήκευση TXT…", () => SaveText(output.Text, "Συμφωνία_ΕΝΦΙΑ.txt")));
        return Page(bar, output);
    }

    UIElement ScenarioTab()
    {
        var list = Choice("Αποθηκευμένα σενάρια", 340);
        var output = Report("Σύγκριση σεναρίου με τη λίστα εργασίας");
        void Refresh() { list.ItemsSource = null; list.ItemsSource = scenarios; list.SelectedIndex = scenarios.Count - 1; }
        Refresh();
        var bar = new WrapPanel();
        bar.Children.Add(list);
        bar.Children.Add(Action("Νέο από τη λίστα εργασίας…", () =>
        {
            var work = capture().Properties;
            if (work.Count == 0) { Info("Η λίστα εργασίας είναι άδεια."); return; }
            var name = PromptWindow.Ask(this, "Νέο σενάριο", "Όνομα σεναρίου:", $"Σενάριο {scenarios.Count + 1}");
            if (string.IsNullOrWhiteSpace(name)) return;
            scenarios.Add(new Scenario { Name = name, Properties = work.Select(ProjectFile.Clone).ToList() });
            Log($"Νέο σενάριο «{name}» ({work.Count} ακίνητα)"); Refresh();
        }));
        bar.Children.Add(Action("Σύγκριση με τη λίστα εργασίας", () =>
        {
            if (list.SelectedItem is not Scenario s) { Info("Δεν υπάρχει σενάριο."); return; }
            output.Text = Run(new Source("Σενάριο: " + s.Name, s.Properties, year), year, new Source("Λίστα εργασίας", capture().Properties, year), year);
            Log($"Σύγκριση σεναρίου «{s.Name}» για το {year}");
        }));
        bar.Children.Add(Action("Διαγραφή σεναρίου", () =>
        {
            if (list.SelectedItem is not Scenario s) return;
            if (Dlg.Show($"Διαγραφή του σεναρίου «{s.Name}»;", "ΕΝΦΙΑ Pro", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            scenarios.Remove(s); Log($"Διαγραφή σεναρίου «{s.Name}»"); output.Clear(); Refresh();
        }));
        var note = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6),
            Text = "Το σενάριο είναι σταθερό αντίγραφο της λίστας εργασίας τη στιγμή που το δημιουργείτε. Αλλάξτε μετά τη λίστα και συγκρίνετε. Τίποτα δεν υποβάλλεται."
        };
        var top = new StackPanel(); top.Children.Add(note); top.Children.Add(bar);
        return Page(top, output);
    }

    UIElement ConsistencyTab()
    {
        var output = Report("Ασυνέπειες μεταξύ ετών Ε9");
        var bar = new WrapPanel();
        void Refresh()
        {
            var data = capture();
            var findings = E9Consistency.Check(data.E9Declarations);
            output.Text = data.E9Declarations.Select(d => d.Year).Distinct().Count() < 2
                ? "Χρειάζονται τοπικές δηλώσεις Ε9 για τουλάχιστον δύο έτη («Ε9 ανά έτος»)."
                : findings.Count == 0 ? "Δεν εντοπίστηκαν ασυνέπειες στα πεδία που ελέγχονται (ΑΤΑΚ, είδος, επιφάνεια, έτος κατασκευής, ποσοστό, δικαίωμα)."
                : string.Join(Environment.NewLine + Environment.NewLine, findings);
        }
        bar.Children.Add(Action("Έλεγχος ξανά", Refresh));
        bar.Children.Add(Action("Αποθήκευση TXT…", () => SaveText(output.Text, "Συνέπεια_Ε9.txt")));
        Refresh();
        return Page(bar, output);
    }

    UIElement EvidenceTab()
    {
        var properties = Choice("Ακίνητο", 340);
        var links = new ListBox { Margin = new Thickness(0, 4, 0, 0) };
        AutomationProperties.SetName(links, "Συνδεδεμένα έγγραφα του ακινήτου");
        var rows = capture().Properties;
        properties.ItemsSource = rows.Select(TaxReconciliation.Title).ToList();
        PropertyItem? Current() => properties.SelectedIndex >= 0 && properties.SelectedIndex < rows.Count ? rows[properties.SelectedIndex] : null;
        void Refresh()
        {
            links.Items.Clear();
            foreach (var l in Current()?.Evidence ?? new())
            {
                var state = Evidence.Check(l) switch { EvidenceState.Unchanged => "αμετάβλητο", EvidenceState.Changed => "⚠ άλλαξε", _ => "⚠ δεν βρέθηκε" };
                links.Items.Add(new ListBoxItem { Tag = l, Content = $"{Path.GetFileName(l.Path)}{(l.Page > 0 ? $", σελ. {l.Page}" : "")} — {state}{(l.Note == "" ? "" : " — " + l.Note)}", ToolTip = l.Path });
            }
        }
        properties.SelectionChanged += (_, _) => Refresh();
        var bar = new WrapPanel();
        bar.Children.Add(properties);
        bar.Children.Add(Action("Σύνδεση εγγράφου…", () =>
        {
            if (Current() is not { } p) { Info("Επιλέξτε ακίνητο."); return; }
            var d = new OpenFileDialog { Filter = "Έγγραφα και εικόνες|*.pdf;*.jpg;*.jpeg;*.png;*.tif;*.tiff;*.docx;*.xlsx;*.txt|Όλα τα αρχεία|*.*" };
            if (d.ShowDialog(this) != true) return;
            var pageText = PromptWindow.Ask(this, "Σελίδα", "Σελίδα του εγγράφου (0 = όλο το έγγραφο):", "0");
            if (pageText == null) return;
            if (!int.TryParse(pageText, out var page) || page < 0) { Info("Μη έγκυρος αριθμός σελίδας."); return; }
            var note = PromptWindow.Ask(this, "Σημείωση", "Σύντομη σημείωση (προαιρετική):", "");
            if (note == null) return;
            try { (p.Evidence ??= new()).Add(Evidence.Link(d.FileName, page, note)); Log($"Σύνδεση εγγράφου «{Path.GetFileName(d.FileName)}» με {TaxReconciliation.Title(p)}"); Refresh(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Info("Αδυναμία ανάγνωσης: " + ex.Message); }
        }));
        bar.Children.Add(Action("Αποσύνδεση", () =>
        {
            if (Current() is not { } p || (links.SelectedItem as ListBoxItem)?.Tag is not EvidenceLink l) return;
            p.Evidence!.Remove(l); if (p.Evidence.Count == 0) p.Evidence = null;
            Log($"Αποσύνδεση εγγράφου «{Path.GetFileName(l.Path)}» (το αρχείο δεν διαγράφεται)"); Refresh();
        }));
        properties.SelectedIndex = selected == null ? (rows.Count > 0 ? 0 : -1) : Math.Max(0, rows.IndexOf(selected));
        return Page(bar, links);
    }

    UIElement PackTab()
    {
        var documents = new CheckBox { Content = "Συμπερίληψη των συνδεδεμένων εγγράφων", Margin = new Thickness(0, 0, 0, 6) };
        var hide = new CheckBox { Content = "Απόκρυψη ΑΦΜ (μόνο χωρίς συνημμένα έγγραφα)", Margin = new Thickness(0, 0, 0, 10) };
        documents.Checked += (_, _) => hide.IsChecked = false;
        hide.Checked += (_, _) => documents.IsChecked = false;
        var history = new ListBox(); AutomationProperties.SetName(history, "Ιστορικό ενεργειών φακέλου");
        void Refresh() { history.ItemsSource = audit.AsEnumerable().Reverse().ToList(); }
        var top = new StackPanel();
        top.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8), Text = "Δημιουργεί ένα τοπικό ZIP με την αναφορά, τον έλεγχο συνέπειας Ε9 και τον κατάλογο εγγράφων με τα αποτυπώματά τους. Το ZIP δεν είναι κρυπτογραφημένο." });
        top.Children.Add(documents); top.Children.Add(hide);
        var bar = new WrapPanel();
        bar.Children.Add(Action("Εξαγωγή πακέτου…", () =>
        {
            var d = new SaveFileDialog { Filter = "ZIP (*.zip)|*.zip", FileName = $"Τεκμηρίωση_ΕΝΦΙΑ_{year}.zip" };
            if (d.ShowDialog(this) != true) return;
            try
            {
                var entries = EvidencePack.Export(d.FileName, rules, capture(), year, documents.IsChecked == true, hide.IsChecked == true);
                var bad = entries.Count(e => e.State != "αμετάβλητο");
                Log($"Εξαγωγή πακέτου τεκμηρίωσης «{Path.GetFileName(d.FileName)}»"); Refresh();
                Info("Το πακέτο δημιουργήθηκε." + (bad > 0 ? $" {bad} έγγραφα άλλαξαν ή δεν βρέθηκαν και σημειώνονται στον κατάλογο." : ""));
            }
            catch (Exception ex) { Info("Αδυναμία εξαγωγής: " + ex.Message); }
        }));
        top.Children.Add(bar);
        top.Children.Add(new TextBlock { Text = "Ιστορικό ενεργειών του φακέλου", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 4) });
        Refresh();
        return Page(top, history);
    }
}
