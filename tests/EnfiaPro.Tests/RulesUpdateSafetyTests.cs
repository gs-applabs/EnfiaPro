using EnfiaPro.Services;
using Xunit;

namespace EnfiaPro.Tests;

/// Η αυτόματη ενημέρωση κανόνων αλλάζει φορολογικά αποτελέσματα: δέχεται μόνο https:// διευθύνσεις.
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
    public void IsHttpsUrl_AcceptsOnlyAbsoluteHttps(string? url, bool expected) => Assert.Equal(expected, RulesRepository.IsHttpsUrl(url));

    [Fact] public async Task TryUpdate_HttpManifest_IsRefusedWithoutNetwork()
    {
        var msg = await RulesRepository.TryUpdateAsync("http://127.0.0.1:1/m.json", T.Rules());
        Assert.Contains("https", msg); Assert.Contains("Δεν έγινε", msg);
    }
    [Fact] public void MaxRulesBytes_Is10MB() => Assert.Equal(10 * 1024 * 1024, RulesRepository.MaxRulesBytes);
}
