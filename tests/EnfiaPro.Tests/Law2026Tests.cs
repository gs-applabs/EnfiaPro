using EnfiaPro.Services;

namespace EnfiaPro.Tests;

/// ΦΕΚ Α΄184/2026 και Α΄188/2026.
public class Law2026Tests
{
    static Rules R() => RulesRepository.Load();

    [Theory]
    [InlineData("2027-06-30", true, 3000)]
    [InlineData("2027-07-01", true, 15000)]
    [InlineData("2027-07-01", false, 3000)]
    public void NonEuHomeBuyerPays15PercentFromJuly2027(string date, bool nonEu, int fma)
    {
        var x = new TransactionTaxService(R()).Calculate(TxKind.Sale, 100000m, 90000m, date: DateTime.Parse(date), nonEuBuyer: nonEu);
        Assert.Equal((decimal)fma, x.Fma);
        Assert.Equal(Money.R(fma * 0.03m), x.Municipal);
    }

    [Fact]
    public void NonEuRateDoesNotApplyToAuctions() =>
        Assert.Equal(3000m, new TransactionTaxService(R()).Calculate(TxKind.Auction, 100000m, 0m, date: new DateTime(2028, 1, 1), nonEuBuyer: true).Fma);

    [Fact]
    public void RulesCarryTheNewDatesAndThresholds()
    {
        var r = R();
        Assert.Equal("2027-12-31", r.Vat.Suspension.To);
        Assert.Equal(2000, r.SmallVillage.MaxPopulationFromExemption);
        Assert.Equal(2200, r.SmallVillage.BorderMaxPopulationFromExemption);
        Assert.True(r.Crypto.Applies(new DateTime(2027, 1, 1)));
        Assert.False(r.Crypto.Applies(new DateTime(2026, 12, 31)));
    }
}
