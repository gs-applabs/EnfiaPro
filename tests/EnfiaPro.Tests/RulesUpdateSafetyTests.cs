using EnfiaPro.Services;
using Xunit;

namespace EnfiaPro.Tests;

/// <summary>Η αυτόματη ενημέρωση κανόνων αλλάζει φορολογικά αποτελέσματα: δέχεται μόνο https:// διευθύνσεις.</summary>
public class RulesUpdateSafetyTests
{
    [Theory]
    [InlineData("https://example.org/manifest.json", true)]
    [InlineData("HTTPS://example.org/manifest.json", true)]
    [InlineData("http://example.org/manifest.json", false)]
    [InlineData("file:///C:/rules.json", false)]
    [InlineData("ftp://example.org/rules.json", false)]
    [InlineData("//example.org/rules.json", false)]
    [InlineData("rules.json", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsHttpsUrl_AcceptsOnlyAbsoluteHttps(string? url, bool expected)
    {
        Assert.Equal(expected, RulesRepository.IsHttpsUrl(url));
    }
}
