using EnfiaPro.Models;
using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

/// 2.9.9: οι εποχές κανόνων καλύπτουν ολόκληρη την τελευταία ημέρα (ακόμη κι αν η ημερομηνία έχει ώρα)·
/// τα έτη αδιάλειπτης αγροτικής χρήσης είναι δεδομένο του rules.json και όχι σταθερά στον κώδικα.
public class Release299Tests
{
    [Fact]
    public void Era_LastDay_IsCoveredEvenWithATimeOfDay()
    {
        var r = T.Rules();
        foreach (var rg in r.InheritanceTax.Regimes)
        {
            var to = DateTime.Parse(rg.To, System.Globalization.CultureInfo.InvariantCulture);
            Assert.True(rg.Covers(to), $"{rg.From}…{rg.To}: η τελευταία ημέρα πρέπει να καλύπτεται");
            Assert.True(rg.Covers(to.AddHours(15).AddMinutes(30)), $"{rg.From}…{rg.To}: η τελευταία ημέρα με ώρα πρέπει να καλύπτεται");
        }
    }

    [Fact]
    public void Agri_UseYears_ComeFromRules_AndMatchTheFormerHardCodedValues()
    {
        var r = T.Rules();
        Assert.NotEmpty(r.AgriInheritance.Eras);
        foreach (var e in r.AgriInheritance.Eras)
        {
            var from = DateTime.Parse(e.From, System.Globalization.CultureInfo.InvariantCulture);
            Assert.Equal(from < new DateTime(1992, 1, 1) ? 12 : 15, e.UseYears);
        }
    }

    [Fact]
    public void Agri_Warning_ShowsTheYearsFromTheRule()
    {
        var h = new Heir { Name = "Τ", Relation = "child", SharePct = 100, AgriValue = 20000m, AgriStremmata = 30, Farmer = true, DeceasedFarmer = true };
        var r = new InheritanceCalculator(T.Rules()).Calculate(new DateTime(1999, 6, 1, 18, 0, 0), Array.Empty<PropertyItem>(), 0m, 100000m, 0m, new[] { h });
        Assert.Contains(r.Warnings, x => x.Contains("15 ετών"));
    }
}
