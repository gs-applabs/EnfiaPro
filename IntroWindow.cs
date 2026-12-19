using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
namespace EnfiaPro;

/// Προαιρετική εισαγωγή μετά την εγκατάσταση («EnfiaPro.exe --installer-intro»), μεταφορά του InstallerIntro.cs του Opsis σε WPF.
/// Παραλείπεται (κουμπί / Esc), κλείνει μόνη της το αργότερο σε 22″ και ό,τι σφάλμα κι αν συμβεί (π.χ. λείπει το WebView2) απλώς κλείνει.
/// Δεν φορτώνει δεδομένα χρήστη ή ρυθμίσεις και δεν έχει πρόσβαση στο δίκτυο.
public sealed class IntroWindow : Window
{
    const string Host = "opsis-intro.local";
    readonly DispatcherTimer _deadline = new() { Interval = TimeSpan.FromSeconds(22) };
    readonly WebView2 _view = new() { DefaultBackgroundColor = System.Drawing.Color.FromArgb(5, 8, 19) };
    readonly string _folder = Path.Combine(AppContext.BaseDirectory, "Assets", "intro");
    bool _closed;

    public IntroWindow()
    {
        Title = "ΕΝΦΙΑ Pro · GS App Labs";
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;
        Background = new SolidColorBrush(Color.FromRgb(5, 8, 19));
        var area = SystemParameters.WorkArea;
        double width = Math.Max(320, Math.Min(1280, Math.Min(area.Width - 48, (area.Height - 80) * 16 / 9)));
        var root = new Grid { Width = width, Height = width * 9 / 16 };
        root.Children.Add(_view);
        Content = root;
        _deadline.Tick += (_, _) => Finish();
        ContentRendered += async (_, _) => await StartAsync();
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Finish(); } };
        Closed += (_, _) => { _closed = true; _deadline.Stop(); _view.Dispose(); };
    }

    void Finish()
    {
        if (_closed) return;
        _closed = true;
        // εκτός του χειριστή συμβάντος του WebView2 (το Dispose μέσα του δεν επιτρέπεται)
        Dispatcher.BeginInvoke(Close);
    }

    async Task StartAsync()
    {
        _deadline.Start();
        try
        {
            if (!File.Exists(Path.Combine(_folder, "intro.mp4"))) { Finish(); return; }
            var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EnfiaPro", "WebView2Intro");
            var env = await CoreWebView2Environment.CreateAsync(null, data, new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required"));
            if (_closed) return;
            await _view.EnsureCoreWebView2Async(env);
            if (_closed) return;
            var core = _view.CoreWebView2;
            var url = $"https://{Host}/index.html?lang=greek";
            core.SetVirtualHostNameToFolderMapping(Host, _folder, CoreWebView2HostResourceAccessKind.DenyCors);
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsZoomControlEnabled = false;
            core.Settings.AreHostObjectsAllowed = false;
            core.NavigationStarting += (_, e) => e.Cancel = !string.Equals(e.Uri, url, StringComparison.Ordinal);
            core.FrameNavigationStarting += (_, e) => e.Cancel = true;
            core.NewWindowRequested += (_, e) => e.Handled = true;
            core.PermissionRequested += (_, e) => e.State = CoreWebView2PermissionState.Deny;
            core.DownloadStarting += (_, e) => { e.Cancel = true; e.Handled = true; };
            core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
            core.WebResourceRequested += (_, e) =>
            {
                if (!Uri.TryCreate(e.Request.Uri, UriKind.Absolute, out var u) || u.Scheme != "https" || u.Host != Host)
                    e.Response = core.Environment.CreateWebResourceResponse(null, 403, "Forbidden", "");
            };
            core.WebMessageReceived += (_, e) =>
            {
                if (e.Source != url) return;
                try { if (e.TryGetWebMessageAsString() is "ended" or "skip" or "error") Finish(); } catch { }
            };
            core.ProcessFailed += (_, _) => Finish();
            core.NavigationCompleted += (_, e) => { if (!e.IsSuccess) Finish(); };
            _view.Source = new Uri(url);
            _view.Focus();
        }
        catch { Finish(); } // η απουσία του WebView2 δεν πρέπει ποτέ να εμποδίζει την εγκατάσταση
    }
}
