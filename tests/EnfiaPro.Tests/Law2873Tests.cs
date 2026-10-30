using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

/// ΦΜΑ πρώτη κατοικία 1995–2001 – τρεις διαδοχικές ρυθμίσεις του ν.1078/1980 άρθρο 1 παρ.2:
///  • ν.2362/1995 (από 9.11.1995): 15.000.000 / 24.000.000 + 5.000.000 ανά τέκνο· οικόπεδο 7.000.000 / 13.000.000 + 1.700.000
///  • ΑΥΟ ΥΠΟΙΚ 1135844/782/Β0013/31.12.1997 (ΠΟΛ.1342/1997, επιβεβαίωση ΠΟΛ.1020/1998), από 1.1.1998: 17.250.000 / 27.600.000 + 5.750.000 ανά τέκνο· οικόπεδο 8.050.000 / 14.950.000 + 1.955.000
///  • ν.2873/2000 άρθρο 2 (ΦΕΚ Α΄285/28.12.2000): ίδια βάση, αλλά 10.000.000 (κατοικία) και 3.000.000 (οικόπεδο) για το 3ο τέκνο και επόμενα· έως 8.3.2001 (ν.2892/2001).
public class Law2873Tests
{
    const decimal DR = 340.75m;
    static decimal Eur(decimal drx) => Math.Round(drx / DR, 2);
    static TransactionTaxService S() => new(T.Rules());
    static decimal Cap(DateTime d, FamilyStatus st, int kids, bool plot = false) => S().FirstHome(new FirstHomeInput(st, kids, false, plot), 1m, d).Cap;
    static void Near(decimal expected, decimal actual) => Assert.InRange(Math.Abs(actual - expected), 0m, 0.05m);

    [Fact] public void Dec31_1997_Still1995Amounts_24M() => Assert.Equal(Eur(24000000m), Cap(new DateTime(1997, 12, 31), FamilyStatus.Married, 0));
    [Fact] public void Jan1_1998_NewAmounts_27_6M() => Assert.Equal(Eur(27600000m), Cap(new DateTime(1998, 1, 1), FamilyStatus.Married, 0));
    [Fact] public void Year1999_Single_17_25M() => Assert.Equal(Eur(17250000m), Cap(new DateTime(1999, 6, 1), FamilyStatus.Single, 0));
    [Fact] public void Year1999_Married_3Kids_Each5_75M() => Near(Eur(27600000m + 3 * 5750000m), Cap(new DateTime(1999, 6, 1), FamilyStatus.Married, 3));
    [Fact] public void Year1999_Plot_Single_8_05M_Married_14_95M_PlusKids() { Assert.Equal(Eur(8050000m), Cap(new DateTime(1999, 6, 1), FamilyStatus.Single, 0, plot: true)); Near(Eur(14950000m + 3 * 1955000m), Cap(new DateTime(1999, 6, 1), FamilyStatus.Married, 3, plot: true)); }
    [Fact] public void Dec27_2000_Third_Child_Still5_75M() => Near(Eur(27600000m + 3 * 5750000m), Cap(new DateTime(2000, 12, 27), FamilyStatus.Married, 3));
    [Fact] public void Dec28_2000_Third_Child_10M() => Near(Eur(27600000m + 2 * 5750000m + 10000000m), Cap(new DateTime(2000, 12, 28), FamilyStatus.Married, 3));
    [Fact] public void Jan2001_Plot_Married_3Kids_ThirdChild3M() => Near(Eur(14950000m + 2 * 1955000m + 3000000m), Cap(new DateTime(2001, 1, 15), FamilyStatus.Married, 3, plot: true));
    [Fact] public void Mar8_2001_StillLaw2873_Mar9_Law2892_Higher() => Assert.True(Cap(new DateTime(2001, 3, 9), FamilyStatus.Married, 0) > Cap(new DateTime(2001, 3, 8), FamilyStatus.Married, 0));
    [Fact] public void Adjustment1998_Is_Exactly_Plus15Percent_Of_1995()
    {
        foreach (var st in new[] { FamilyStatus.Single, FamilyStatus.Married })
            Assert.InRange(Cap(new DateTime(1998, 1, 2), st, 0) / Cap(new DateTime(1997, 6, 1), st, 0), 1.1499m, 1.1501m);
        Assert.InRange(Cap(new DateTime(1998, 1, 2), FamilyStatus.Single, 0, plot: true) / Cap(new DateTime(1997, 6, 1), FamilyStatus.Single, 0, plot: true), 1.1499m, 1.1501m);
    }
}
