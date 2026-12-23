using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using EnfiaPro.Models;
using EnfiaPro.Services;
namespace EnfiaPro;

/// Εκτίμηση φορολογητέας αξίας κατοικίας (άρθρο 6 παρ.8.1 ΚΦΠ) με δυνατότητα εγγραφής στο επιλεγμένο ακίνητο.
public class ResidenceValueWindow : Window
{
    readonly Rules rules; readonly PropertyItem p; readonly int year;
    readonly TextBox zone = new(), main = new(), aux = new(), se = new() { Text = "1,0" }, age = new(), share = new();
    readonly ComboBox floor = new(), front = new();
    readonly CheckBox pres = new() { Content = "Διατηρητέο (×0,80)" }, expr = new() { Content = "Απαλλοτριωτέο (×0,75)" }, unf = new() { Content = "Ημιτελές (×0,40)" };
    readonly TextBox outBox = new() { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, Height = 150, FontFamily = new System.Windows.Media.FontFamily("Consolas"), VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    readonly TextBox pCoef = new() { Text = "1,0" }, pStart = new(), pArea = new(), pSao = new(), pBuilt = new();
    readonly ComboBox pFront = new(), pCond = new();
    readonly Expander plotEx = new() { Header = "Προσθήκη αξίας οικοπέδου (παρ.8.3) – για κατοικία με δηλωμένο οικόπεδο", Margin = new Thickness(0, 6, 0, 0) };
    readonly CheckBox storage = new() { Content = "Αποθήκη / γεωργικό κτίσμα (παρ.8.4) αντί για κατοικία", Margin = new Thickness(0, 4, 0, 4) };
    decimal? last; decimal last100;
    public ResidenceValueWindow(Rules r, PropertyItem item, int taxYear)
    {
        rules = r; p = item; year = taxYear; Title = "Αντικειμενική αξία κατοικίας (άρθρο 6 παρ.8.1)"; Width = 560; SizeToContent = SizeToContent.Height; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SetResourceReference(BackgroundProperty, "BgBrush"); SetResourceReference(ForegroundProperty, "FgBrush"); FontFamily = new System.Windows.Media.FontFamily("Segoe UI");
        floor.ItemsSource = new[] { "Υπόγειο", "Ισόγειο", "1ος", "2ος", "3ος", "4ος", "5ος", "6ος και άνω" }; floor.SelectedIndex = 1;
        front.ItemsSource = new[] { "Καμία πρόσοψη (0,80)", "Μία οδός (1,00)", "Δύο+ οδοί / οδός και πλατεία (1,05)" }; front.SelectedIndex = 1;
        zone.Text = Services.GreekNumber.Format(p.ZonePrice); main.Text = Services.GreekNumber.Format(p.Area); aux.Text = Services.GreekNumber.Format(p.AuxArea);
        age.Text = Math.Max(0, taxYear - p.BuildYear).ToString(); share.Text = Services.GreekNumber.Format(p.OwnershipPct); unf.IsChecked = p.Unfinished;
        var sp = new StackPanel { Margin = new Thickness(16) };
        sp.Children.Add(Ui.Muted(new TextBlock { Text = "Εκτίμηση της φορολογητέας αξίας από τον τύπο του νόμου. Η επίσημη τιμή είναι αυτή του πιστοποιητικού της ΑΑΔΕ (η αξία οικοπέδου δεν περιλαμβάνεται).", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) }));
        Row(sp, "Τιμή ζώνης (€/τ.μ.):", zone); Row(sp, "Κύριοι χώροι (τ.μ.):", main); Row(sp, "Βοηθητικοί χώροι (τ.μ.):", aux); Row(sp, "Όροφος:", floor);
        Row(sp, "Συντελεστής εμπορικότητας Σ.Ε. οδού:", se); Row(sp, "Πρόσοψη:", front); Row(sp, "Παλαιότητα (έτη):", age); Row(sp, "Ποσοστό κυριότητας (%):", share);
        sp.Children.Add(storage); var fl = new WrapPanel(); fl.Children.Add(pres); fl.Children.Add(expr); fl.Children.Add(unf); foreach (CheckBox c in fl.Children) c.Margin = new Thickness(0, 4, 14, 4); sp.Children.Add(fl);
        var calc = new Button { Content = "Υπολογισμός", Margin = new Thickness(0, 8, 8, 8) }; calc.Click += (_, _) => Calc();
        var apply = new Button { Content = "Εγγραφή στην «Αντικειμενική αξία» του ακινήτου" }; apply.Click += (_, _) => { Calc(); if (last != null) { p.ObjectiveValue = (double)last100; DialogResult = true; } };
        pFront.ItemsSource = new[] { "Καμία πρόσοψη (0,80)", "Μία οδός (1,00)", "Δύο+ οδοί / οδός και πλατεία (1,08)" }; pFront.SelectedIndex = 1;
        pCond.ItemsSource = new[] { "Κανονικό", "Μη οικοδομήσιμο, δεν τακτοποιείται (0,60)", "Μη οικοδομήσιμο, τακτοποιείται (0,80)", "Απαλλοτριωτέο (0,80)", "Αναστολή οικοδομικών αδειών (0,90)" }; pCond.SelectedIndex = 0;
        var psp = new StackPanel { Margin = new Thickness(6) }; Row(psp, "Συντελεστής οικοπέδου Σ.Ο.:", pCoef); Row(psp, "Συνολική τιμή εκκίνησης (€/τ.μ.):", pStart); Row(psp, "Επιφάνεια οικοπέδου (τ.μ.):", pArea);
        Row(psp, "Σ.Α.Ο. (συντελεστής αξιοποίησης):", pSao); Row(psp, "Επιφάνεια υφισταμένων κτισμάτων (τ.μ.):", pBuilt); Row(psp, "Πρόσοψη οικοπέδου:", pFront); Row(psp, "Ειδικές συνθήκες:", pCond);
        plotEx.Content = psp; sp.Children.Add(plotEx);
        var bar = new StackPanel { Orientation = Orientation.Horizontal }; bar.Children.Add(calc); bar.Children.Add(apply); sp.Children.Add(bar); sp.Children.Add(outBox);
        Content = sp;
    }
    static void Row(StackPanel sp, string label, Control c)
    { var d = new DockPanel { Margin = new Thickness(0, 2, 0, 2) }; d.Children.Add(new TextBlock { Text = label, Width = 250, VerticalAlignment = VerticalAlignment.Center }); d.Children.Add(c); sp.Children.Add(d); }
    static decimal N(string t) => Services.GreekNumber.Parse(t);
    (decimal Total, List<string> Steps) Compute(double shareVal)
    {
        var fr = front.SelectedIndex switch { 0 => Frontage.None, 1 => Frontage.One, _ => Frontage.TwoPlus };
        var svc = new ResidenceValueService(rules); var inp = new ResidenceInput(N(zone.Text), N(main.Text), N(aux.Text), floor.SelectedIndex - 1, (double)N(se.Text), fr, (int)N(age.Text), pres.IsChecked == true, expr.IsChecked == true, unf.IsChecked == true, shareVal); var x = storage.IsChecked == true ? svc.Storage(inp) : svc.Calculate(inp);
        decimal total = x.Value; var steps = new List<string>(x.Steps);
        if (plotEx.IsExpanded && N(pArea.Text) > 0)
        {
            var pl = new ResidenceValueService(rules).Plot(new PlotInput((double)N(pCoef.Text), N(pStart.Text), N(pArea.Text), pFront.SelectedIndex switch { 0 => Frontage.None, 1 => Frontage.One, _ => Frontage.TwoPlus },
                (PlotCondition)Math.Max(0, pCond.SelectedIndex), (double)N(pSao.Text), N(pBuilt.Text), shareVal));
            total += pl.Value; steps.Add("ΟΙΚΟΠΕΔΟ: " + pl.Value.ToString("N2") + " € – " + string.Join(" ", pl.Steps));
        }
        return (total, steps);
    }
    void Calc()
    {
        var fields = new List<(TextBox, string, bool)> { (zone, "Τιμή ζώνης", false), (main, "Κύριοι χώροι", false), (aux, "Βοηθητικοί χώροι", false), (se, "Συντελεστής εμπορικότητας", false), (age, "Παλαιότητα", true), (share, "Ποσοστό κυριότητας", false) };
        if (plotEx.IsExpanded) fields.AddRange(new[] { (pCoef, "Σ.Ο.", false), (pStart, "Τιμή εκκίνησης", false), (pArea, "Επιφάνεια οικοπέδου", false), (pSao, "Σ.Α.Ο.", false), (pBuilt, "Υφιστάμενα κτίσματα", false) });
        if (Ui.RejectInvalidNumbers(outBox, fields.ToArray())) { last = null; return; }
        try
        {
            var (total, steps) = Compute((double)N(share.Text)); var (full, _) = Compute(100);
            if (year < 2026) steps.Add($"⚠ Έτος {year}: οι συντελεστές είναι του ΚΦΠ (ν.5219/2025). Για παλαιότερες ημερομηνίες (κληρονομιά, μεταβίβαση, δωρεά) η αντικειμενική αξία προσδιοριζόταν με τις τιμές ζώνης και τα κριτήρια που ίσχυαν τότε – χρησιμοποιήστε το πιστοποιητικό αντικειμενικής αξίας της ημερομηνίας.");
            if (N(share.Text) < 100m) steps.Add($"Στο ακίνητο εγγράφεται η αξία στο 100% ({full:N2} €)· ο υπολογισμός ΕΝΦΙΑ εφαρμόζει το ποσοστό ({N(share.Text):0.##}%) και το Σ.Συνιδιοκτησίας 0,90 (άρθρο 6 παρ.9α ΚΦΠ).");
            last = total; last100 = full; outBox.Text = $"ΑΞΙΑ ≈ {total:N2} €{Environment.NewLine}" + string.Join(Environment.NewLine, steps);
        }
        catch (Exception ex) { last = null; outBox.Text = "Σφάλμα: " + ex.Message; }
    }
}
