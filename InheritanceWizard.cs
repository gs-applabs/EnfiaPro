using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
namespace EnfiaPro;

/// Οδηγός «βήμα προς βήμα» κληρονομιάς: ημερομηνία θανάτου → οικογένεια → περιουσία → υπολογισμός.
/// Χρησιμοποιεί το παράθυρο του οδηγού με θέμα της εφαρμογής· τα αποτελέσματα συμπληρώνουν την οθόνη κληρονομιάς.
public sealed class InheritanceWizard : Window
{
    public record Answers(string Death, bool Spouse, int Kids, string Listed, string Other, string Debts, string Late);
    public Answers? Result { get; private set; }
    readonly TextBox death = new() { Text = "01/01/2026", Width = 120 }, kids = new() { Text = "2", Width = 50 }, listed = new() { Text = "0", Width = 110 },
        other = new() { Text = "0", Width = 110 }, debts = new() { Text = "0", Width = 110 }, late = new() { Text = "0", Width = 50 };
    readonly CheckBox spouse = new() { Content = "Επιζών σύζυγος", IsChecked = true };
    readonly List<StackPanel> pages = new(); readonly TextBlock stepInfo = new(); readonly Button back = new() { Content = "← Πίσω", MinWidth = 90, Margin = new Thickness(8, 0, 0, 0) },
        next = new() { MinWidth = 110, Margin = new Thickness(8, 0, 0, 0), IsDefault = true };
    int step;

    static TextBlock Info(string t) { var b = new TextBlock { Text = t, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10), MaxWidth = 480 }; b.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush"); return b; }
    static StackPanel Row(string label, Control c) { var p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 4) }; p.Children.Add(new TextBlock { Text = label, Width = 280, VerticalAlignment = VerticalAlignment.Center }); p.Children.Add(c); return p; }

    public InheritanceWizard(string currentDeath)
    {
        Title = "Οδηγός κληρονομιάς"; SizeToContent = SizeToContent.WidthAndHeight; MinWidth = 560; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; FontSize = 14;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; death.Text = currentDeath;
        var owner = Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive) ?? Application.Current?.MainWindow;
        if (owner != null && owner.IsVisible) Owner = owner; else WindowStartupLocation = WindowStartupLocation.CenterScreen;
        SetResourceReference(BackgroundProperty, "BgBrush"); SetResourceReference(ForegroundProperty, "FgBrush");
        if (Application.Current != null) ThemeMode = Application.Current.ThemeMode;

        var p1 = new StackPanel(); p1.Children.Add(Info("Βήμα 1: Ο νόμος που εφαρμόζεται καθορίζεται από την ημερομηνία θανάτου (όχι από σήμερα).")); p1.Children.Add(Row("Ημερομηνία θανάτου (ηη/μμ/εεεε)", death));
        p1.Children.Add(Row("Μήνες καθυστέρησης δήλωσης", late));
        var p2 = new StackPanel(); p2.Children.Add(Info("Βήμα 2: Οικογένεια. Ο οδηγός συμπληρώνει τις μερίδες εξ αδιαθέτου (1η τάξη). Με διαθήκη ή άλλες τάξεις προσαρμόστε μετά τον πίνακα.")); p2.Children.Add(spouse); p2.Children.Add(Row("Αριθμός τέκνων", kids));
        var p3 = new StackPanel(); p3.Children.Add(Info("Βήμα 3: Περιουσία. Τα ακίνητα του φακέλου προστίθενται αυτόματα· εδώ δίνετε τα υπόλοιπα.")); p3.Children.Add(Row("Εισηγμένες μετοχές (€)", listed)); p3.Children.Add(Row("Λοιπά περιουσιακά, καταθέσεις (€)", other)); p3.Children.Add(Row("Χρέη (€)", debts));
        var agriHint = Info(""); p3.Children.Add(agriHint);
        void Hint()
        {
            agriHint.Text = DateTime.TryParseExact(death.Text, "dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d) && d >= new DateTime(1979, 6, 1) && d <= new DateTime(2010, 4, 22)
                ? "Αν ο θανών ήταν αγρότης και υπάρχουν γεωργικές/κτηνοτροφικές εκτάσεις, μετά τον οδηγό ενεργοποιήστε «Στήλες γεωργικών αφορολόγητων» και συμπληρώστε αξία και στρέμματα (αφορολόγητο 1979–2010)."
                : "";
        }
        death.TextChanged += (_, _) => Hint(); Hint();
        pages.AddRange(new[] { p1, p2, p3 });

        var root = new DockPanel { Margin = new Thickness(22, 18, 22, 16) }; var bar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        var cancel = new Button { Content = "Άκυρο", MinWidth = 90, Margin = new Thickness(8, 0, 0, 0), IsCancel = true };
        bar.Children.Add(cancel); bar.Children.Add(back); bar.Children.Add(next); DockPanel.SetDock(bar, Dock.Bottom); root.Children.Add(bar);
        stepInfo.FontWeight = FontWeights.SemiBold; stepInfo.Margin = new Thickness(0, 0, 0, 8); DockPanel.SetDock(stepInfo, Dock.Top); root.Children.Add(stepInfo);
        var host = new ContentControl(); root.Children.Add(host); Content = root;
        void Show() { host.Content = pages[step]; stepInfo.Text = $"Βήμα {step + 1} από {pages.Count}"; back.IsEnabled = step > 0; next.Content = step == pages.Count - 1 ? "Υπολογισμός ✓" : "Επόμενο →"; }
        back.Click += (_, _) => { step--; Show(); };
        next.Click += (_, _) =>
        {
            if (step == 0 && !DateTime.TryParseExact(death.Text, "dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _)) { Dlg.Show("Δώστε έγκυρη ημερομηνία θανάτου ηη/μμ/εεεε.", "Οδηγός κληρονομιάς", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (step < pages.Count - 1) { step++; Show(); return; }
            Result = new Answers(death.Text, spouse.IsChecked == true, int.TryParse(kids.Text, out var k) ? k : 0, listed.Text, other.Text, debts.Text, late.Text); DialogResult = true;
        };
        Show();
    }
}
