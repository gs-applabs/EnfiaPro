using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using EnfiaPro.Services;
namespace EnfiaPro;

/// Προθεσμίες και υπενθυμίσεις: τοπικά, χωρίς δίκτυο. Μόνο theme brushes (φωτεινό/σκούρο).
public class DeadlinesWindow : Window
{
    readonly Rules rules; readonly ListBox list = new(); readonly TextBox title = new(); readonly DatePicker date = new(); readonly TextBlock info = new();
    List<Reminder> items = new();

    public DeadlinesWindow(Rules r)
    {
        rules = r; Title = "Προθεσμίες και υπενθυμίσεις"; Width = 760; Height = 560; MinWidth = 600; MinHeight = 420; FontSize = 13; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SetResourceReference(BackgroundProperty, "BgBrush"); SetResourceReference(ForegroundProperty, "FgBrush");
        if (Application.Current != null) ThemeMode = Application.Current.ThemeMode;
        var dock = new DockPanel { Margin = new Thickness(14) };

        var note = new TextBlock { Text = "Η προθεσμία Ε9 προκύπτει από τους κανόνες. Κάθε άλλη προθεσμία (ΦΜΑ, κληρονομιά, δόσεις ΕΝΦΙΑ) την καταχωρίζετε εσείς από το έγγραφο ή την πράξη — η εφαρμογή δεν μαντεύει ημερομηνίες. Όλα μένουν στον υπολογιστή σας.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        note.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush"); DockPanel.SetDock(note, Dock.Top); dock.Children.Add(note);

        var add = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        title.Width = 300; title.Margin = new Thickness(0, 0, 8, 0); title.ToolTip = "Τίτλος υπενθύμισης"; date.SelectedDate = DateTime.Today.AddDays(30); date.Margin = new Thickness(0, 0, 8, 0);
        add.Children.Add(new TextBlock { Text = "Νέα:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) }); add.Children.Add(title); add.Children.Add(date);
        add.Children.Add(Btn("Προσθήκη", Add_Click)); DockPanel.SetDock(add, Dock.Bottom); dock.Children.Add(add);

        var bar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        bar.Children.Add(Btn("Ολοκληρώθηκε / επαναφορά", (_, _) => { if (list.SelectedItem is ListBoxItem { Tag: Reminder r }) { DeadlineService.SetDone(r.Id, !r.Done); Refresh(); } }));
        bar.Children.Add(Btn("Διαγραφή", (_, _) => { if (list.SelectedItem is ListBoxItem { Tag: Reminder r }) { if (r.Builtin) Dlg.Show("Οι προθεσμίες από τους κανόνες δεν διαγράφονται· σημειώστε τις ως ολοκληρωμένες.", Title, MessageBoxButton.OK, MessageBoxImage.Information); else { DeadlineService.Remove(r.Id); Refresh(); } } }));
        bar.Children.Add(Btn("Δόσεις ΕΝΦΙΑ…", Instalments_Click)); bar.Children.Add(Btn("Εξαγωγή .ics…", Export_Click));
        info.Margin = new Thickness(10, 0, 0, 0); info.VerticalAlignment = VerticalAlignment.Center; info.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush"); bar.Children.Add(info);
        DockPanel.SetDock(bar, Dock.Bottom); dock.Children.Add(bar);

        dock.Children.Add(list); Content = dock; Refresh();
    }

    static Button Btn(string t, RoutedEventHandler h) { var b = new Button { Content = t, Margin = new Thickness(0, 0, 8, 0), Padding = new Thickness(10, 4, 10, 4) }; b.Click += h; return b; }

    void Refresh()
    {
        items = DeadlineService.All(rules, DateTime.Today); list.Items.Clear();
        foreach (var r in items)
        {
            var left = (r.Date.Date - DateTime.Today).Days;
            var when = r.Done ? "ολοκληρώθηκε" : left < 0 ? $"έληξε πριν {-left} ημ." : left == 0 ? "ΣΗΜΕΡΑ" : $"σε {left} ημ.";
            var sp = new StackPanel(); sp.Children.Add(new TextBlock { Text = $"{r.Date:dd/MM/yyyy} — {r.Title}   ({when})", FontWeight = r.Done ? FontWeights.Normal : FontWeights.SemiBold, TextDecorations = r.Done ? TextDecorations.Strikethrough : null });
            if (r.Note != "") { var n = new TextBlock { Text = r.Note, TextWrapping = TextWrapping.Wrap, FontSize = 12 }; n.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush"); sp.Children.Add(n); }
            list.Items.Add(new ListBoxItem { Content = sp, Tag = r });
        }
        info.Text = $"{items.Count(x => !x.Done)} ενεργές";
    }

    void Add_Click(object s, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(title.Text) || date.SelectedDate == null) { Dlg.Show("Δώστε τίτλο και ημερομηνία.", Title, MessageBoxButton.OK, MessageBoxImage.Information); return; }
        DeadlineService.Add(title.Text, date.SelectedDate.Value); title.Clear(); Refresh();
    }

    void Instalments_Click(object s, RoutedEventArgs e)
    {
        var tax = Prompt("Συνολικός ΕΝΦΙΑ της πράξης προσδιορισμού (€):", "") ; if (tax == null) return;
        if (!decimal.TryParse(tax.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var t) || t <= 0) { Dlg.Show("Μη έγκυρο ποσό.", Title); return; }
        var iss = Prompt("Ημερομηνία έκδοσης της πράξης (ηη/μμ/εεεε):", DateTime.Today.ToString("dd/MM/yyyy")); if (iss == null) return;
        if (!DateTime.TryParseExact(iss, "d/M/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) { Dlg.Show("Μη έγκυρη ημερομηνία.", Title); return; }
        var added = DeadlineService.AddInstalments(t, d, d.Year);
        Dlg.Show(added.Count == 0 ? "Ο φόρος είναι έως 1 € και δεν είναι απαιτητός." : $"Προστέθηκαν {added.Count} δόσεις (άρθρο 15 ΚΦΠ· οι αργίες δεν λαμβάνονται υπόψη — επαληθεύστε με την πράξη).", Title, MessageBoxButton.OK, MessageBoxImage.Information); Refresh();
    }

    string? Prompt(string label, string def)
    {
        string? res = null;
        var w = new Window { Title = Title, SizeToContent = SizeToContent.WidthAndHeight, MinWidth = 380, ResizeMode = ResizeMode.NoResize, Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner, FontSize = 13, ShowInTaskbar = false };
        w.SetResourceReference(BackgroundProperty, "BgBrush"); w.SetResourceReference(ForegroundProperty, "FgBrush"); w.ThemeMode = ThemeMode;
        var tb = new TextBox { Text = def, Margin = new Thickness(0, 6, 0, 12) }; var ok = new Button { Content = "OK", IsDefault = true, MinWidth = 80, HorizontalAlignment = HorizontalAlignment.Right };
        ok.Click += (_, _) => { res = tb.Text.Trim(); w.Close(); };
        var sp = new StackPanel { Margin = new Thickness(18) }; sp.Children.Add(new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap }); sp.Children.Add(tb); sp.Children.Add(ok); w.Content = sp; w.ShowDialog(); return res;
    }

    void Export_Click(object s, RoutedEventArgs e)
    {
        var d = new Microsoft.Win32.SaveFileDialog { Filter = "Ημερολόγιο (*.ics)|*.ics", FileName = "enfiapro-prothesmies.ics", Title = "Εξαγωγή προθεσμιών" };
        if (d.ShowDialog() != true) return;
        try { System.IO.File.WriteAllText(d.FileName, DeadlineService.ToIcs(items, DateTime.Now), new System.Text.UTF8Encoding(false)); info.Text = "Αποθηκεύτηκε: " + d.FileName; }
        catch (Exception ex) { Dlg.Show("Η εξαγωγή απέτυχε: " + ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Warning); }
    }
}
