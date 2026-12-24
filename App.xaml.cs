using System.Windows;
using Microsoft.Win32;
using EnfiaPro.Services;
namespace EnfiaPro;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // προαιρετική εισαγωγή του installer: μόνο το παράθυρο του video, χωρίς κύριο παράθυρο, ρυθμίσεις ή δίκτυο
        if (e.Args.Contains("--installer-intro"))
        {
            try { MainWindow = new IntroWindow(); ShutdownMode = ShutdownMode.OnMainWindowClose; MainWindow.Show(); } catch { Shutdown(); }
            return;
        }
        try { UserData.RecoverPendingRestore(); }
        catch (Exception ex)
        {
            MessageBox.Show("Δεν ολοκληρώθηκε η ανάκτηση δεδομένων. Η εφαρμογή δεν θα ανοίξει για να προστατευθούν τα αρχεία.\n\n" + ex.Message,
                "ΕΝΦΙΑ Pro — Ανάκτηση", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }
        ThemeService.Apply(AppSettings.Load());
        SystemEvents.UserPreferenceChanged += (_, _) => Dispatcher.Invoke(() =>
        { var c = AppSettings.Load(); if (c.Theme == "System") ThemeService.Apply(c); });
        // πιο καθαρά γράμματα (ClearType, μορφοποίηση «Display») και το Fluent θέμα σε όλα τα παράθυρα
        // (χωρίς το θέμα ανά παράθυρο, τα πτυσσόμενα μενού εμφανίζονται χωρίς πλαίσιο)
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler((s, _) =>
        { if (s is Window w) { System.Windows.Media.TextOptions.SetTextFormattingMode(w, System.Windows.Media.TextFormattingMode.Display); System.Windows.Media.TextOptions.SetTextRenderingMode(w, System.Windows.Media.TextRenderingMode.ClearType); if (w.ThemeMode != ThemeMode) w.ThemeMode = ThemeMode; } }));
        // κανένα απρόβλεπτο σφάλμα δεν πρέπει να κλείνει την εφαρμογή: εμφανίζεται μήνυμα και η εργασία συνεχίζεται
        DispatcherUnhandledException += (_, args) =>
        {
            try { Dlg.Show("Παρουσιάστηκε απρόσμενο σφάλμα: " + args.Exception.Message + Environment.NewLine + Environment.NewLine + "Ελέγξτε την εργασία σας, αποθηκεύστε εάν είναι ασφαλές και αναφέρετε το σφάλμα (Πληροφορίες → έκδοση " + AppSettings.Version + ").", "ΕΝΦΙΑ Pro", MessageBoxButton.OK, MessageBoxImage.Warning); } catch { }
            args.Handled = true;
        };
        // χωρίς παράθυρο: «EnfiaPro.exe --ai-package» ελέγχει νέους νόμους και φτιάχνει πακέτο ανάλυσης για το Claude (το χρησιμοποιεί το EnfiaPro-AI-Update.bat)
        if (e.Args.Contains("--ai-package"))
        {   // δεν ανοίγει κύριο παράθυρο· η εφαρμογή κλείνει με ρητό Shutdown μόλις τελειώσει
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            _ = Task.Run(async () =>
            {
                try { await AiUpdate.BuildPackageNowAsync(!e.Args.Contains("--no-check")); } catch { } finally { Dispatcher.Invoke(Shutdown); }
            });
            return;
        }
        base.OnStartup(e);
        new MainWindow().Show();   // χωρίς StartupUri στο App.xaml, ώστε η εισαγωγή του installer και το --ai-package να μην ανοίγουν το κύριο παράθυρο
        // εργαλείο ελέγχου εμφάνισης (QA): ENFIA_SHOT="σελίδα|θέμα|αρχείο.png" – αποθηκεύει στιγμιότυπο και κλείνει (π.χ. inh|Dark|C:\tmp\a.png)
        var bench = Environment.GetEnvironmentVariable("ENFIA_BENCH");
        if (!string.IsNullOrWhiteSpace(bench))
        {
            var tb = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2500) };
            tb.Tick += (_, _) => { tb.Stop(); try { (MainWindow as MainWindow)?.DevBench(bench); } catch (Exception ex) { System.IO.File.WriteAllText(bench, ex.ToString()); } Shutdown(); };
            tb.Start();
        }
        var shot = Environment.GetEnvironmentVariable("ENFIA_SHOT");
        if (!string.IsNullOrWhiteSpace(shot))
        {
            var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1800) };
            t.Tick += (_, _) => { t.Stop(); try { (MainWindow as MainWindow)?.DevShot(shot); } catch { } Shutdown(); };
            t.Start();
        }
    }
}
