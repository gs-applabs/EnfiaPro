using EnfiaPro.Models;
using EnfiaPro.Services;

namespace EnfiaPro.Tests;

public class ReportPresentationTests
{
    [Fact]
    public void AnnualComparisonLabelsScenarioAndEscapesUserText()
    {
        var property = new PropertyItem { Description = "<test>", Area = 100, ZonePrice = 2000, BuildYear = 2000, ObjectiveValue = 200000, OwnershipPct = 100 };
        var report = ReportService.Build(T.Rules(), new[] { property }, "<owner>", "", 2026, null);
        Assert.Contains("&lt;owner&gt;", report);
        Assert.Contains("&lt;test&gt;", report);
        Assert.DoesNotContain("<owner>", report);
        Assert.Contains("δεν είναι ιστορικό πραγματικών δηλώσεων", report);
        for (int year = 2014; year <= 2026; year++)
            Assert.Contains($"<tr><td>{year}</td>", report);
    }
}
