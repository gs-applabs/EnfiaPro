using System.Net.Http;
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
    [InlineData("https://user:password@example.org/manifest.json", false)]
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
    private sealed class ReplyHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : System.Net.Http.HttpMessageHandler
    {
        protected override Task<System.Net.Http.HttpResponseMessage> SendAsync(System.Net.Http.HttpRequestMessage request, CancellationToken ct) => Task.FromResult(respond(request));
    }

    [Theory]
    [InlineData("redirect")]
    [InlineData("oversize")]
    [InlineData("digest")]
    public async Task UnsafeUpdatePreservesExistingRules(string mode)
    {
        var dir = System.IO.Directory.CreateTempSubdirectory();
        var dest = System.IO.Path.Combine(dir.FullName, "rules.json");
        try
        {
            System.IO.File.WriteAllText(dest,"existing");
            int calls=0;
            using var http=new System.Net.Http.HttpClient(new ReplyHandler(_=>{
                calls++;
                if(mode=="redirect")return new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.Redirect);
                var content=calls==1
                    ? new System.Net.Http.StringContent(mode=="oversize"?new string('x',RulesRepository.MaxManifestBytes+1):System.Text.Json.JsonSerializer.Serialize(new {version="zzzz",url="https://example.org/rules.json",sha256=new string('0',64)}))
                    : new System.Net.Http.StringContent("{}");
                return new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK){Content=content};
            }));
            var msg=await RulesRepository.TryUpdateCoreAsync("https://example.org/manifest.json",T.Rules(),http,dest);
            Assert.Contains("Δεν έγινε",msg);
            Assert.Equal("existing",System.IO.File.ReadAllText(dest));
            Assert.Single(System.IO.Directory.GetFiles(dir.FullName));
            Assert.Equal(mode=="digest"?2:1,calls);
        }
        finally { dir.Delete(true); }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ValidDigestCannotDowngradeNewerRulesOrHideAmbiguousFields(bool duplicate)
    {
        var dir = System.IO.Directory.CreateTempSubdirectory();
        var dest = System.IO.Path.Combine(dir.FullName, "rules.json");
        try
        {
            var previous = "{\"version\":\"zzzzz\"}";
            System.IO.File.WriteAllText(dest,previous);
            var candidate = duplicate ? "{\"version\":\"zzzz\",\"Version\":\"zzzz\"}" : "{\"version\":\"zzzz\"}";
            var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(candidate)));
            int calls=0;
            using var http=new HttpClient(new ReplyHandler(_=>new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content=new StringContent(++calls==1?System.Text.Json.JsonSerializer.Serialize(new {version="zzzz",url="https://example.org/rules.json",sha256=hash}):candidate)
            }));
            var msg=await RulesRepository.TryUpdateCoreAsync("https://example.org/manifest.json",T.Rules(),http,dest);
            Assert.Equal(2,calls);
            Assert.Equal(previous,System.IO.File.ReadAllText(dest));
            Assert.Contains(duplicate?"Δεν έγινε":"ενημερωμένη",msg);
            Assert.Empty(System.IO.Directory.GetFiles(dir.FullName,"*.tmp"));
        }
        finally { dir.Delete(true); }
    }

    [Fact] public void MaxRulesBytes_Is10MB() => Assert.Equal(10 * 1024 * 1024, RulesRepository.MaxRulesBytes);
    sealed class UnknownLengthStream(byte[] bytes) : MemoryStream(bytes)
    {
        public override bool CanSeek => false;
        public override long Length => throw new NotSupportedException();
    }

    [Fact]
    public async Task BoundedDownload_RejectsChunkedOversizeAndRedirect()
    {
        using var oversized = new HttpClient(new ReplyHandler(_ => new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new StreamContent(new UnknownLengthStream(new byte[65]))
        }));
        await Assert.ThrowsAsync<IOException>(() => RulesRepository.ReadLimitedAsync(oversized, "https://example.org/m", 64, CancellationToken.None));
        using var redirect = new HttpClient(new ReplyHandler(_ =>
        {
            var r = new HttpResponseMessage(System.Net.HttpStatusCode.Redirect);
            r.Headers.Location = new Uri("http://example.org/unsafe");
            return r;
        }));
        await Assert.ThrowsAsync<HttpRequestException>(() => RulesRepository.ReadLimitedAsync(redirect, "https://example.org/m", 64, CancellationToken.None));
    }


    [Fact]
    public async Task MalformedManifestDoesNotReplaceExistingRules()
    {
        var dir = System.IO.Directory.CreateTempSubdirectory();
        var target = System.IO.Path.Combine(dir.FullName, "rules.json");
        try
        {
            System.IO.File.WriteAllText(target, "existing");
            using var http = new HttpClient(new ReplyHandler(_ => new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            { Content = new StringContent("{\"version\":42}") }));
            Assert.Contains("Δεν έγινε", await RulesRepository.TryUpdateCoreAsync("https://example.org/m", T.Rules(), http, target));
            Assert.Equal("existing", System.IO.File.ReadAllText(target));
            Assert.Single(System.IO.Directory.GetFiles(dir.FullName));
        }
        finally { dir.Delete(true); }
    }

    [Theory]
    [InlineData("http://example.org/m", 64)]
    [InlineData("https://example.org/m", 0)]
    public async Task InvalidDownloadRequestNeverReachesNetwork(string url, int limit)
    {
        using var http = new HttpClient(new ReplyHandler(_ => throw new InvalidOperationException("Unexpected network request")));
        await Assert.ThrowsAsync<IOException>(() => RulesRepository.ReadLimitedAsync(http, url, limit, CancellationToken.None));
    }
    [Theory]
    [InlineData("2026.100", "2026.99", 1)]
    [InlineData("2026.64.u10", "2026.64.u9", 1)]
    [InlineData("2026.64", "2026.64.u1", -1)]
    [InlineData("2026.65", "2026.64.u100", 1)]
    [InlineData("2027.1", "2026.999", 1)]
    [InlineData("2026.64", "2026.64", 0)]
    public void RulesVersionOrderingIsNumeric(string left, string right, int expected) =>
        Assert.Equal(expected, Math.Sign(RulesRepository.CompareRuleVersions(left, right)));
}
