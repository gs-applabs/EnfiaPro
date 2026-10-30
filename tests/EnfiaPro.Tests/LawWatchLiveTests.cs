using System.Net.Http;
using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

/// Ζωντανός έλεγχος με το πραγματικό δίκτυο – τρέχει ΜΟΝΟ με ENFIA_LIVE=1 (δεν εκτελείται στο κανονικό τρέξιμο τεστ).
public class LawWatchLiveTests
{
    [Fact] public async Task Live_GapPdfs_AreDownloadedAndRead()
    {
        if (Environment.GetEnvironmentVariable("ENFIA_LIVE") != "1") return;
        var r = T.Rules(); r.LawWatch.Laws.Clear(); r.LawWatch.SearchQueries.Clear(); r.LawWatch.DiavgeiaOrg = "";
        r.LawWatch.ScanYear = 2026; r.LawWatch.ReviewedThroughFek = int.Parse(Environment.GetEnvironmentVariable("ENFIA_LIVE_FROM") ?? "120");
        var rep = await new LawWatchService(r, new HttpClient { Timeout = TimeSpan.FromSeconds(120) }).CheckAsync();
        System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "enfia-live.txt"), rep.RepoStatus + "\n" + string.Join("\n", rep.Alerts.Select(a => $"{a.Id} | {a.Source} | {a.Detail.Substring(0, Math.Min(160, a.Detail.Length))}")));
    }
}
