using System.IO;
using System.Net.Http;
using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

/// Τιμή ζώνης από τον χάρτη αντικειμενικών αξιών ΑΑΔΕ (maps.gsis.gr/valuemaps). Τα δείγματα απαντήσεων καταγράφηκαν στις 20/10/2026 (σημεία στο κέντρο της Αθήνας).
[Collection("ZoneStatic")]
public class OnlineZoneTests
{
    const string Linear = """{"features":[{"attributes":{"ZONEREGISTRYID":4949,"ZONENAME":"ΣΤ","CURRENTZONEVALUE":4500,"DIMOS":"ΑΘΗΝΑΙΩΝ","DIMOTIKI_ENOTITA":"ΑΘΗΝΑΙΩΝ","OIKISMOS":"1ο ΑΘΗΝΑΙΩΝ","FEK_YEAR":"2007","LAST_FEK_YEAR":2021,"VALID_FROM":1640995200000,"URL_PINAKES":"https://www1.gsis.gr/gspp/dhpe/file_utils/fdownload?type=APAA&fname=PINAKES_2021/PINAKES_APAA_4947.pdf","URL_SE":"https://www1.gsis.gr/gspp/dhpe/file_utils/fdownload?type=APAA&fname=COMMERCIAL_COEFF/COMMERCIAL_COEFF_4947.pdf","SO_JSON":"{\"TYPE\":\"FIXED\",\"VALUE\":\"0,75\"}"}}]}""";
    const string Circular = """{"features":[{"attributes":{"ZONEREGISTRYID":4953,"ZONENAME":"Θ","CURRENTZONEVALUE":3850,"DIMOS":"ΑΘΗΝΑΙΩΝ","DIMOTIKI_ENOTITA":"ΑΘΗΝΑΙΩΝ","OIKISMOS":"1ο ΑΘΗΝΑΙΩΝ","FEK_YEAR":"2007","LAST_FEK_YEAR":2021,"VALID_FROM":1640995200000,"URL_PINAKES":"x.pdf","URL_SE":"y.pdf","SO_JSON":"{\"TYPE\":\"FIXED\",\"VALUE\":\"0,70\"}"}}]}""";
    const string Empty = """{"features":[]}""";

    class Stub : HttpMessageHandler
    {
        public List<string> Urls = new(); public Func<string, string> Reply = _ => Empty;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) { Urls.Add(r.RequestUri!.ToString()); return Task.FromResult(new HttpResponseMessage { Content = new StringContent(Reply(r.RequestUri.ToString())) }); }
    }

    [Fact] public void Parse_ReadsZoneAttributes()
    {
        var z = OnlineZoneService.Parse(Linear, "γραμμική").Single();
        Assert.Equal(4500, z.Price); Assert.Equal("ΣΤ", z.ZoneName); Assert.Equal("ΑΘΗΝΑΙΩΝ", z.Municipality); Assert.Equal("1ο ΑΘΗΝΑΙΩΝ", z.Settlement);
        Assert.Equal(2021, z.LastFekYear); Assert.Equal(new DateTime(2022, 1, 1), z.ValidFrom); Assert.Equal(0.75, z.Sao, 3); Assert.Contains("PINAKES_APAA_4947", z.PinakesUrl);
    }
    [Fact] public void Parse_EmptyOrError() { Assert.Empty(OnlineZoneService.Parse(Empty, "κυκλική")); Assert.Throws<InvalidOperationException>(() => OnlineZoneService.Parse("""{"error":{"code":400}}""", "κυκλική")); }
    [Fact] public void ParseSao_Variants() { Assert.Equal(("FIXED", 0.75), OnlineZoneService.ParseSao("""{"TYPE":"FIXED","VALUE":"0,75"}""")); Assert.Equal(("", 0.0), OnlineZoneService.ParseSao("")); Assert.Equal(("", 0.0), OnlineZoneService.ParseSao("σκουπίδια")); }
    [Fact] public void Choose_LinearWinsOverCircular_WithNote()
    {
        var z = OnlineZoneService.Choose(OnlineZoneService.Parse(Linear, "γραμμική"), OnlineZoneService.Parse(Circular, "κυκλική"))!;
        Assert.Equal(4500, z.Price); Assert.Equal("γραμμική", z.Kind); Assert.Contains("3850", z.Alternative.Replace(".", "").Replace(",", "")); Assert.Contains("Θ", z.Alternative);
    }
    [Fact] public void Choose_OnlyCircular_AndNone()
    {
        Assert.Equal(3850, OnlineZoneService.Choose(new List<OnlineZone>(), OnlineZoneService.Parse(Circular, "κυκλική"))!.Price);
        Assert.Null(OnlineZoneService.Choose(new List<OnlineZone>(), new List<OnlineZone>()));
    }
    [Fact] public void QueryUrl_UsesPortalProxy_AndPointQuery()
    {
        var u = OnlineZoneService.QueryUrl(0, 23.7311, 37.9813);
        Assert.StartsWith("https://maps.gsis.gr/valuemaps2/PHP/proxy.php?https://maps.gsis.gr/arcgis/rest/services/APAA_PUBLIC/PUBLIC_ZONES_APAA_2021_INFO/MapServer/0/query", u);
        Assert.Contains("geometry=23.731100,37.981300", u); Assert.Contains("inSR=4326", u); Assert.Contains("CURRENTZONEVALUE", u);
    }
    [Fact] public async Task Lookup_QueriesBothLayers_CachesResult_AndWorksOfflineAfterwards()
    {
        var dir = Path.Combine(Path.GetTempPath(), "enfia-onlinezones-" + Guid.NewGuid().ToString("N")); OnlineZoneService.CacheFolderOverride = dir;
        try
        {
            var h = new Stub { Reply = u => u.Contains("/MapServer/0/") ? Linear : Circular };
            var svc = new OnlineZoneService(new HttpClient(h), TimeSpan.Zero);
            var z = await svc.LookupAsync(23.7311, 37.9813);
            Assert.Equal(4500, z!.Price); Assert.Equal(2, h.Urls.Count);
            var z2 = await svc.LookupAsync(23.73110001, 37.98130002);   // ίδιο σημείο στα 6 δεκαδικά → από την cache
            Assert.Equal(4500, z2!.Price); Assert.Equal(2, h.Urls.Count);
        }
        finally { OnlineZoneService.CacheFolderOverride = null; try { Directory.Delete(dir, true); } catch { } }
    }
    [Fact] public async Task Lookup_NoZone_ReturnsNull_AndIsCached()
    {
        var dir = Path.Combine(Path.GetTempPath(), "enfia-onlinezones-" + Guid.NewGuid().ToString("N")); OnlineZoneService.CacheFolderOverride = dir;
        try { var h = new Stub(); var svc = new OnlineZoneService(new HttpClient(h), TimeSpan.Zero); Assert.Null(await svc.LookupAsync(22.95, 38.5)); Assert.Null(await svc.LookupAsync(22.95, 38.5)); Assert.Equal(2, h.Urls.Count); }
        finally { OnlineZoneService.CacheFolderOverride = null; try { Directory.Delete(dir, true); } catch { } }
    }
    [Fact] public void Describe_ContainsPriceAndCoefficient() { var z = OnlineZoneService.Parse(Circular, "κυκλική").Single(); var t = OnlineZoneService.Describe(z); Assert.Contains("3850", t.Replace(".", "").Replace(",", "").Replace(" ", "")); Assert.True(t.Contains("0,70") || t.Contains("0.70")); }

    [Fact] public async Task NearbyPointsWithDifferentF6KeysDoNotShareZone()
    {
        var dir = Path.Combine(Path.GetTempPath(), "enfia-zone-precision-" + Guid.NewGuid().ToString("N")); OnlineZoneService.CacheFolderOverride = dir;
        try
        {
            var h = new Stub { Reply = u => u.Contains("geometry=23.731100") ? Linear : Circular };
            var svc = new OnlineZoneService(new HttpClient(h), TimeSpan.Zero);
            Assert.Equal(4500, (await svc.LookupAsync(23.731100, 37.981300))!.Price);
            Assert.Equal(3850, (await svc.LookupAsync(23.731110, 37.981300))!.Price);
            Assert.Equal(4, h.Urls.Count);
        }
        finally { OnlineZoneService.CacheFolderOverride = null; if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact] public async Task NegativeCacheExpiresAndMalformedReplyIsNotCached()
    {
        var dir = Path.Combine(Path.GetTempPath(), "enfia-zone-expiry-" + Guid.NewGuid().ToString("N")); OnlineZoneService.CacheFolderOverride = dir;
        try
        {
            var now = new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);
            var h = new Stub(); var svc = new OnlineZoneService(new HttpClient(h), TimeSpan.Zero, () => now);
            Assert.Null(await svc.LookupAsync(23.7, 38));
            now = now.AddMinutes(16); h.Reply = _ => "{}";
            await Assert.ThrowsAsync<InvalidDataException>(() => svc.LookupAsync(23.7, 38));
            h.Reply = _ => Circular;
            Assert.Equal(3850, (await svc.LookupAsync(23.7, 38))!.Price);
            Assert.Equal(5, h.Urls.Count);
        }
        finally { OnlineZoneService.CacheFolderOverride = null; if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact] public async Task OldPositiveCacheIsExplicitlyStaleOnNetworkFailure()
    {
        var dir = Path.Combine(Path.GetTempPath(), "enfia-zone-stale-" + Guid.NewGuid().ToString("N")); OnlineZoneService.CacheFolderOverride = dir;
        try
        {
            var now = new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);
            var h = new Stub { Reply = _ => Circular }; var svc = new OnlineZoneService(new HttpClient(h), TimeSpan.Zero, () => now);
            var original = await svc.LookupAsync(23.7, 38);
            now = now.AddDays(8); h.Reply = _ => throw new HttpRequestException("offline");
            var stale = await svc.LookupAsync(23.7, 38);
            Assert.True(stale!.IsStale); Assert.True(stale.FromCache); Assert.Equal(original!.RetrievedUtc, stale.RetrievedUtc);
            Assert.Contains("ΠΑΛΑΙΑ ΤΙΜΗ", OnlineZoneService.Describe(stale));
        }
        finally { OnlineZoneService.CacheFolderOverride = null; if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact] public void HistoricalAndUncertainZoneValuesRequireManualReview()
    {
        var z = OnlineZoneService.Parse(Circular, "κυκλική").Single();
        Assert.False(OnlineZoneService.RequiresManualReview(z, 2026, 2026));
        Assert.True(OnlineZoneService.RequiresManualReview(z, 2021, 2026));
        Assert.True(OnlineZoneService.RequiresManualReview(z, 2025, 2026));
        Assert.True(OnlineZoneService.RequiresManualReview(z with { ValidFrom = null }, 2026, 2026));
        Assert.True(OnlineZoneService.RequiresManualReview(z with { IsStale = true }, 2026, 2026));
        Assert.True(OnlineZoneService.RequiresManualReview(z with { HasCompetingZones = true }, 2026, 2026));
        Assert.True(OnlineZoneService.RequiresManualReview(z with { Kind = "γραμμική" }, 2026, 2026));
    }
}
