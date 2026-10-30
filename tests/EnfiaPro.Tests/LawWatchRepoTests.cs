using System.Net;
using System.Net.Http;
using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

/// Μηχανισμός ενημέρωσης legalize-gr: το αποθετήριο μετακόμισε (lighteternal → legalize-dev) και έχει αραιή αρίθμηση ΦΕΚ.
public class LawWatchRepoTests
{
    sealed class Fake : HttpMessageHandler
    {
        public Dictionary<string, string> Files = new();
        public List<string> Calls = new();
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
        {
            var u = req.RequestUri!.ToString(); Calls.Add(u);
            return Task.FromResult(Files.TryGetValue(u, out var body) ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) } : new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }
    const string Tree = "{\"tree\":[{\"path\":\"FEK-A-1-2026.md\"},{\"path\":\"FEK-A-12-2026.md\"},{\"path\":\"FEK-A-130-2026.md\"},{\"path\":\"FEK-A-164-2026.md\"},{\"path\":\"FEK-A-164-2025.md\"},{\"path\":\"README.md\"}]}";

    [Fact] public void ParseTreeNumbers_FiltersYear_AndSorts()
    {
        Assert.Equal(new[] { 1, 12, 130, 164 }, LawWatchService.ParseTreeNumbers(Tree, 2026));
        Assert.Equal(new[] { 164 }, LawWatchService.ParseTreeNumbers(Tree, 2025));
        Assert.Empty(LawWatchService.ParseTreeNumbers("όχι json", 2026));
    }

    [Fact] public async Task Check_UsesNewRepo_ScansSparseNumbering_BeyondGaps()
    {
        var r = T.Rules(); r.LawWatch.Laws.Clear(); r.LawWatch.SearchQueries.Clear(); r.LawWatch.DiavgeiaOrg = "";
        r.LawWatch.ScanYear = DateTime.Now.Year; r.LawWatch.ReviewedThroughFek = 58;
        var y = DateTime.Now.Year; r.LawWatch.Repos = new() { "legalize-dev/legalize-gr", "lighteternal/legalize-gr" };
        var f = new Fake();
        f.Files["https://api.github.com/repos/legalize-dev/legalize-gr/git/trees/main:gr"] = Tree.Replace("2026", y.ToString()).Replace("2025", (y - 1).ToString());
        f.Files[$"https://raw.githubusercontent.com/legalize-dev/legalize-gr/main/gr/FEK-A-130-{y}.md"] = "---\npublication_date: \"2026-10-01\"\n---\nτροποποιείται ο Κώδικα Φορολογίας Περιουσίας";
        f.Files[$"https://raw.githubusercontent.com/legalize-dev/legalize-gr/main/gr/FEK-A-164-{y}.md"] = "---\npublication_date: \"2026-10-12\"\n---\nλιμένες";
        var rep = await new LawWatchService(r, new HttpClient(f)).CheckAsync();
        Assert.Contains(rep.Alerts, a => a.Id == $"scan:Α 130/{y}");
        Assert.DoesNotContain(rep.Alerts, a => a.Id == $"scan:Α 164/{y}");
        Assert.Contains("legalize-dev/legalize-gr", rep.RepoStatus);
        Assert.Contains($"Α 164/{y}", rep.RepoStatus);
    }

    [Fact] public async Task Check_FallsBackToProbingWithGapTolerance_WhenTreeApiFails()
    {
        var r = T.Rules(); r.LawWatch.Laws.Clear(); r.LawWatch.SearchQueries.Clear(); r.LawWatch.DiavgeiaOrg = "";
        var y = DateTime.Now.Year; r.LawWatch.ScanYear = y; r.LawWatch.ReviewedThroughFek = 58;
        var f = new Fake();
        f.Files[$"https://raw.githubusercontent.com/legalize-dev/legalize-gr/main/gr/FEK-A-70-{y}.md"] = "---\npublication_date: \"2026-05-01\"\n---\nν.5219/2025";   // κενό 59–69
        var rep = await new LawWatchService(r, new HttpClient(f)).CheckAsync();
        Assert.Contains(rep.Alerts, a => a.Id == $"scan:Α 70/{y}");
    }

    [Fact] public async Task Check_EtGrFullTextCoversRepoGaps_ForGreekIssueA()
    {
        var r = T.Rules(); r.LawWatch.Laws.Clear(); r.LawWatch.DiavgeiaOrg = ""; r.LawWatch.ReviewedThroughDate = "";
        var y = DateTime.Now.Year; r.LawWatch.ScanYear = y; r.LawWatch.ReviewedThroughFek = 58; r.LawWatch.SearchQueries = new() { "Κώδικα Φορολογίας Περιουσίας" };
        var f = new Fake();
        var hits = $"[{{\"search_PrimaryLabel\":\"Α 74/{y}\",\"search_PublicationDate\":\"05/15/{y} 00:00:00\"}},{{\"search_PrimaryLabel\":\"Α 50/{y}\",\"search_PublicationDate\":\"03/01/{y} 00:00:00\"}}]";
        f.Files["https://searchetv99.azurewebsites.net/api/simplesearch"] = System.Text.Json.JsonSerializer.Serialize(new { status = "ok", data = hits });
        var rep = await new LawWatchService(r, new HttpClient(f)).CheckAsync();
        Assert.Contains(rep.Alerts, a => a.Id == $"eta:Α 74/{y}");
        Assert.DoesNotContain(rep.Alerts, a => a.Id == $"eta:Α 50/{y}");
    }

    [Fact] public async Task Check_DownloadsMissingFekPdf_ScansIt_AndRemembersIt()
    {
        var y = DateTime.Now.Year;
        System.IO.File.Delete(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "EnfiaProTests-lawwatch-" + Environment.ProcessId + ".json"));
        Rules NewRules() { var r = T.Rules(); r.LawWatch.Laws.Clear(); r.LawWatch.SearchQueries.Clear(); r.LawWatch.DiavgeiaOrg = ""; r.LawWatch.ScanYear = y; r.LawWatch.ReviewedThroughFek = 58; return r; }
        var f = new Fake();
        f.Files["https://api.github.com/repos/legalize-dev/legalize-gr/git/trees/main:gr"] = Tree.Replace("2026", y.ToString());   // έχει 1,12,130,164 – λείπει το 70
        f.Files[$"https://ia37rg02wpsa01.blob.core.windows.net/fek/01/{y}/{y}0100070.pdf"] = "ΦΕΚ με τον ν.5219/2025 και αλλαγές";
        var svc = new LawWatchService(NewRules(), new HttpClient(f)) { PdfText = b => System.Text.Encoding.UTF8.GetString(b) };
        var rep = await svc.CheckAsync();
        Assert.Contains(rep.Alerts, a => a.Id == $"scan:Α 70/{y}" && a.Source.Contains("PDF"));
        Assert.Contains("PDF", rep.RepoStatus);
        int first = f.Calls.Count(c => c.EndsWith($"{y}0100070.pdf"));
        Assert.Equal(1, first);
        await new LawWatchService(NewRules(), new HttpClient(f)) { PdfText = b => System.Text.Encoding.UTF8.GetString(b) }.CheckAsync();
        Assert.Equal(1, f.Calls.Count(c => c.EndsWith($"{y}0100070.pdf")));   // δεν ξανακατεβαίνει
    }

    [Fact] public void Rules_ListActiveRepoFirst()
    {
        var w = T.Rules().LawWatch;
        Assert.Equal("legalize-dev/legalize-gr", w.Repos[0]);
    }
}
