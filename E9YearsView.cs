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
    readonly ComboBox list = new() { MinWidth = 260, Margin = new Thickness(0, 0, 10, 4) };
    readonly DataGrid grid = new() { AutoGenerateColumns = false, IsReadOnly = true, SelectionMode = DataGridSelectionMode.Extended, CanUserAddRows = false };
    readonly TextBlock info = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };

    public E9YearsView(ObservableCollection<E9Declaration> years, Func<IList<PropertyItem>> getWork, Action<IEnumerable<PropertyItem>, bool> setWork, Func<E9Header> getHeader,
                       Func<string> owner, Func<string> afm, Action dirty, Action<string> status)
    {
        this.years = years; this.getWork = getWork; this.setWork = setWork; this.getHeader = getHeader; this.owner = owner; this.afm = afm; this.dirty = dirty; this.status = status;
        var root = new Grid { Margin = new Thickness(0) }; root.ColumnDefinitions.Add(new ColumnDefinition());

        list.ItemsSource = years; list.SelectionChanged += (_, _) => ShowSelected();
        System.Windows.Automation.AutomationProperties.SetName(list,"Επιλογή έτους δήλωσης Ε9");
        System.Windows.Automation.AutomationProperties.SetName(grid,"Γραμμές ακινήτων επιλεγμένης δήλωσης Ε9");
        System.Windows.Automation.AutomationProperties.SetName(info,"Στοιχεία επιλεγμένης δήλωσης");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(info,System.Windows.Automation.AutomationLiveSetting.Polite);


        // δεξιά: πληροφορίες, ενέργειες, γραμμές
        var right = new DockPanel();
        var banner = new Border { Padding = new Thickness(10), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 0, 8), BorderThickness = new Thickness(1) };
        banner.SetResourceReference(Border.BackgroundProperty, "CardBrush"); banner.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
        banner.Child = new TextBlock { TextWrapping = TextWrapping.Wrap, Text = "ℹ Οι εγγραφές εδώ είναι ΤΟΠΙΚΕΣ εικόνες που αποθηκεύονται μέσα στο αρχείο .enfia του πελάτη. Δεν συνδέονται με το myAADE και δεν αλλάζουν καμία δήλωση. Η εφαρμογή δεν ζητά ούτε αποθηκεύει κωδικούς myAADE." };
        DockPanel.SetDock(banner, Dock.Top); right.Children.Add(banner);
        DockPanel.SetDock(info, Dock.Top); right.Children.Add(info);
        var acts = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) }; DockPanel.SetDock(acts, Dock.Top);
        acts.Children.Add(new TextBlock { Text = "Δήλωση:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 4) }); acts.Children.Add(list);
        acts.Children.Add(Btn("📥 Εισαγωγή από Excel…", Import_Click, "Εισαγωγή αρχείου Ε9 (Excel με τη διάταξη του εντύπου)"));
        acts.Children.Add(Btn("💾 Λίστα εργασίας → έτος…", Snapshot_Click, "Αποθήκευση της τρέχουσας λίστας ακινήτων ως δήλωση ενός έτους"));
        acts.Children.Add(Btn("🗑 Διαγραφή", Delete_Click, "Διαγραφή της τοπικής εικόνας (δεν επηρεάζει το myAADE)"));
        acts.Children.Add(Btn("➡ Αντιγραφή στη λίστα εργασίας", ToWork_Click, "Αντιγράφει τις γραμμές του επιλεγμένου έτους στη λίστα εργασίας"));
        acts.Children.Add(Btn("⇄ Σύγκριση με τη λίστα εργασίας", Compare_Click, "Βρίσκει νέα, αλλαγμένα και διαγραμμένα ακίνητα και προτείνει κωδικούς μεταβολής"));
        acts.Children.Add(Btn("📊 Εξαγωγή Ε9 Excel", Export_Click, "Εξαγωγή του επιλεγμένου έτους στη μορφή του εντύπου"));
        acts.Children.Add(Btn("📋 Οδηγός πεδίων για myAADE", Guide_Click, "Αντιγράφει, γραμμή-γραμμή, τον αριθμό στήλης και την τιμή κάθε πεδίου για συμπλήρωση στη φόρμα του myAADE"));
        acts.Children.Add(Btn("📋 Γραμμές TSV", Tsv_Click, "Αντιγράφει τις γραμμές με τη σειρά στηλών του εντύπου"));
        right.Children.Add(acts);
        foreach (var (h, path) in new[] { ("ΑΤΑΚ", "Atak"), ("Είδος", "Kind"), ("Κατηγορία", "CategoryCode"), ("Νομός", "Unit"), ("Δήμος", "Municipality"), ("Οδός", "Street"), ("Εμβαδόν", "Area"), ("Βοηθ.", "AuxArea"),
                  ("Ποσοστό %", "OwnershipPct"), ("Δικαίωμα", "RightCode"), ("Έτος κατ.", "BuildYear"), ("Κωδ. μεταβολής", "ChangeCode") })
            grid.Columns.Add(new DataGridTextColumn { Header = h, Binding = new System.Windows.Data.Binding(path), MinWidth = 70 });
        right.Children.Add(grid); root.Children.Add(right); Content = root;
        ShowSelected();
    }

    static UIElement Docked(UIElement e, System.Windows.Controls.Dock d) { DockPanel.SetDock(e, d); return e; }
    Button Btn(string text, RoutedEventHandler h, string tip) { var b = new Button { Content = text, ToolTip = tip }; b.Click += h; return b; }
    E9Declaration? Sel => list.SelectedItem as E9Declaration;
    void Warn(string m) => Dlg.Show(m, "ΕΝΦΙΑ Pro", MessageBoxButton.OK, MessageBoxImage.Information);

    internal static string MaskAfm(string? value) => string.IsNullOrEmpty(value) ? "" :
        value.Length == 9 && value.All(char.IsAsciiDigit) ? "•••••••" + value[^2..] : "•••••••••";

    bool ConfirmClipboard() => Dlg.Show("Τα στοιχεία ακινήτων μπορεί να περιέχουν προσωπικά δεδομένα. Η αντιγραφή στο πρόχειρο μπορεί να τα καταστήσει διαθέσιμα σε άλλες εφαρμογές ή στο ιστορικό του προχείρου. Συνέχεια;",
        "ΕΝΦΙΑ Pro",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes;

    void ShowSelected()
    {
        var d = Sel; grid.ItemsSource = d?.Properties;
        info.Text = d == null ? (years.Count == 0 ? "Δεν υπάρχουν δηλώσεις. Εισαγάγετε αρχείο Ε9 από Excel ή αποθηκεύστε τη λίστα εργασίας ως έτος." : "Επιλέξτε ένα έτος.")
            : $"Έτος {d.Year} · {d.Kind} · {d.Properties.Count} γραμμές · πηγή: {d.Source} · εισήχθη {d.ImportedAt:dd/MM/yyyy HH:mm}" + (d.Afm != "" ? $" · ΑΦΜ {MaskAfm(d.Afm)}" : "");
    }

    void Add(E9Declaration d)
    {
        var existing = years.FirstOrDefault(x => x.Year == d.Year && x.Kind == d.Kind);
        if (existing != null)
        {
            if (Dlg.Show($"Υπάρχει ήδη δήλωση {d.Kind} για το {d.Year}. Αντικατάσταση;", "ΕΝΦΙΑ Pro", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            years.Remove(existing);
        }
        years.Add(d); var sorted = years.OrderByDescending(x => x.Year).ThenBy(x => x.Kind).ToList(); years.Clear(); foreach (var x in sorted) years.Add(x);
        list.SelectedItem = d; dirty();
    }

    void Import_Click(object s, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", Title = "Εισαγωγή Ε9 από Excel" }; if (dlg.ShowDialog() != true) return;
        try
        {
            var r = E9Import.FromExcel(dlg.FileName);
            var yr = PromptWindow.Ask(Window.GetWindow(this), "Έτος δήλωσης", $"Έτος μεταβολών της δήλωσης (βρέθηκε: {r.Declaration.Year}):", r.Declaration.Year.ToString());
            if (yr == null) return; if (int.TryParse(yr, out var y) && y is > 1990 and < 2100) r.Declaration.Year = y;
            if (r.Declaration.Afm == "") r.Declaration.Afm = afm(); if (r.Declaration.Surname == "") r.Declaration.Surname = owner();
            Add(r.Declaration);
            status($"Εισήχθησαν {r.Declaration.Properties.Count} γραμμές για το {r.Declaration.Year}." + (r.Warnings.Count > 0 ? " ⚠ " + string.Join(" ", r.Warnings) : ""));
        }
        catch (Exception ex) { Warn("Αδυναμία εισαγωγής: " + ex.Message); }
    }

    void Snapshot_Click(object s, RoutedEventArgs e)
    {
        var work = getWork(); if (work.Count == 0) { Warn("Η λίστα εργασίας είναι άδεια."); return; }
        var h = getHeader(); var yr = PromptWindow.Ask(Window.GetWindow(this), "Αποθήκευση ως έτος", "Έτος μεταβολών της δήλωσης:", string.IsNullOrWhiteSpace(h.Year) ? (DateTime.Now.Year - 1).ToString() : h.Year);
        if (yr == null || !int.TryParse(yr, out var y)) return;
        Add(new E9Declaration { Year = y, Kind = h.Kind, Source = "Λίστα εργασίας", Surname = owner(), Afm = afm(), Name = h.Name, Patronymic = h.Patronymic, Notes = h.Notes, Properties = work.Select(ProjectFile.Clone).ToList() });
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
        var r = Dlg.Show("Να αντικατασταθεί η λίστα εργασίας (Ναι) ή να προστεθούν οι γραμμές στο τέλος (Όχι);", "ΕΝΦΙΑ Pro", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
        if (r == MessageBoxResult.Cancel) return;
        setWork(d.Properties.Select(ProjectFile.Clone).ToList(), r == MessageBoxResult.Yes); status($"Αντιγράφηκαν {d.Properties.Count} γραμμές του {d.Year} στη λίστα εργασίας.");
    }

    void Compare_Click(object s, RoutedEventArgs e)
    {
        var d = Sel; if (d == null) { Warn("Επιλέξτε το έτος που θα χρησιμοποιηθεί ως βάση σύγκρισης."); return; }
        var work = getWork(); List<E9Change> ch;
        try { ch = E9Tools.Compare(d.Properties, work); }
        catch (InvalidOperationException ex) { Warn(ex.Message); return; }
        var sb = new StringBuilder($"Σύγκριση: βάση = Ε9 {d.Year} ({d.Properties.Count} γραμμές) → λίστα εργασίας ({work.Count} γραμμές)\n\n");
        if (ch.Count == 0) sb.AppendLine("✔ Δεν υπάρχουν διαφορές – δεν απαιτείται δήλωση μεταβολής.");
        foreach (var c in ch)
        {
            var p = c.Current ?? c.Previous!; var title = string.IsNullOrWhiteSpace(p.Atak) ? p.Street : "ΑΤΑΚ " + p.Atak;
            sb.AppendLine($"[{c.Code}] {c.Description}: {title}"); foreach (var f in c.Fields) sb.AppendLine("      • " + f);
        }
        sb.AppendLine().AppendLine("Κωδικός μεταβολής Ε9: 1 = νέο ακίνητο · 2 = μεταβολή στοιχείων · 3 = διαγραφή (στήλη 24 Πίνακα 1 / 22 Πίνακα 2).");
        var txt = new TextBox { Text = sb.ToString(), IsReadOnly = true, FontFamily = new System.Windows.Media.FontFamily("Consolas"), VerticalScrollBarVisibility = ScrollBarVisibility.Auto, TextWrapping = TextWrapping.Wrap };
        var apply = new Button { Content = "Ορισμός κωδικών μεταβολής στη λίστα εργασίας" }; var only = new Button { Content = "Λίστα εργασίας = μόνο οι μεταβολές" };
        var win = new Window { Title = "Σύγκριση Ε9", Width = 760, Height = 560, Owner = Window.GetWindow(this), WindowStartupLocation = WindowStartupLocation.CenterOwner };
        win.SetResourceReference(BackgroundProperty, "BgBrush"); win.SetResourceReference(ForegroundProperty, "FgBrush");
        apply.Click += (_, _) =>
        { foreach (var c in ch.Where(x => x.Code != "3" && x.Current != null)) c.Current!.ChangeCode = c.Code; dirty(); status("Ορίστηκαν κωδικοί μεταβολής (1/2) στη λίστα εργασίας. Οι διαγραφές (3) δεν υπάρχουν στη λίστα – χρησιμοποιήστε «μόνο οι μεταβολές»."); win.Close(); };
        only.Click += (_, _) => { setWork(E9Tools.ChangeDeclaration(ch), true); status($"Η λίστα εργασίας περιέχει πλέον μόνο τις {ch.Count} μεταβολές (με κωδικούς 1/2/3) – έτοιμη για Ε9 μεταβολών."); win.Close(); };
        var bar = new WrapPanel { Margin = new Thickness(8) }; bar.Children.Add(apply); bar.Children.Add(only); DockPanel.SetDock(bar, Dock.Bottom);
        var dp = new DockPanel(); dp.Children.Add(bar); dp.Children.Add(txt); win.Content = dp; win.ShowDialog();
    }

    IEnumerable<PropertyItem> Chosen()
    {
        var d = Sel; if (d == null) return Array.Empty<PropertyItem>();
        var rows = grid.SelectedItems.OfType<PropertyItem>().ToList(); return rows.Count > 0 ? rows : d.Properties;
    }

    void Export_Click(object s, RoutedEventArgs e)
    {
        var d = Sel; if (d == null) { Warn("Επιλέξτε έτος."); return; }
        var dlg = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = $"E9_{d.Year}_{(d.Afm == "" ? "draft" : d.Afm)}.xlsx" }; if (dlg.ShowDialog() != true) return;
        var h = getHeader(); h.Year = d.Year.ToString(); h.Kind = d.Kind; if (d.Name != "") h.Name = d.Name; if (d.Patronymic != "") h.Patronymic = d.Patronymic;
        try { E9Excel.Export(dlg.FileName, d.Properties, d.Surname, d.Afm, h); status($"Εξήχθη το Ε9 {d.Year}: {dlg.FileName}"); }
        catch (Exception ex) { Warn("Αδυναμία εξαγωγής: " + ex.Message); }
    }

    void Guide_Click(object s, RoutedEventArgs e)
    {
        var rows = Chosen().ToList(); if (rows.Count == 0) { Warn("Δεν υπάρχουν γραμμές."); return; }
        if(!ConfirmClipboard()) return;
        try { Clipboard.SetText(E9Tools.FieldGuide(rows)); status($"Αντιγράφηκε ο οδηγός πεδίων για {rows.Count} ακίνητα. Επικολλήστε τον σε σημειωματάριο και συμπληρώστε τη φόρμα Ε9 στο myAADE πεδίο-πεδίο."); }
        catch (Exception ex) { Warn("Αδυναμία αντιγραφής: " + ex.Message); }
    }

    void Tsv_Click(object s, RoutedEventArgs e)
    {
        var rows = Chosen().ToList(); if (rows.Count == 0) { Warn("Δεν υπάρχουν γραμμές."); return; }
        if(!ConfirmClipboard()) return;
        var sb = new StringBuilder();
        if (rows.Any(r => r.Kind != PropKind.Field)) sb.AppendLine("ΠΙΝΑΚΑΣ 1").Append(E9Tools.Tsv(rows, false));
        if (rows.Any(r => r.Kind == PropKind.Field)) sb.AppendLine("ΠΙΝΑΚΑΣ 2").Append(E9Tools.Tsv(rows, true));
        try { Clipboard.SetText(sb.ToString()); status($"Αντιγράφηκαν {rows.Count} γραμμές (TSV) με τη σειρά στηλών του εντύπου."); } catch (Exception ex) { Warn("Αδυναμία αντιγραφής: " + ex.Message); }
    }
}
