using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using EnfiaPro.Services;
namespace EnfiaPro;
public partial class TransactionView : UserControl
{
    readonly Rules rules;
    public TransactionView(Rules r, double objective = 0) { InitializeComponent(); Ui.AddResultButtons(Out, "FMA"); Ui.EnterToCalc(this, () => Calc(this, new RoutedEventArgs())); rules = r; TxDate.SelectedDate = DateTime.Today; Obj.Text = Services.GreekNumber.Format(objective); }
    static decimal P(string t) => Services.GreekNumber.Parse(t);
    void Calc(object s, RoutedEventArgs e)
    {
        if (Ui.RejectInvalidNumbers(Out, (Price, "Τίμημα", false), (Obj, "Αντικειμενική αξία", false), (FhKids, "Τέκνα", true), (FhOwned, "Ήδη κατεχόμενα τ.μ.", false))) return;
        if (NewBuild.IsChecked == true)
        {
            var vr = new TransactionTaxService(rules).Vat(TxDate.SelectedDate ?? DateTime.Today, P(Price.Text), true, VatSusp.IsChecked == true);
            if (vr.Applies) { var nl = Environment.NewLine; Out.Text = $"ΦΠΑ {vr.RatePct:0.##}%: {vr.Vat:N2} €{nl}Συνολικό τίμημα με ΦΠΑ: {vr.Gross:N2} €{nl}{nl}" + string.Join(nl, vr.Notes.Select(n => "⚠ " + n)); return; }
        }
        TxResult x;
        try { x = new TransactionTaxService(rules).Calculate(Auction.IsChecked == true ? TxKind.Auction : TxKind.Sale, P(Price.Text), P(Obj.Text), (Red.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "",
            FhOn.IsChecked == true ? new FirstHomeInput((FhStatus.SelectedItem as ComboBoxItem)?.Tag?.ToString() == "M" ? FamilyStatus.Married : FamilyStatus.Single,
                int.TryParse(FhKids.Text, out var k) ? Math.Max(0, k) : 0, FhDis.IsChecked == true, FhPlot.IsChecked == true, (double)P(FhOwned.Text), FhThrace.IsChecked == true, FhRelative.IsChecked == true) : null, Agri.IsChecked == true, TxDate.SelectedDate, FireSvc.IsChecked == true, NonEu.IsChecked == true); }
        catch (Exception ex) { Out.Text = "⚠ " + ex.Message; return; }
        var sb = new StringBuilder($"Βάση {x.Basis:N2}€\nΦΜΑ {x.Fma:N2}€\nΕισφορά υπέρ δήμων {x.Municipal:N2}€\nΛοιπές εισφορές {x.Other:N2}€\nΣΥΝΟΛΟ {x.Total:N2}€\n\n");
        foreach (var n in x.Notes) sb.AppendLine("⚠ " + n);
        var when = TxDate.SelectedDate ?? DateTime.Today;
        if (NewBuild.IsChecked != true && when >= new DateTime(2006, 1, 1))
            sb.AppendLine("ℹ Πρώτη μεταβίβαση νεόδμητου από κατασκευαστή (οικοδομική άδεια από 1.1.2006) υπόκειται σε ΦΠΑ και όχι σε ΦΜΑ· ελέγξτε αν ισχύει αναστολή ΦΠΑ για την ημερομηνία της σύμβασης. Ο υπολογισμός εδώ αφορά ΦΜΑ.");
        Out.Text = sb.ToString();
    }
    void CalcClawback(object s, RoutedEventArgs e)
    {
        var x = new TransactionTaxService(rules).Clawback(P(CbEx.Text), P(CbTot.Text), P(CbNow.Text));
        var sb = new StringBuilder("Βάση " + x.Basis.ToString("N2") + "€" + Environment.NewLine + "ΦΜΑ " + x.Fma.ToString("N2") + "€" + Environment.NewLine + "Εισφορά υπέρ δήμων " + x.Municipal.ToString("N2") + "€" + Environment.NewLine + "ΣΥΝΟΛΟ " + x.Total.ToString("N2") + "€" + Environment.NewLine + Environment.NewLine);
        foreach (var n in x.Notes) sb.AppendLine("⚠ " + n); Out.Text = sb.ToString();
    }
}
