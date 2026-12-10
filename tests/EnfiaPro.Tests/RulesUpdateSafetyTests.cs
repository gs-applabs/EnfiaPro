using EnfiaPro.Services;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using Xunit;

namespace EnfiaPro.Tests;

/// Η αυτόματη ενημέρωση κανόνων αλλάζει φορολογικά αποτελέσματα: δέχεται μόνο https:// διευθύνσεις.
public class RulesUpdateSafetyTests
{
    [Theory]
    [InlineData("https://example.org/manifest.json", true)]
    [InlineData("HTTPS://example.org/manifest.json", true)]
    [InlineData("https://user:password@example.org/manifest.json", false)]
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

    sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(respond(request));
    }

    sealed class UnknownLengthStream(byte[] bytes) : MemoryStream(bytes)
    {
        public override bool CanSeek => false;
        public override long Length => throw new NotSupportedException();
    }

    [Fact]
    public async Task BoundedDownload_RejectsChunkedOversizeAndRedirect()
    {
        using var oversized = new HttpClient(new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StreamContent(new UnknownLengthStream(new byte[65]))
        }));
        await Assert.ThrowsAsync<IOException>(() => RulesRepository.ReadBoundedAsync(oversized, "https://example.org/m", 64, CancellationToken.None));
        using var redirect = new HttpClient(new FakeHandler(_ =>
        {
            var r = new HttpResponseMessage(HttpStatusCode.Redirect);
            r.Headers.Location = new Uri("http://example.org/unsafe");
            return r;
        }));
        await Assert.ThrowsAsync<HttpRequestException>(() => RulesRepository.ReadBoundedAsync(redirect, "https://example.org/m", 64, CancellationToken.None));
    }

    [Fact]
    public async Task Update_RejectsMalformedManifestAndCorruptHashWithoutReplacingFile()
    {
        var old = RulesRepository.UserFileOverride;
        var folder = Path.Combine(Path.GetTempPath(), "enfia-rules-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var target = Path.Combine(folder, "rules.json");
        RulesRepository.UserFileOverride = target;
        var original = JsonSerializer.SerializeToUtf8Bytes(T.Rules());
        File.WriteAllBytes(target, original);
        try
        {
            using var malformed = new HttpClient(new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            { Content = new StringContent("{\"version\":42}") }));
            Assert.Contains("Δεν έγινε", await RulesRepository.TryUpdateAsync("https://example.org/m", T.Rules(), malformed));
            var payload = JsonSerializer.SerializeToUtf8Bytes(new Rules { Version = "9999.1" });
            string manifest = JsonSerializer.Serialize(new { version = "9999.1", url = "https://example.org/r", sha256 = new string('0', 64) });
            using var corrupt = new HttpClient(new FakeHandler(req => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = req.RequestUri!.AbsolutePath == "/m" ? new StringContent(manifest) : new ByteArrayContent(payload)
            }));
            Assert.Contains("SHA256", await RulesRepository.TryUpdateAsync("https://example.org/m", T.Rules(), corrupt));
            Assert.Equal(original, File.ReadAllBytes(target));
            Assert.Single(Directory.GetFiles(folder));
        }
        finally { RulesRepository.UserFileOverride = old; Directory.Delete(folder, true); }
    }
}
