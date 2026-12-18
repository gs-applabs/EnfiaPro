using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using Xunit;
namespace EnfiaPro.Tests;

/// Κάθε ΦΕΚ, νόμος και ΠΟΛ που παραθέτουν οι κανόνες (rules.json) πρέπει να υπάρχει ως ενσωματωμένη offline πηγή (Data/sources) ή να έχει
/// αιτιολογημένη εξαίρεση. Αν προσθέσετε κανόνα με νέα παραπομπή, προσθέστε και το έγγραφο στις πηγές (ή εξαίρεση με λόγο εδώ).
public class SourceCoverageTests
{
    static string Repo()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !File.Exists(Path.Combine(d.FullName, "EnfiaPro.csproj"))) d = d.Parent;
        return d?.FullName ?? throw new InvalidOperationException("Δεν βρέθηκε ο φάκελος του έργου");
    }
    static string Sources => Path.Combine(Repo(), "Data", "sources");
    static List<(string File, string Title)> Index(bool includeReferences = true) =>
        JsonSerializer.Deserialize<List<Dictionary<string, JsonElement>>>(File.ReadAllText(Path.Combine(Sources, "index.json")))!.Where(i => includeReferences || !i.TryGetValue("kind", out var kind) || !string.Equals(kind.GetString(), "reference", StringComparison.OrdinalIgnoreCase)).Select(i => (i["file"].GetString()!, i["title"].GetString()!)).ToList();

    // Εξαιρέσεις: παραπομπές που δεν στηρίζουν υπολογισμό ή καλύπτονται από άλλο έγγραφο.
    static readonly Dictionary<string, string> Law = new()
    {
        ["1521/1950"] = "καλύπτεται από ΑΑΔΕ Ε.2082/2024 (κωδικοποίηση ν.1587/1950 με τις υποσημειώσεις όλων των τροποποιήσεων)",
        ["1587/1950"] = "ΑΑΔΕ Ε.2082/2024 (τίτλος: κωδικοποίηση ν.1587/1950)",
        ["1329/1983"] = "αναφέρεται μόνο ως ημερομηνία θέσπισης ευνοϊκής μεταχείρισης γονικής παροχής· πίνακες στο SCALES-1984-1990",
        ["1473/1984"] = "κλίμακες 1984–1991: SCALES-1984-1990 και ΠΟΛ.1162/1989",
        ["1577/1985"] = "παραπομπή (διατηρητέα κτίρια) μέσα στο ΚΦΠ άρθρο 11 – υπάρχει στο ΦΕΚ Α΄130/2025",
        ["1591/1986"] = "πρώτη κατοικία κληρονομιάς 1986: περιγράφεται στην ΠΟΛ.1162/1989",
        ["1882/1990"] = "ΠΟΛ.1072/1990 (κοινοποίηση ν.1882/1990)",
        ["4858/2021"] = "Κώδικας αρχαιοτήτων – μόνο παραπομπή του ΚΦΠ (διατηρητέα/μνημεία)",
        ["5264/2025"] = "Α΄239/2025 (χρηματοδότηση αθλητισμού): ελέγχθηκε, δεν αλλάζει υπολογισμούς",
        ["5303/2026"] = "κληρονομικό δίκαιο: ελέγχθηκε, δεν αλλάζει τον ΚΦΠ",
    };

    static string RulesText()
    {
        var s = File.ReadAllText(Path.Combine(Repo(), "Data", "rules.json"));
        return s;
    }

    [Fact] public void EveryIndexedFile_Exists_AndIsNotEmpty_AndEveryFileIsIndexed()
    {
        var idx = Index();
        foreach (var (f, t) in idx) { var p = Path.Combine(Sources, f); Assert.True(File.Exists(p), $"Λείπει το αρχείο {f}"); Assert.True(new FileInfo(p).Length > 400, $"Άδειο/μικρό αρχείο {f} ({t})"); }
        var indexed = idx.Select(i => i.File).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.Equal(idx.Count, indexed.Count);
        foreach (var f in Directory.GetFiles(Sources).Select(Path.GetFileName)!.Where(n => n != "index.json")) Assert.True(indexed.Contains(f!), $"Το αρχείο {f} δεν υπάρχει στο index.json");
    }

    [Fact] public void EveryLawCitedByRules_HasAnOfflineSource_OrAJustifiedException()
    {
        var idx = Index(false); var all = string.Join("\n", idx.Select(i => i.File + " " + i.Title));
        var cited = Regex.Matches(RulesText(), @"ν\.\s?(\d{3,4}/\d{4})").Select(m => m.Groups[1].Value).Distinct().ToList();
        var missing = cited.Where(c => !all.Contains("ν." + c) && !all.Contains("ν. " + c) && !Law.ContainsKey(c)).ToList();
        Assert.True(missing.Count == 0, "Νόμοι που παραθέτουν οι κανόνες χωρίς offline πηγή: " + string.Join(", ", missing));
    }

    [Fact] public void EveryPolCitedByRules_HasAnOfflineSource()
    {
        var all = string.Join("\n", Index(false).Select(i => i.File + " " + i.Title));
        var cited = Regex.Matches(RulesText(), @"ΠΟΛ\.?\s?(\d{1,4}/\d{4})").Select(m => m.Groups[1].Value).Distinct().ToList();
        var missing = cited.Where(c => { var p = c.Split('/'); return !Regex.IsMatch(all, @"ΠΟΛ\.?\s?" + p[0] + @"/(?:\d{1,2}\.\d{1,2}\.)?" + p[1]); }).ToList();
        Assert.True(missing.Count == 0, "ΠΟΛ που παραθέτουν οι κανόνες χωρίς offline πηγή: " + string.Join(", ", missing));
    }

    [Fact] public void EveryGazetteACitedByRules_HasAnOfflineSource()
    {
        var all = string.Join("\n", Index(false).Select(i => i.File + " " + i.Title));
        var cited = Regex.Matches(RulesText(), @"Α[΄'’]\s*(\d{1,3})/(\d{4})").Select(m => (N: m.Groups[1].Value, Y: m.Groups[2].Value)).Distinct().ToList();
        // Α΄134/2026: ελέγχθηκε – αρωγή πολιτών, δεν αλλάζει φορολογικούς κανόνες (αναφέρεται μόνο στον έλεγχο νόμων)
        var missing = cited.Where(c => !(c.N == "134" && c.Y == "2026")).Where(c => !all.Contains($"Α΄{c.N}/{c.Y}") && !all.Contains($"A-{c.N}-{c.Y}")).ToList();
        Assert.True(missing.Count == 0, "ΦΕΚ Α΄ που παραθέτουν οι κανόνες χωρίς offline πηγή: " + string.Join(", ", missing.Select(m => $"{m.N}/{m.Y}")));
    }

    [Fact] public void DataSourcesFolder_ContainsTheKfpPdfForTables()
    {
        Assert.True(File.Exists(Path.Combine(Sources, "pdf", "FEK-A-130-2025.pdf")));
        Assert.Contains(Index(), i => i.File == "FEK-A-130-2025.md");
    }

    [Fact] public void HistoricalE9ReferencesAreNotCertifiedOriginals()
    {
        var entries = EnfiaPro.Services.OfflineSources.List().Where(d => d.Kind == "reference").ToArray();
        Assert.Equal(11, entries.Length);
        Assert.All(entries, d => { Assert.Empty(d.Pdf); Assert.StartsWith("https://", d.Source); });
        var docs = new EnfiaPro.Services.DocLibrary().List().Where(d => d.BuiltIn && d.Kind == "reference").ToArray();
        Assert.Equal(11, docs.Length);
        Assert.All(docs, d => { Assert.False(d.Verified); Assert.False(d.HasPdf); Assert.False(d.CanDraftRules); Assert.False(d.CanMarkVerified); });
        Assert.DoesNotContain(Index(false), d => entries.Any(e => e.File == d.File));
        foreach (var year in Enumerable.Range(2005, 10))
            Assert.Contains(entries, e => e.Title.Contains($"έτους {year}", StringComparison.Ordinal) || e.Title.Contains($"Ε9 έτους {year}", StringComparison.Ordinal));
    }
}
