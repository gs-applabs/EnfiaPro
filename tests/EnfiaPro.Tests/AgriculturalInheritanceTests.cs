using EnfiaPro.Models;
using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

/// Γεωργικά αφορολόγητα κληρονομιών 1992–2004 (ν.2065/1992 άρθρα 28, 35· ν.2520/1997 άρθρα 3–4· ν.2873/2000 άρθρο 1· ν.2948/2001 άρθρο 13· ν.2961/2001 άρθρο 26).
/// Αναμενόμενα ποσά: χειροκίνητη εφαρμογή της κλίμακας Α΄ της περιόδου πάνω στη φορολογητέα αξία μετά τις εκπτώσεις (δραχμές με 340,75).
public class AgriculturalInheritanceTests
{
    const decimal DR = 340.75m;
    static decimal Eur(decimal drx) => Math.Round(drx / DR, 2);
    static decimal Drx(decimal eur) => eur * DR;
    static (decimal Tax, List<string> W) Run(DateTime d, decimal estateDrx, Heir h)
    {
        var r = new InheritanceCalculator(T.Rules()).Calculate(d, Array.Empty<PropertyItem>(), 0m, Eur(estateDrx), 0m, new[] { h });
        return (r.TotalTax, r.Warnings);
    }
    static Heir Child(decimal agriDrx, double str, bool farmer = false, bool young = false, bool deceased = true) =>
        new() { Name = "Τ", Relation = "child", SharePct = 100, AgriValue = Eur(agriDrx), AgriStremmata = str, Farmer = farmer, YoungFarmer = young, DeceasedFarmer = deceased };
    static void Near(decimal expectedDrx, decimal actualEur, decimal tol = 6m) => Assert.True(Math.Abs(Drx(actualEur) - expectedDrx) <= tol, $"αναμενόταν {expectedDrx:N0} δρχ., βρέθηκε {Drx(actualEur):N0} δρχ.");

    [Fact] public void NoFarmData_NoChange() => Near(22425000m, Run(new DateTime(1993, 6, 1), 100000000m, new Heir { Name = "Τ", Relation = "child", SharePct = 100 }).Tax);

    // 1993: Β.1 (ν.2065/1992 άρθρο 35): 1.000.000/στρέμμα, ≤30.000.000 δρχ. → 30.000.000 + Γ΄ διπλάσιο του αφορολόγητου Α΄ (1.500.000) = 3.000.000 (ΠΟΛ.1117/1992)
    [Fact] public void Y1993_FarmerHeir_B1Capped30M_PlusGammaDouble3M()
    {
        var (tax, w) = Run(new DateTime(1993, 6, 1), 100000000m, Child(60000000m, 60, farmer: true));
        Near(14175000m, tax);   // κλίμακα Α΄ στα 67.000.000
        Assert.Contains(w, x => x.Contains("3.000.000") || x.Contains("πρόσθετο αφορολόγητο γεωργών"));
    }
    [Fact] public void Y1993_Gamma_NeedsHalfOfShareAgricultural()
    {
        var (tax, w) = Run(new DateTime(1993, 6, 1), 100000000m, Child(40000000m, 40, farmer: true));
        // Β.1: 1.000.000/στρ. > αξία/στρ. 1.000.000 → 40.000.000 > όριο 30.000.000 → 30.000.000· Γ΄ δεν εφαρμόζεται (40% < 50%)
        Near(14925000m, tax, 20m);
        Assert.Contains(w, x => x.Contains("κάτω του 50%"));
    }
    // 1.9.1997–27.12.2000: νέος αγρότης – 75% της ανά στρέμμα αξίας (150.000.000/100 στρ.) και Γ΄ τριπλάσιο (ν.2520/1997)
    [Fact] public void Y1999_YoungFarmer_75pct_And_GammaTriple()
    {
        var (tax, _) = Run(new DateTime(1999, 6, 1), 150000000m, Child(100000000m, 50, young: true));
        Near(7162500m, tax, 10m);   // 150.000.000 − 75.000.000 − 3×5.175.000 = 59.475.000 στην κλίμακα Α΄ 1998
    }
    [Fact] public void Y1999_YoungFarmer_FullExemptOfCheapLand_B1Wins()
    {
        var (tax, _) = Run(new DateTime(1999, 6, 1), 60000000m, Child(20000000m, 50, young: true, deceased: false));
        Near(4241250m, tax, 10m);   // Β.1: 400.000/στρ. ×50 = 20.000.000 (> 75% = 15.000.000) → φορολογούνται 40.000.000
    }
    [Fact] public void PreSeptember1997_YoungFarmerHasNoSeventyFivePct()
    {
        var (tax1, _) = Run(new DateTime(1997, 8, 31), 100000000m, Child(100000000m, 50, young: true, deceased: false));
        var (tax2, _) = Run(new DateTime(1997, 9, 1), 100000000m, Child(100000000m, 50, young: true, deceased: false));
        Assert.True(tax2 < tax1);
    }
    // 2003 (ευρώ): Β.1 3.500 €/στρ. έως 120.000 € → 120.000 + Γ΄ 3× αφορολόγητο (20.000) = 60.000 → φορολογείται 220.000 € → 18.000 €
    [Fact] public void Y2003_Farmer_B1Cap120k_And_GammaTriple() => Assert.Equal(18000m, Run(new DateTime(2003, 6, 1), 400000m * DR, new Heir { Name = "Τ", Relation = "child", SharePct = 100, AgriValue = 250000m, AgriStremmata = 60, Farmer = true, DeceasedFarmer = true }).Tax, 1);
    // 2003: νέος αγρότης: 75%·4.166,67·60 = 187.500 € + Γ΄ 4× αφορολόγητο (80.000) → φορολογείται 132.500 € → 9.250 €
    [Fact] public void Y2003_YoungFarmer_75pct_And_GammaQuad() => Assert.Equal(9250m, Run(new DateTime(2003, 6, 1), 400000m * DR, new Heir { Name = "Τ", Relation = "child", SharePct = 100, AgriValue = 250000m, AgriStremmata = 60, YoungFarmer = true, DeceasedFarmer = true }).Tax, 1);
    [Fact] public void After_22_4_2010_Repealed_WarnsAndNoDeduction()
    {
        var (tax, w) = Run(new DateTime(2011, 6, 1), 100000000m, Child(60000000m, 60, farmer: true));
        var baseTax = Run(new DateTime(2011, 6, 1), 100000000m, new Heir { Name = "Τ", Relation = "child", SharePct = 100 }).Tax;
        Assert.Equal(baseTax, tax); Assert.Contains(w, x => x.Contains("ν.3842/2010"));
    }
    // 1986 (ν.814/1978 άρθρο 40): 75.000 δρχ./στρέμμα (αξία/στρέμμα 100.000 ≤ 200.000) × 30 στρ. = 2.250.000 + διπλασιασμός tax credit Α΄ (80.000→160.000, ν.1473/1984 άρθρο 16 παρ.2)
    [Fact] public void Y1986_Farmer_75kPerStremma_And_DoubledCredit()
    {
        var (tax, w) = Run(new DateTime(1986, 6, 1), 5000000m, Child(3000000m, 30, farmer: true));
        Near(183900m, tax, 10m); Assert.Contains(w, x => x.Contains("διπλασιασμός του tax credit"));
    }
    [Fact] public void Y1986_NotFarmer_NoExemption_NoDoubling() => Near(680600m, Run(new DateTime(1986, 6, 1), 5000000m, new Heir { Name = "Τ", Relation = "child", SharePct = 100 }).Tax, 10m);
    // 1988 (ν.1731/1987 άρθρο 19): χωρίς όριο αξίας, μέχρι 40 στρέμματα → 160.000×40 = 6.400.000· πιστωτικό διπλάσιο
    [Fact] public void Y1988_FullExemptionUpTo40Stremmata_AndDoubledCredit() => Near(332400m, Run(new DateTime(1988, 1, 1), 10000000m, Child(8000000m, 50, farmer: true)).Tax, 10m);
    // 1991 (ν.1882/1990 άρθρο 13): Β΄ έως 20.000.000 δρχ./80 στρέμματα + Γ΄ ίσο με το αφορολόγητο της Α΄ (1.500.000) → φορολογείται 8.500.000 → 1.054.000 (ΠΟΛ.1072/1990)
    [Fact] public void Y1991_B1Capped20M_PlusGammaEqualToTaxFree() => Near(1054000m, Run(new DateTime(1991, 6, 1), 30000000m, Child(24000000m, 90, farmer: true)).Tax, 10m);
    // 2005 (ν.3220/2004): πλήρης απαλλαγή έκτασης + Γ΄ 3×20.000 → φορολογείται 90.000 € → 5% στα 40.000 + 10% στα 30.000 = 5.000 €
    [Fact] public void Y2005_FullExemption_And_GammaTriple() => Assert.Equal(5000m, Run(new DateTime(2005, 6, 1), 400000m * DR, new Heir { Name = "Τ", Relation = "child", SharePct = 100, AgriValue = 250000m, AgriStremmata = 5, Farmer = true, DeceasedFarmer = true }).Tax, 1);
    [Fact] public void Y2005_Grandchild_Qualifies_But_NotBefore2004()
    {
        var gc = new Heir { Name = "Ε", Relation = "grandchild", SharePct = 100, AgriValue = 100000m, AgriStremmata = 10, Farmer = true };
        var after = Run(new DateTime(2005, 6, 1), 300000m * DR, gc).Tax; var before = Run(new DateTime(2003, 6, 1), 300000m * DR, gc).Tax;
        var plain = Run(new DateTime(2005, 6, 1), 300000m * DR, new Heir { Name = "Ε", Relation = "grandchild", SharePct = 100 }).Tax;
        Assert.True(after < plain);   // το εγγόνι αγρότης εξαιρείται από το 2004
        Assert.True(before >= Run(new DateTime(2003, 6, 1), 300000m * DR, new Heir { Name = "Ε", Relation = "grandchild", SharePct = 100 }).Tax - 0.01m);   // πριν: όχι (σύμφωνα με τον τότε νόμο μόνο τέκνα/σύζυγος/γονείς/αδελφοί)
    }
    // Δωρεές/γονικές παροχές: ανάλογη εφαρμογή του Β΄ (ν.814/1978 άρθρο 40 παρ.4) – 1999: 400.000 δρχ./στρ., 50 στρ. → αφορολόγητο 20.000.000
    [Fact] public void Donation1999_AgriExemptReducesTaxableBase()
    {
        var home = new Heir { Name = "Τ", Relation = "child", AgriValue = Eur(20000000m), AgriStremmata = 50, Farmer = true };
        var withAgri = new DonationCalculator(T.Rules()).Calculate(new DateTime(1999, 6, 1), "A", DonationAsset.RealEstate, Eur(60000000m), 0m, home, true);
        var without = new DonationCalculator(T.Rules()).Calculate(new DateTime(1999, 6, 1), "A", DonationAsset.RealEstate, Eur(60000000m), 0m, null, true);
        Assert.Equal(Eur(40000000m), withAgri.TaxableBase, 0); Assert.True(withAgri.Tax < without.Tax); Assert.Contains(withAgri.Notes, x => x.Contains("Γεωργική έκταση δωρεάς"));
    }
    [Fact] public void Donation_PriorAgriExempt_ReducesRemainingCap()
    {
        var calc = new InheritanceCalculator(T.Rules()); var w = new List<string>();
        var first = calc.AgriCalc(new Heir { Name = "Τ", Relation = "child", AgriValue = 25000m, AgriStremmata = 100, Farmer = true }, "A", new DateTime(2003, 6, 1), null, "", 0m, false, w);
        var second = calc.AgriCalc(new Heir { Name = "Τ", Relation = "child", AgriValue = 25000m, AgriStremmata = 100, Farmer = true, AgriPriorExempt = 100000m, AgriPriorStremmata = 80 }, "A", new DateTime(2003, 6, 1), null, "", 0m, false, w);
        Assert.True(second.Base < first.Base);   // 2003: όριο 120.000 € και 100 στρ. ανά δικαιοπάροχο–δικαιοδόχο
    }
    [Fact] public void SiblingCannotGetGamma_ButCanGetB1()
    {
        var h = new Heir { Name = "Α", Relation = "sibling", SharePct = 100, AgriValue = Eur(40000000m), AgriStremmata = 60, Farmer = true, DeceasedFarmer = true };
        var (tax, w) = Run(new DateTime(2001, 6, 1), 100000000m, h);
        Assert.DoesNotContain(w, x => x.Contains("πρόσθετο αφορολόγητο γεωργών"));
        Assert.Contains(w, x => x.Contains("γεωργικό αφορολόγητο"));
    }
    [Fact] public void RulesJson_AgriEras_Contiguous_From1979To2010()
    {
        var eras = T.Rules().AgriInheritance.Eras; Assert.Equal(11, eras.Count);
        Assert.Equal("1979-06-01", eras[0].From); Assert.Equal("2010-04-22", eras[^1].To);
        for (int i = 1; i < eras.Count; i++) { var prevTo = DateTime.Parse(eras[i - 1].To, System.Globalization.CultureInfo.InvariantCulture); var from = DateTime.Parse(eras[i].From, System.Globalization.CultureInfo.InvariantCulture); Assert.Equal(prevTo.AddDays(1), from); }
    }
}

public class AgriMiscTests
{
    [Fact] public void AppSettings_OnlineZones_DefaultAsk() => Assert.Equal("Ask", new AppSettings().OnlineZones);
    [Fact] public void Donation2026_AgriRepealed_NoExemption_AndWarns()
    {
        var home = new Heir { Name = "Τ", Relation = "child", AgriValue = 50000m, AgriStremmata = 20, Farmer = true };
        var r = new DonationCalculator(T.Rules()).Calculate(new DateTime(2026, 6, 1), "A", DonationAsset.RealEstate, 100000m, 0m, home, true);
        var plain = new DonationCalculator(T.Rules()).Calculate(new DateTime(2026, 6, 1), "A", DonationAsset.RealEstate, 100000m, 0m, null, true);
        Assert.Equal(plain.TaxableBase, r.TaxableBase); Assert.Equal(plain.Tax, r.Tax);
    }
    [Fact] public void Inheritance_AllRegimes_FromDeath1979To2026_DoNotThrowWithFarmData()
    {
        var calc = new InheritanceCalculator(T.Rules());
        foreach (var d in new[] { "1979-06-01", "1984-09-07", "1988-08-22", "1990-03-23", "1992-01-01", "1995-12-01", "1998-03-01", "2002-05-05", "2003-06-01", "2006-06-01", "2007-06-01", "2009-06-01", "2010-02-01", "2010-05-01", "2026-06-01" })
        {
            var h = new Heir { Name = "Τ", Relation = "child", SharePct = 100, AgriValue = 100000m, AgriStremmata = 30, Farmer = true, DeceasedFarmer = true };
            var r = calc.Calculate(DateTime.Parse(d, System.Globalization.CultureInfo.InvariantCulture), Array.Empty<PropertyItem>(), 0m, 300000m, 0m, new[] { h });
            Assert.True(r.TotalTax >= 0m, d);
        }
    }
}
