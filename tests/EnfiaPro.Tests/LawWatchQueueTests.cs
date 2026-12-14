using System.Net;
using System.Net.Http;
using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

/// Ουρά ελέγχου νομοθεσίας: καμία ειδοποίηση δεν χάνεται πριν την δει άνθρωπος, και τα κενά ξαναδοκιμάζονται.
public class LawWatchQueueTests : IDisposable
{
    sealed class Fake : HttpMessageHandler
    {
        public Dictionary<string, string> Files = new();
        public List<string> Calls = new();
        public bool PdfOffline;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
        {
            var u = req.RequestUri!.ToString(); Calls.Add(u);
            if (PdfOffline && u.EndsWith(".pdf")) throw new HttpRequestException("offline");
            return Task.FromResult(Files.TryGetValue(u, out var body) ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) } : new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }

    readonly string state = Path.Combine(Path.GetTempPath(), "EnfiaProTests-queue-" + Guid.NewGuid().ToString("N") + ".json");
    readonly string? previous = LawWatchService.StateFileOverride;
    readonly int year = DateTime.Now.Year;
    public LawWatchQueueTests() => LawWatchService.StateFileOverride = state;
    public void Dispose() { LawWatchService.StateFileOverride = previous; File.Delete(state); }

    string Pdf => $"https://ia37rg02wpsa01.blob.core.windows.net/fek/01/{year}/{year}0100070.pdf";
    string Id => $"scan:Α 70/{year}";

    Fake Source()
    {
        var f = new Fake();
        f.Files["https://api.github.com/repos/legalize-dev/legalize-gr/git/trees/main:gr"] =
            $"{{\"tree\":[{{\"path\":\"FEK-A-60-{year}.md\"}},{{\"path\":\"FEK-A-80-{year}.md\"}}]}}";
        f.Files[Pdf] = "ΦΕΚ με τον ν.5219/2025 και αλλαγές";
        return f;
    }

    Task<LawWatchReport> Check(Fake f, int reviewedThroughFek = 58, Func<byte[], string>? text = null)
    {
        var r = T.Rules(); r.LawWatch.Laws.Clear(); r.LawWatch.SearchQueries.Clear(); r.LawWatch.DiavgeiaOrg = "";
        r.LawWatch.ScanYear = year; r.LawWatch.ReviewedThroughFek = reviewedThroughFek;
        return new LawWatchService(r, new HttpClient(f)) { PdfText = text ?? (b => System.Text.Encoding.UTF8.GetString(b)) }.CheckAsync();
    }

    [Fact] public async Task PdfAlert_StaysInQueue_UntilAcknowledged()
    {
        var f = Source();
        Assert.Contains((await Check(f)).Alerts, a => a.Id == Id);
        var second = await Check(f);
        Assert.Contains(second.Alerts, a => a.Id == Id);
        Assert.Equal(second.Alerts.Count, LawWatchService.LoadState().PendingCount);
        Assert.Equal(1, f.Calls.Count(c => c == Pdf));
        LawWatchService.Acknowledge(Id);
        Assert.DoesNotContain((await Check(f)).Alerts, a => a.Id == Id);
    }

    [Fact] public async Task PdfAlert_LeavesQueue_WhenRulesRecordHumanReview()
    {
        var f = Source();
        Assert.Contains((await Check(f)).Alerts, a => a.Id == Id);
        Assert.DoesNotContain((await Check(f, reviewedThroughFek: 80)).Alerts, a => a.Id == Id);
    }

    [Fact] public async Task DownloadFailure_IsBounded_AndRetriedNextRun()
    {
        var f = Source(); f.PdfOffline = true;
        await Check(f);
        Assert.InRange(f.Calls.Count(c => c.EndsWith(".pdf")), 1, 40);
        Assert.Empty(LawWatchService.LoadState().ScannedPdf.Where(x => x == $"Α 70/{year}"));
        f.PdfOffline = false;
        Assert.Contains((await Check(f)).Alerts, a => a.Id == Id);
    }

    [Fact] public async Task UnreadablePdf_IsNotMarkedAsScanned()
    {
        var f = Source();
        var first = await Check(f, text: _ => "  ");
        Assert.DoesNotContain($"Α 70/{year}", LawWatchService.LoadState().ScannedPdf);
        Assert.Contains($"Α 70/{year}", first.RepoStatus);
        Assert.Contains((await Check(f)).Alerts, a => a.Id == Id);
    }

    [Fact] public async Task DownloadedPdf_RecordsOfficialUrlHashAndDate()
    {
        var f = Source(); await Check(f);
        var s = Assert.Single(LawWatchService.LoadState().Sources, x => x.Label == $"Α 70/{year}");
        Assert.Equal(Pdf, s.Url);
        var bytes = System.Text.Encoding.UTF8.GetBytes(f.Files[Pdf]);
        Assert.Equal(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant(), s.Sha256);
        Assert.Equal(bytes.Length, s.Bytes);
        Assert.True(s.RetrievedUtc > DateTime.UtcNow.AddMinutes(-5));
    }

    [Fact] public async Task StateFromOlderVersion_RescansPdfs_SoLostAlertsReturn()
    {
        File.WriteAllText(state, $"{{\"ScannedPdf\":[\"Α 70/{year}\"],\"Acknowledged\":[\"scan:x\"]}}");
        Assert.Contains((await Check(Source())).Alerts, a => a.Id == Id);
        Assert.Contains("scan:x", LawWatchService.LoadState().Acknowledged);
    }
}
