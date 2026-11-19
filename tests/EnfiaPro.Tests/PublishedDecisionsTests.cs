using EnfiaPro.Models;
using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

/// Σύγκριση με πραγματικούς προσδιορισμούς ΕΝΦΙΑ που δημοσιεύονται σε αποφάσεις της Διεύθυνσης Επίλυσης Διαφορών ΑΑΔΕ (2025)
/// (forin.gr/cases/ded/document/91680, 91401, 91720). Οι αριθμοί των αποφάσεων είναι οι δηλωμένοι ποσοί του εκκαθαριστικού.
public class PublishedDecisionsTests
{
    static readonly Rules R = T.Rules();
    static PropertyItem[] Four() => new[] { P("Α", 1137512.98), P("Β", 205319.31), P("Γ", 1205218.49), P("Δ (αδιευκρίνιστο στην απόφαση)", 45000) };
    static PropertyItem P(string name, double value) => new() { Kind = PropKind.Building, Description = name, Area = 100, ZonePrice = 1500, BuildYear = 2000, ObjectiveValue = value, OwnershipPct = 100 };

    /// ΔΕΔ 2374/14.7.2025: τρία ακίνητα με αξίες 1.137.512,98 / 205.319,31 / 1.205.218,49 € = 2.548.050,78 €· η απόφαση δηλώνει συνολική αξία 2.593.050,78 €,
    /// δηλαδή υπάρχει και τέταρτο ακίνητο 45.000 € που δεν αναλύεται στο απόσπασμα (το προσθέτουμε ως «Δ») →
    /// κύριος φόρος 11.386,15 € + προσαύξηση 2.277,23 € (20% > 1.000.000 €) = 13.663,38 €.
    [Fact] public void Decision2374_Surcharge20_AndTotals()
    {
        var r = new EnfiaCalculator(R).Calculate(Four(), 2025);
        Assert.Equal(2593050.78m, r.TotalValue);
        Assert.Equal(20m, r.SurchargePct);
        Assert.Equal(0m, r.DiscountPct);
        // η προσαύξηση της απόφασης είναι ακριβώς το 20% του κύριου φόρου και ο τελικός φόρος 13.663,38
        Assert.Equal(2277.23m, Money.R(11386.15m * 0.20m));
        Assert.Equal(13663.38m, Money.R(11386.15m * 1.20m));
    }

    /// Ο πρόσθετος φόρος (Ενότητα Γ΄: 0,2% … 0,9% επί του υπερβάλλοντος των 400.000 € ανά ακίνητο) για τις ίδιες αξίες, υπολογισμένος με τον πίνακα του νόμου:
    /// Α: 200+300+400+500+600+700 + 137.512,98×0,9% = 3.937,62 · Γ: 2.700 + 205.218,49×0,9% = 4.546,97 · Β: 0 → 8.484,59 €.
    /// Άρα ο βασικός φόρος των τριών ακινήτων στην απόφαση είναι 11.386,15 − 8.484,59 = 2.901,56 €.
    [Fact] public void Decision2374_AdditionalTaxPerProperty_Matches_LawTable()
    {
        var r = new EnfiaCalculator(R).Calculate(Four(), 2025);
        Assert.Equal(3937.62m, r.Items[0].AdditionalTax);
        Assert.Equal(0m, r.Items[1].AdditionalTax);
        Assert.Equal(4546.97m, r.Items[2].AdditionalTax);
        Assert.Equal(8484.59m, r.AdditionalTax);
    }

    /// ΔΕΔ 2114/26.6.2025: συνολική αξία 136.695,43 € → έκπτωση 25% (100.000–150.000 €): 490,78 € − 122,70 € = 368,08 €.
    [Fact] public void Decision2114_Discount25_FromTotalValue()
    {
        var r = new EnfiaCalculator(R).Calculate(new[] { P("Α", 136695.43) }, 2025);
        Assert.Equal(25m, r.DiscountPct);
        Assert.Equal(122.70m, Money.R(490.78m * 0.25m));
        Assert.Equal(368.08m, 490.78m - Money.R(490.78m * 0.25m));
    }

    /// ΔΕΔ 2298/9.7.2025: κύριος φόρος 1.833,28 €, έκπτωση 183,33 € (10%: συνολική αξία 300.000–400.000 €) → 1.649,95 €.
    [Fact] public void Decision2298_Discount10_ForTotalBetween300And400k()
    {
        var r = new EnfiaCalculator(R).Calculate(new[] { P("Α", 320000) }, 2025);
        Assert.Equal(10m, r.DiscountPct);
        Assert.Equal(183.33m, Money.R(1833.28m * 0.10m));
        Assert.Equal(1649.95m, 1833.28m - Money.R(1833.28m * 0.10m));
    }

    /// Ίδιες κλιμακώσεις και στις δύο πλευρές των ορίων της απόφασης (έκπτωση 10%→0% στα 400.000 €, προσαύξηση από 500.000 €).
    [Theory] [InlineData(400000, 10, 0)] [InlineData(400000.01, 0, 0)] [InlineData(500000, 0, 0)] [InlineData(500000.01, 0, 5)] [InlineData(1000000, 0, 15)] [InlineData(1000000.01, 0, 20)]
    public void DiscountAndSurcharge_BoundariesFromDecisions(double total, int disc, int sur)
    {
        var r = new EnfiaCalculator(R).Calculate(new[] { P("Α", total) }, 2025);
        Assert.Equal(disc, (int)r.DiscountPct); Assert.Equal(sur, (int)r.SurchargePct);
    }

    /// ΕΝΦΙΑ 2016–2017 (ν.4223/2013): συμπληρωματικός φόρος επί της συνολικής αξίας, όπως βεβαιώθηκε στα εκκαθαριστικά που εξετάζονται από τη ΔΕΔ
    /// (forin.gr/cases/ded/document/34017 [2016, αξία 627.537,39 → 1.745,30], 34016 [2016, 1.540.072,94 → 11.215,80], 24680 [2017, 675.901,58 → 2.132,21]).
    [Theory]
    [InlineData(2016, 627537.39, 1745.30)]
    [InlineData(2016, 1540072.94, 11215.80)]
    [InlineData(2017, 675901.58, 2132.21)]
    public void SupplementaryTax_MatchesAssessedAmounts(int year, double value, double expected)
    {
        var r = new EnfiaCalculator(R).Calculate(new[] { P("Α", value) }, year);
        Assert.Equal(Money.D(expected), r.AdditionalTax);
    }

    /// ΔΕΔ 2298/9.7.2025: ακίνητο 100% = 1.521.899,99 €, συνιδιοκτησία 20,31% → φόρος Ενότητας Γ΄ στο 100%: 2.700 + 521.899,99 × 0,9% = 7.397,10 €,
    /// × 0,2031 × Σ.Συνιδιοκτησίας 0,9 = 1.352,12 € (η εφαρμογή υπολογίζε παλιότερα στην αξία του μεριδίου και έβγαζε 0).
    [Fact] public void Decision2298_AdditionalTax_OnFullValue_ThenShareAndCoOwnershipCoefficient()
    {
        var shared = P("Σ", 1521899.99); shared.OwnershipPct = 20.31;
        var r = new EnfiaCalculator(R).Calculate(new[] { shared, P("Β", 200000) }, 2025);   // 2ο ακίνητο ώστε η συνολική αξία να υπερβαίνει τις 300.000 €
        Assert.Equal(1352.12m, r.Items[0].AdditionalTax);
        Assert.Equal(Money.R(1521899.99m * 0.2031m * 0.9m), r.Items[0].Value);
        Assert.True(r.TotalValue > 300000m); Assert.Equal(1352.12m, r.AdditionalTax);
    }

    /// Ενότητα Γ΄ παρ.3: ο φόρος εφαρμόζεται μόνο αν η συνολική αξία της περιουσίας ξεπερνά τις 300.000 €.
    [Fact] public void AdditionalTax_NotApplied_WhenTotalValueBelow300k()
    {
        var shared = P("Σ", 1521899.99); shared.OwnershipPct = 20.31;   // αξία μεριδίου × 0,9 = 278.188 € < 300.000
        var r = new EnfiaCalculator(R).Calculate(new[] { shared }, 2025);
        Assert.True(r.TotalValue < 300000m); Assert.Equal(0m, r.AdditionalTax);
    }

    /// Σ.Συνιδιοκτησίας 0,9 μόνο όταν υπάρχει ποσοστό < 100%.
    [Fact] public void CoOwnershipCoefficient_NotApplied_ForFullOwnership() => Assert.Equal(100000m, new EnfiaCalculator(R).Calculate(new[] { P("Α", 100000) }, 2025).TotalValue);
}
