using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using EnfiaPro.Services;
namespace EnfiaPro;
public partial class DonationView : UserControl
{
    readonly Rules rules;
    public DonationView(Rules r) { InitializeComponent(); Ui.AddResultButtons(Out, "Dorea"); Ui.EnterToCalc(this, () => Calc(this, new RoutedEventArgs())); rules = r; Rel.ItemsSource = Kinship.Labels.Where(k => k.Key != "" && k.Key != "child_minor").ToDictionary(k => k.Key, k => k.Key == "child" ? "Τέκνο" : k.Value); Rel.SelectedValue = "child"; Rel.SelectionChanged += CatChanged; Dt.SelectedDate = DateTime.Today; }
    string Category() => Kinship.CategoryFor((string?)Rel.SelectedValue ?? "child", Dt.SelectedDate ?? DateTime.Today) is var c && c == "B2" ? "B" : Kinship.CategoryFor((string?)Rel.SelectedValue ?? "child", Dt.SelectedDate ?? DateTime.Today);
    void CatChanged(object? s, EventArgs e) { if (CatInfo != null && Rel.SelectedValue != null) CatInfo.Text = "→ Κατηγορία " + Category() + "΄ (κατά την ημερομηνία της δωρεάς)"; }
    static decimal P(string t) => Services.GreekNumber.Parse(t);
    string TagOf(ComboBox c) => (c.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "";
    void Calc(object s, RoutedEventArgs e)
    {
        if (Ui.RejectInvalidNumbers(Out, (Val, "Αξία δωρεάς", false), (Prior, "Προγενέστερες δωρεές", false), (FhKids, "Τέκνα", true), (AgVal, "Αξία έκτασης", false), (AgStr, "Στρέμματα", false),
            (AgPrior, "Προηγούμενο αφορολόγητο €", false), (AgPriorStr, "Προηγούμενα στρέμματα", false))) return;
        try
        {
            var asset = Enum.Parse<DonationAsset>(TagOf(Kind)); decimal v = P(Val.Text);
            bool ag = AgOn.IsChecked == true;
            var home = FhOn.IsChecked == true || ag ? new Heir
            {
                FirstHome = FhOn.IsChecked == true, HomeValue = FhOn.IsChecked == true ? v : 0m, HomeIsPlot = FhPlot.IsChecked == true, Married = FhMarried.IsChecked == true, Children = int.TryParse(FhKids.Text, out var k) ? Math.Max(0, k) : 0,
                Relation = (string?)Rel.SelectedValue ?? "", AgriValue = ag ? P(AgVal.Text) : 0m, AgriStremmata = ag ? (double)P(AgStr.Text) : 0, Farmer = ag && AgFarmer.IsChecked == true, YoungFarmer = ag && AgYoung.IsChecked == true,
                AgriPriorExempt = ag ? P(AgPrior.Text) : 0m, AgriPriorStremmata = ag ? (double)P(AgPriorStr.Text) : 0
            } : null;
            var x = new DonationCalculator(rules).Calculate(Dt.SelectedDate ?? DateTime.Today, Category(), asset, v, P(Prior.Text), home, Par.IsChecked == true, ParDec.IsChecked == true, (string?)Rel.SelectedValue ?? "");
            var sb = new StringBuilder($"Αξία {v:N2}€\nΑπαλλαγή πρώτης κατοικίας {x.FirstHomeExempt:N2}€\nΦορολογητέα βάση {x.TaxableBase:N2}€\nΦΟΡΟΣ {x.Tax:N2}€\n\n");
            foreach (var n in x.Notes) sb.AppendLine("⚠ " + n); Out.Text = sb.ToString();
        }
        catch (Exception ex) { Out.Text = "Σφάλμα: " + ex.Message; }
    }
}
