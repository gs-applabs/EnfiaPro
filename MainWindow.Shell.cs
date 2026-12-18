using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using EnfiaPro.Services;
namespace EnfiaPro;

// Κέλυφος: σύμπτυξη πλευρικού μενού, ένδειξη εκκρεμοτήτων νομοθεσίας, συντομεύσεις Ctrl+1..7
public partial class MainWindow
{
    static readonly string[] NavOrder = { "dash", "props", "e9y", "enfia", "inh", "don", "tx", "rules" };
    readonly Dictionary<RadioButton, string> navFull = new();
    bool collapsed;

    void InitShell()
    {
        foreach (var rb in LogicalTreeHelperAll<RadioButton>(NavPanel)) navFull[rb] = (string)rb.Content;
        foreach (var kv in navFull) kv.Key.ToolTip = kv.Value.Replace("   ", " ").Trim();
        Busy.IsVisibleChanged += (_, _) => BusyRot.BeginAnimation(System.Windows.Media.RotateTransform.AngleProperty, Busy.IsVisible
            ? new System.Windows.Media.Animation.DoubleAnimation(0, 360, TimeSpan.FromSeconds(0.9)) { RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever } : null);
        collapsed = cfg.SidebarCollapsed; ApplyCollapse(); UpdateBadge();
    }

    /// Στιγμιότυπο για έλεγχο εμφάνισης (βλ. App.OnStartup). Μορφή: σελίδα|θέμα|αρχείο· σελίδα «sources» ανοίγει τις νομικές πηγές με την προβολή PDF.
    /// QA: ENFIA_BENCH=αρχείο.txt – χρόνος εμφάνισης κάθε σελίδας (ms) δύο φορές (πρώτη/δεύτερη) και κλείσιμο
    public void DevBench(string file)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var page in new[] { "dash", "props", "e9y", "enfia", "inh", "don", "tx", "rules", "dash", "props", "inh", "rules" })
        {
            var sw = System.Diagnostics.Stopwatch.StartNew(); Navigate(page);
            Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ContextIdle);
            sb.AppendLine($"{page,-6} {sw.ElapsedMilliseconds,5} ms");
        }
        System.IO.File.WriteAllText(file, sb.ToString());
    }

    public void DevShot(string spec)
    {
        var parts = spec.Split('|'); if (parts.Length < 3) return;
        var c = AppSettings.Load(); c.Theme = parts[1]; ThemeService.Apply(c);
        FrameworkElement target = this;
        if (parts[0] == "sources") { var w = new SourcesWindow(rules, "N1591-1986-art14.md") { Owner = this, Width = 1280, Height = 780 }; w.Show(); w.DevShowPdf(); w.UpdateLayout(); target = w; }
        else if (parts[0] == "source-ref") { var w = new SourcesWindow(rules, "E9-POL-1061-2012-reference.md") { Owner = this, Width = 1280, Height = 780 }; w.Show(); w.UpdateLayout(); target = w; }
        else if (parts[0] == "ai") { var w = new AiUpdateWindow { Owner = this, Width = 980, Height = 820 }; w.Show(); w.UpdateLayout(); target = w; }
        else Navigate(parts[0]);
        target.UpdateLayout();
        int W = (int)Math.Max(target.ActualWidth, 800), H = (int)Math.Max(target.ActualHeight, 600);
        var rtb = new System.Windows.Media.Imaging.RenderTargetBitmap(W, H, 96, 96, System.Windows.Media.PixelFormats.Pbgra32); rtb.Render(target);
        var enc = new System.Windows.Media.Imaging.PngBitmapEncoder(); enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(rtb));
        using var f = System.IO.File.Create(parts[2]); enc.Save(f);
    }

    void Collapse_Click(object s, RoutedEventArgs e) { collapsed = !collapsed; cfg.SidebarCollapsed = collapsed; cfg.Save(); ApplyCollapse(); }

    void ApplyCollapse()
    {
        SideCol.Width = new GridLength(collapsed ? 72 : 260);
        BrandText.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
        foreach (var t in NavPanel.Children.OfType<TextBlock>()) t.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
        BtnCollapse.Content = collapsed ? "▶" : "◀   Σύμπτυξη μενού";
        BtnCollapse.ToolTip = collapsed ? "Ανάπτυξη μενού" : "Σύμπτυξη μενού";
        foreach (var (rb, full) in navFull) { rb.Content = collapsed ? full.Split(' ')[0] : full; Big(rb); }
        foreach (var b in new[] { BtnTheme, BtnSettings, BtnAbout })
        {
            if (b.Content is string c && c.Contains("   ")) { b.Tag = c; b.ToolTip = c.Replace("   ", " "); }
            if (b.Tag is string full) b.Content = collapsed ? full.Split(' ')[0] : full;
            Big(b);
        }
        Brand.Margin = collapsed ? new Thickness(0, 20, 0, 20) : new Thickness(16, 20, 10, 20);
        Brand.HorizontalAlignment = collapsed ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        UpdateBadge();
    }

    /// Στη συμπτυγμένη μορφή: μεγαλύτερα, κεντραρισμένα εικονίδια (χωρίς κόψιμο)
    void Big(Control c)
    {
        if (collapsed) { c.FontSize = 24; c.HorizontalContentAlignment = HorizontalAlignment.Center; }
        else { c.ClearValue(Control.FontSizeProperty); c.HorizontalContentAlignment = HorizontalAlignment.Left; }
    }

    /// Εμφανίζει τον αριθμό μη ελεγμένων αλλαγών νομοθεσίας δίπλα στη «Βάση κανόνων».
    void UpdateBadge()
    {
        int n = LawWatchService.LoadState().PendingCount;
        var rb = navFull.Keys.FirstOrDefault(x => (x.Tag as string) == "rules"); if (rb == null) return;
        rb.Content = collapsed ? (n > 0 ? "📚" + n : "📚") : navFull[rb] + (n > 0 ? $"   ⚠ {n}" : "");
    }

    /// Ctrl+1…7 → σελίδες του μενού
    bool NavShortcut(Key k)
    {
        int i = k - Key.D1; if (i < 0 || i >= NavOrder.Length) return false;
        Navigate(NavOrder[i]); return true;
    }
}
