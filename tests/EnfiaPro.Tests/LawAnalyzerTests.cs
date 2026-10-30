using System.IO;
using System.Net;
using System.Net.Http;
using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

/// Αυτόματη ανάλυση νέων ΦΕΚ μέσα στην εφαρμογή (η δουλειά που γινόταν χειροκίνητα): άρθρο κώδικα, ενέργεια, ποσά, ισχύς, ενότητα κανόνων.
public class LawAnalyzerTests
{
    static IReadOnlyList<ArticleMapEntry> Map => T.Rules().LawWatch.ArticleMap;

    const string Law = @"
##### Άρθρο 33

Προσαύξηση φόρου φυσικών προσώπων ανάλογα με την αξία της ακίνητης περιουσίας - Προσθήκη παρ. 5 στην Ενότητα Ε’ του άρθρου 11 του Κώδικα Φορολογίας Περιουσίας

Στην Ενότητα Ε’ του άρθρου 11 του Κώδικα Φορολογίας Περιουσίας (ν. 5219/2025, Α’ 130), περί προσαύξησης του φόρου, προστίθεται παρ. 5 ως εξής: «5. Για τον υπολογισμό της συνολικής αξίας δεν συνυπολογίζεται η αξία των δικαιωμάτων που απαλλάσσονται· ποσό 400.000 ευρώ και ποσοστό 5%.»

##### Άρθρο 40

Άσχετη διάταξη για πληρωμές.

##### Άρθρο 127

Έναρξη ισχύος

1. Ο νόμος ισχύει από τη δημοσίευση. 4. Η ισχύς του άρθρου 33, περί προσαύξησης φόρου φυσικών προσώπων, αρχίζει από την 1η Ιανουαρίου 2022.
";

    [Fact] public void FindsAmendedArticle_Action_Section_Amounts_Effective()
    {
        var f = LawAnalyzer.Analyze(Law, Map);
        var x = Assert.Single(f);
        Assert.Equal("ΚΦΠ", x.Code); Assert.Equal("11", x.TargetArticle); Assert.Equal("Προσθήκη", x.Action); Assert.Equal("33", x.LawArticle);
        Assert.Contains("προσαύξηση", x.Section); Assert.True(x.Mapped);
        Assert.Contains("400.000 ευρώ", x.Amounts); Assert.Contains("5%", x.Amounts);
        Assert.Contains("1η Ιανουαρίου 2022", x.Effective);
    }

    [Fact] public void PlainReference_WithoutAmendmentVerb_IsNotAFinding()
    {
        var t = "##### Άρθρο 5\n\nΓια τον υπολογισμό της αξίας λαμβάνεται υπόψη η αξία που υπολογίζεται για τον ΕΝΦΙΑ του Κώδικα Φορολογίας Περιουσίας (ν. 5219/2025, Α’ 130), με βάση το ποσοστό συνιδιοκτησίας.";
        Assert.Empty(LawAnalyzer.Analyze(t, Map));
    }

    [Fact] public void Summarize_MentionsAffectedRules()
    {
        var s = LawAnalyzer.Summarize(LawAnalyzer.Analyze(Law, Map));
        Assert.Contains("Προσθήκη άρθρου 11 ΚΦΠ", s); Assert.Contains("επηρεάζει", s); Assert.Contains("ισχύς: 1η Ιανουαρίου 2022", s);
    }

    [Fact] public void ArticleMap_InRules_CoversMainCodes()
    {
        Assert.Contains(Map, m => m.Matches("ΚΦΠ", 11)); Assert.Contains(Map, m => m.Matches("ΚΦΠ", 41)); Assert.Contains(Map, m => m.Matches("ΚΦΠ", 79));
        Assert.Contains(Map, m => m.Matches("ΚΦΔ", 53)); Assert.Contains(Map, m => m.Matches("ΚΦΠ", 98));
        Assert.DoesNotContain(Map, m => m.Matches("ΚΦΠ", 999));
    }

    sealed class Fake : HttpMessageHandler
    {
        public Dictionary<string, string> Files = new();
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct) =>
            Task.FromResult(Files.TryGetValue(req.RequestUri!.ToString(), out var b) ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(b) } : new HttpResponseMessage(HttpStatusCode.NotFound));
    }

    [Fact] public async Task Check_RaisesAmendingAlert_WithAnalysis_AndDowngradesPlainReferences()
    {
        var y = DateTime.Now.Year; var r = T.Rules(); r.LawWatch.Laws.Clear(); r.LawWatch.SearchQueries.Clear(); r.LawWatch.DiavgeiaOrg = ""; r.LawWatch.ScanYear = y; r.LawWatch.ReviewedThroughFek = 58;
        var f = new Fake();
        f.Files["https://api.github.com/repos/legalize-dev/legalize-gr/git/trees/main:gr"] = $"{{\"tree\":[{{\"path\":\"FEK-A-70-{y}.md\"}},{{\"path\":\"FEK-A-71-{y}.md\"}}]}}";
        f.Files[$"https://raw.githubusercontent.com/legalize-dev/legalize-gr/main/gr/FEK-A-70-{y}.md"] = "---\npublication_date: \"2026-05-15\"\n---\n" + Law;
        f.Files[$"https://raw.githubusercontent.com/legalize-dev/legalize-gr/main/gr/FEK-A-71-{y}.md"] = "---\npublication_date: \"2026-05-16\"\n---\nΑναφέρεται ο Κώδικας Φορολογίας Περιουσίας (ν. 5219/2025) απλώς ως παραπομπή.";
        var rep = await new LawWatchService(r, new HttpClient(f)).CheckAsync();
        var a70 = Assert.Single(rep.Alerts, a => a.Id == $"scan:Α 70/{y}");
        Assert.Contains("ΤΡΟΠΟΠΟΙΕΙ ΚΦΠ άρθρο 11", a70.Title); Assert.Contains("επηρεάζει κανόνες", a70.Title); Assert.Contains("προσαύξηση", a70.Detail);
        var a71 = Assert.Single(rep.Alerts, a => a.Id == $"scan:Α 71/{y}");
        Assert.Contains("απλή αναφορά", a71.Title);
    }

    [Fact] public void RealGazettes_74_and_102_2026_AreAnalyzed_WhenSamplesAvailable()
    {
        var d = Path.Combine(Environment.GetEnvironmentVariable("TEMP") ?? "", "fekA");
        if (!File.Exists(Path.Combine(d, "a74.pdf")) || !File.Exists(Path.Combine(d, "a102.pdf"))) return;   // δείγματα μόνο στο μηχάνημα ανάπτυξης
        var f74 = LawAnalyzer.Analyze(FekPdf.ExtractText(File.ReadAllBytes(Path.Combine(d, "a74.pdf"))), Map);
        Assert.Contains(f74, x => x.Code == "ΚΦΠ" && x.TargetArticle == "11" && x.LawArticle == "33");
        Assert.Contains(f74, x => x.Code == "ΚΦΠ" && x.TargetArticle == "10" && x.LawArticle == "32");
        Assert.Contains(f74, x => x.Code == "ΚΦΠ" && x.TargetArticle == "17" && x.LawArticle == "34");
        var f102 = LawAnalyzer.Analyze(FekPdf.ExtractText(File.ReadAllBytes(Path.Combine(d, "a102.pdf"))), Map);
        Assert.Contains(f102, x => x.Code == "ΚΦΠ" && x.TargetArticle == "2"); Assert.Contains(f102, x => x.Code == "ΚΦΠ" && x.TargetArticle == "8");
        Assert.Contains(f102, x => x.Code == "ΚΦΔ" && x.TargetArticle == "53");
    }

    static System.Text.Json.Nodes.JsonNode Root() => System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "rules.json")))!;

    [Fact] public void AmountSubstitution_IsProposed_WithPathsWhereOldValueExists()
    {
        var law = @"##### Άρθρο 7

Αύξηση ορίου - Τροποποίηση άρθρου 41 ΚΦΠ

Στην περ. α) της παρ. 1 του άρθρου 41 του Κώδικα Φορολογίας Περιουσίας (ν. 5219/2025, Α’ 130) οι λέξεις «διακόσιες χιλιάδες (200.000) ευρώ» αντικαθίστανται από τις λέξεις «διακόσιες πενήντα χιλιάδες (250.000) ευρώ».";
        var f = Assert.Single(LawAnalyzer.Analyze(law, Map, Root()));
        var c = Assert.Single(f.Changes!); Assert.Equal(200000m, c.OldValue); Assert.Equal(250000m, c.NewValue);
        Assert.Contains(c.Paths, p => p.StartsWith("transactionTax.firstHome")); Assert.DoesNotContain(c.Paths, p => p.StartsWith("changelog") || p.StartsWith("lawWatch"));
        var sum = LawAnalyzer.Summarize(new[] { f });
        Assert.Contains("ΠΡΟΤΑΣΗ ΑΛΛΑΓΗΣ", sum); Assert.Contains("200000 → 250000", sum); Assert.Contains("προσθέστε νέα περίοδο", sum);
    }

    [Fact] public void PercentSubstitution_AndUnknownValue_AreHandled()
    {
        var law = @"##### Άρθρο 3

Στο άρθρο 11 του Κώδικα Φορολογίας Περιουσίας (ν. 5219/2025) η φράση «είκοσι τοις εκατό (20%)» αντικαθίσταται από τη φράση «είκοσι πέντε τοις εκατό (25%)». Επίσης οι λέξεις «ποσό (123.457) ευρώ» αντικαθίστανται από «ποσό (200.000) ευρώ».";
        var f = Assert.Single(LawAnalyzer.Analyze(law, Map, Root()));
        Assert.Equal(2, f.Changes!.Count);
        Assert.Contains(f.Changes[0].Paths, p => p.Contains("surchargeByTotalValue") || p.Contains("ratePct") || p.Contains("rate"));
        Assert.Empty(f.Changes[1].Paths);   // η τιμή 123.457 δεν υπάρχει στους κανόνες
        Assert.Contains("η τιμή δεν βρέθηκε", LawAnalyzer.Summarize(new[] { f }));
    }

    [Fact] public void FindNumber_LabelsEraArraysByFromOrId()
    {
        var p = LawAnalyzer.FindNumber(Root(), 275000, 20);
        Assert.NotEmpty(p); Assert.Contains(p, x => x.Contains("[from=") || x.Contains("[id="));
    }

    [Fact] public void Effective_UsesOwnClause_NeverARandomPhraseFromAnotherArticle()
    {
        var law = @"##### Άρθρο 5

Στο άρθρο 11 του Κώδικα Φορολογίας Περιουσίας (ν. 5219/2025) προστίθεται παρ. 6 ως εξής: «6. Κείμενο.»
Οι διατάξεις του παρόντος εφαρμόζονται για τον ΕΝΦΙΑ έτους 2027 και εφεξής.

##### Άρθρο 6

Στο άρθρο 41 του Κώδικα Φορολογίας Περιουσίας (ν. 5219/2025) αντικαθίσταται το ποσό.

##### Άρθρο 9

Η ισχύς του Μέρους Γ’ αρχίζει από την 31η Δεκεμβρίου 2023.";
        var f = LawAnalyzer.Analyze(law, Map, null);
        Assert.Equal("έτους 2027 και εφεξής", f.First(x => x.TargetArticle == "11").Effective);
        Assert.DoesNotContain("2023", f.First(x => x.TargetArticle == "41").Effective);   // το άρθρο 6 δεν έχει δική του διάταξη ισχύος
        Assert.Equal("", f.First(x => x.TargetArticle == "41").Effective);
    }

    [Fact] public void Effective_DefaultRule_WhenLawStatesPublicationDate()
    {
        var law = @"##### Άρθρο 6

Στο άρθρο 41 του Κώδικα Φορολογίας Περιουσίας (ν. 5219/2025) αντικαθίσταται το ποσό.

##### Άρθρο 20

Ο παρών νόμος ισχύει από τη δημοσίευσή του στην Εφημερίδα της Κυβερνήσεως.";
        Assert.Contains("από τη δημοσίευση", LawAnalyzer.Analyze(law, Map, null).Single().Effective);
    }
}
