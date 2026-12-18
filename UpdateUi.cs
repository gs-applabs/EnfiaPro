using System.Windows;
using System.Windows.Controls;
using EnfiaPro.Services;
namespace EnfiaPro;

public enum UpdateChoice { InstallNow, Later, Skip }

/// Διεπαφή ενημέρωσης της εφαρμογής: έλεγχος (ασύγχρονα, χωρίς πάγωμα του UI), popup επιλογής, λήψη με πρόοδο, εκτέλεση του installer.
/// Μόνο theme brushes (φωτεινό/σκούρο).
public static class UpdateUi
{
    static int busy;   // αποτρέπει διπλό έλεγχο/λήψη (διπλό κλικ, αυτόματος + χειροκίνητος)

    /// owner: παράθυρο-ιδιοκτήτης· manual: κουμπί/μενού (δείχνει πάντα αποτέλεσμα) ή αυτόματος έλεγχος εκκίνησης (σιωπηλός εκτός αν υπάρχει νέα έκδοση).
    /// beforeInstall: επιστρέφει false αν ο χρήστης ακύρωσε (π.χ. μη αποθηκευμένες αλλαγές)· shutdown: κλείνει την εφαρμογή αφού ξεκινήσει ο installer.
    public static async Task CheckAsync(Window? owner, AppSettings cfg, bool manual, Func<bool> beforeInstall, Action shutdown, string? sourceOverride = null, Action<string>? status = null)
    {
        if (Interlocked.CompareExchange(ref busy, 1, 0) != 0) { if (manual) Dlg.Show("Ένας έλεγχος/λήψη ενημέρωσης βρίσκεται ήδη σε εξέλιξη.", "Ενημέρωση ΕΝΦΙΑ Pro", MessageBoxButton.OK, MessageBoxImage.Information); return; }
        try
        {
            var source = sourceOverride ?? cfg.AppUpdateSource;
            if (!manual && (!cfg.AppUpdateAuto || string.IsNullOrWhiteSpace(source))) return;
            if (manual && string.IsNullOrWhiteSpace(source)) source = AppUpdateService.OfficialSource;
            status?.Invoke("Έλεγχος ενημερώσεων…");
            var now = DateTime.UtcNow;
            var res = await Task.Run(() => AppUpdateService.CheckAsync(source, AppSettings.Version, cfg.AppUpdateSkipped, manual, cfg.AppUpdateLastCheckUtc, cfg.AppUpdateLastAttemptUtc, now));
            if (res.Status == UpdateStatus.Throttled) { status?.Invoke(""); return; }
            if (res.Status != UpdateStatus.NotConfigured) { cfg.AppUpdateLastAttemptUtc = now; if (res.Status != UpdateStatus.Error) cfg.AppUpdateLastCheckUtc = now; try { cfg.Save(); } catch { } }
            status?.Invoke(res.Status == UpdateStatus.Error && !manual ? "" : res.Message);
            switch (res.Status)
            {
                case UpdateStatus.Available: await OfferAsync(owner, cfg, res.Manifest!, beforeInstall, shutdown); break;
                case UpdateStatus.Error: if (manual) Dlg.Show(res.Message, "Ενημέρωση ΕΝΦΙΑ Pro", MessageBoxButton.OK, MessageBoxImage.Warning); break;
                case UpdateStatus.NotConfigured: case UpdateStatus.UpToDate: if (manual) Dlg.Show(res.Message, "Ενημέρωση ΕΝΦΙΑ Pro", MessageBoxButton.OK, MessageBoxImage.Information); break;
            }
        }
        catch (Exception ex) { if (manual) Dlg.Show("Σφάλμα ελέγχου ενημερώσεων: " + ex.Message, "Ενημέρωση ΕΝΦΙΑ Pro", MessageBoxButton.OK, MessageBoxImage.Warning); }
        finally { Interlocked.Exchange(ref busy, 0); }
    }

    static async Task OfferAsync(Window? owner, AppSettings cfg, UpdateManifest m, Func<bool> beforeInstall, Action shutdown)
    {
        var choice = Prompt(owner, m);
        if (choice == UpdateChoice.Skip) { cfg.AppUpdateSkipped = m.Version; try { cfg.Save(); } catch { } return; }
        if (choice != UpdateChoice.InstallNow || !m.CanInstall) return;
        using var cts = new CancellationTokenSource();
        var pw = ProgressWindow(owner, cts, out var bar, out var label);
        pw.Show();
        VerifiedInstaller? v = null;
        try
        {
            v = await AppUpdateService.DownloadAndVerifyAsync(m, new Progress<int>(p => { bar.IsIndeterminate = false; bar.Value = p; label.Text = $"Λήψη… {p}%"; }), cts.Token);
            label.Text = "Η λήψη και ο έλεγχος SHA-256 ολοκληρώθηκαν.";
        }
        catch (OperationCanceledException) { pw.Close(); return; }
        catch (Exception ex)
        {
            pw.Close();
            Dlg.Show((ex is HashMismatchException ? "ΑΠΟΡΡΙΦΘΗΚΕ: " : "Η ενημέρωση δεν ολοκληρώθηκε: ") + ex.Message, "Ενημέρωση ΕΝΦΙΑ Pro", MessageBoxButton.OK, ex is HashMismatchException ? MessageBoxImage.Error : MessageBoxImage.Warning);
            return;
        }
        pw.Close();
        using (v)
        {
            var sig = v!.Signature == SignatureState.Trusted ? "Η ψηφιακή υπογραφή επαληθεύτηκε." : "Ο installer δεν είναι ψηφιακά υπογεγραμμένος· επαληθεύτηκε μόνο το SHA-256.";
            if (Dlg.Show($"Ο installer της έκδοσης {m.Version} κατέβηκε και το SHA-256 ταιριάζει. {sig}\n\nΘα ζητηθεί έγκριση διαχειριστή (UAC), η εφαρμογή θα κλείσει, θα εγκατασταθεί η νέα έκδοση και θα ανοίξει ξανά. Συνέχεια;",
                "Ενημέρωση ΕΝΦΙΑ Pro", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            if (!beforeInstall()) return;
            if (!AppUpdateService.Launch(v, AppSettings.Version, out var err)) { Dlg.Show(err, "Ενημέρωση ΕΝΦΙΑ Pro", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            // Ο installer (Inno Setup, Restart Manager) κλείνει/ανοίγει ξανά την εφαρμογή· κλείνουμε και μόνοι μας ώστε να ελευθερωθούν τα αρχεία.
            shutdown();
        }
        await Task.CompletedTask;
    }

    /// Στην εκκίνηση: αν η προηγούμενη ενημέρωση δεν ολοκληρώθηκε, ενημερώνει τον χρήστη μία φορά.
    public static void ReportLastOutcome()
    {
        var msg = AppUpdateService.ConsumeLastUpdateOutcome(AppSettings.Version);
        if (msg != null) Dlg.Show(msg, "Ενημέρωση ΕΝΦΙΑ Pro", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    static UpdateChoice Prompt(Window? owner, UpdateManifest m)
    {
        var choice = UpdateChoice.Later;
        var win = new Window { Title = "Νέα έκδοση ΕΝΦΙΑ Pro", SizeToContent = SizeToContent.Height, Width = 520, MaxHeight = 560, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, FontSize = 14 };
        if (owner != null && owner.IsVisible) { win.Owner = owner; win.WindowStartupLocation = WindowStartupLocation.CenterOwner; } else win.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        win.SetResourceReference(Window.BackgroundProperty, "BgBrush"); win.SetResourceReference(Window.ForegroundProperty, "FgBrush");
        if (Application.Current != null) win.ThemeMode = Application.Current.ThemeMode;
        var dock = new DockPanel { Margin = new Thickness(20, 18, 20, 16), LastChildFill = true };
        var bar = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        DockPanel.SetDock(bar, Dock.Bottom); dock.Children.Add(bar);
        void Add(string t, UpdateChoice c, bool def = false) { var b = new Button { Content = t, MinWidth = 90, Margin = new Thickness(8, 0, 0, 0), IsDefault = def }; b.Click += (_, _) => { choice = c; win.Close(); }; bar.Children.Add(b); }
        if (m.CanInstall) Add("Λήψη και εγκατάσταση", UpdateChoice.InstallNow);
        Add("Αργότερα", UpdateChoice.Later, true); Add("Παράλειψη αυτής της έκδοσης", UpdateChoice.Skip);
        var notesButton = new Button { Content = "Τι νέο υπάρχει", Margin = new Thickness(8,0,0,0) };
        notesButton.Click += (_,_) =>
        {
            if (m.OfficialReleasePage != null)
            {
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(m.OfficialReleasePage) { UseShellExecute = true })?.Dispose(); }
                catch (Exception ex) { Dlg.Show(ex.Message, "Τι νέο υπάρχει", MessageBoxButton.OK, MessageBoxImage.Warning); }
            }
            else Dlg.Show(string.IsNullOrWhiteSpace(m.Notes) ? "Δεν υπάρχουν σημειώσεις έκδοσης." : m.Notes,
                "Τι νέο υπάρχει", MessageBoxButton.OK, MessageBoxImage.Information);
        };
        bar.Children.Add(notesButton);
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock { Text = $"Διαθέσιμη έκδοση {m.Version} (τρέχουσα {AppSettings.Version})", FontWeight = FontWeights.SemiBold, FontSize = 16, TextWrapping = TextWrapping.Wrap });
        if (m.Notes != "")
        {
            var notes = new TextBlock { Text = m.Notes, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0) };
            sp.Children.Add(new ScrollViewer { Content = notes, MaxHeight = 280, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        }
        var info = new TextBlock { Text = m.CanInstall ? "Η λήψη ελέγχεται με SHA-256 πριν εκτελεστεί οτιδήποτε." : "Δεν υπάρχει επαληθευμένος installer. Διατίθενται μόνο οι επίσημες σημειώσεις έκδοσης.", Margin = new Thickness(0, 10, 0, 0), TextWrapping = TextWrapping.Wrap };
        info.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush"); sp.Children.Add(info);
        dock.Children.Add(sp); win.Content = dock;
        win.ShowDialog();
        return choice;
    }

    static Window ProgressWindow(Window? owner, CancellationTokenSource cts, out ProgressBar bar, out TextBlock label)
    {
        var win = new Window { Title = "Λήψη ενημέρωσης", SizeToContent = SizeToContent.Height, Width = 420, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, FontSize = 14 };
        if (owner != null && owner.IsVisible) { win.Owner = owner; win.WindowStartupLocation = WindowStartupLocation.CenterOwner; } else win.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        win.SetResourceReference(Window.BackgroundProperty, "BgBrush"); win.SetResourceReference(Window.ForegroundProperty, "FgBrush");
        if (Application.Current != null) win.ThemeMode = Application.Current.ThemeMode;
        var lbl = new TextBlock { Text = "Λήψη…" }; var pb = new ProgressBar { Height = 14, Margin = new Thickness(0, 10, 0, 12), IsIndeterminate = true, Maximum = 100 }; label = lbl; bar = pb;
        var cancel = new Button { Content = "Ακύρωση", MinWidth = 90, HorizontalAlignment = HorizontalAlignment.Right }; cancel.Click += (_, _) => cts.Cancel();
        var sp = new StackPanel { Margin = new Thickness(20, 18, 20, 16) }; sp.Children.Add(lbl); sp.Children.Add(pb); sp.Children.Add(cancel);
        win.Content = sp; win.Closing += (_, _) => { if (!cts.IsCancellationRequested && pb.Value < 100) cts.Cancel(); };
        return win;
    }
}
