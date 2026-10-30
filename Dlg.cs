using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
namespace EnfiaPro;

/// Παράθυρο μηνύματος που ακολουθεί το θέμα και το στυλ της εφαρμογής (αντί για το εγγενές MessageBox των Windows).
/// Ίδια υπογραφή με το MessageBox.Show ώστε να αντικαθιστά κάθε χρήση.
public static class Dlg
{
    public static MessageBoxResult Show(string message, string? title = null, MessageBoxButton buttons = MessageBoxButton.OK, MessageBoxImage icon = MessageBoxImage.None)
    {
        var result = buttons switch { MessageBoxButton.YesNo or MessageBoxButton.YesNoCancel => MessageBoxResult.No, MessageBoxButton.OKCancel => MessageBoxResult.Cancel, _ => MessageBoxResult.OK };
        if (buttons == MessageBoxButton.YesNoCancel) result = MessageBoxResult.Cancel;
        var win = new Window
        {
            Title = title ?? "ΕΝΦΙΑ Pro", SizeToContent = SizeToContent.WidthAndHeight, MaxWidth = 620, MinWidth = 360, ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, FontSize = 14
        };
        var owner = Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive) ?? Application.Current?.MainWindow;
        if (owner != null && owner.IsVisible && !ReferenceEquals(owner, win)) win.Owner = owner; else win.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        win.SetResourceReference(Window.BackgroundProperty, "BgBrush"); win.SetResourceReference(Window.ForegroundProperty, "FgBrush");
        if (Application.Current != null) win.ThemeMode = Application.Current.ThemeMode;

        string glyph = icon switch { MessageBoxImage.Error => "⛔", MessageBoxImage.Warning => "⚠", MessageBoxImage.Question => "❓", MessageBoxImage.Information => "ℹ", _ => "" };
        var body = new DockPanel { Margin = new Thickness(20, 18, 20, 16) };
        var bar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
        DockPanel.SetDock(bar, Dock.Bottom); body.Children.Add(bar);
        if (glyph != "")
        {
            var g = new TextBlock { Text = glyph, FontSize = 30, Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Top };
            g.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush"); DockPanel.SetDock(g, Dock.Left); body.Children.Add(g);
        }
        body.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, MaxWidth = 500 });

        void Add(string text, MessageBoxResult r, bool isDefault = false)
        {
            var b = new Button { Content = text, MinWidth = 90, Margin = new Thickness(8, 0, 0, 0), IsDefault = isDefault };
            b.Click += (_, _) => { result = r; win.Close(); }; bar.Children.Add(b);
        }
        switch (buttons)
        {
            case MessageBoxButton.OK: Add("ΟΚ", MessageBoxResult.OK, true); break;
            case MessageBoxButton.OKCancel: Add("ΟΚ", MessageBoxResult.OK, true); Add("Άκυρο", MessageBoxResult.Cancel); break;
            case MessageBoxButton.YesNo: Add("Ναι", MessageBoxResult.Yes, true); Add("Όχι", MessageBoxResult.No); break;
            case MessageBoxButton.YesNoCancel: Add("Ναι", MessageBoxResult.Yes, true); Add("Όχι", MessageBoxResult.No); Add("Άκυρο", MessageBoxResult.Cancel); break;
        }
        win.PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { win.Close(); e.Handled = true; } };
        win.Content = body;
        win.ShowDialog();
        return result;
    }
}
