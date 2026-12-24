using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using EnfiaPro.Models;
using EnfiaPro.Services;

namespace EnfiaPro.Tests;

public class AnalysisTests
{
    static Rules R() => RulesRepository.Load();

    static PropertyItem Flat(string atak, double area = 100) => new()
    {
        Atak = atak, Description = "Διαμέρισμα", Area = area, ZonePrice = 1200, BuildYear = 1995, ObjectiveValue = 110000, Municipality = "Πάτρας", Unit = "Αχαΐας"
    };

    static string Temp() { var d = Path.Combine(Path.GetTempPath(), "enfia-analysis-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d); return d; }

    [Fact]
    public void ReconciliationSplitsChangeIntoRulesAndData()
    {
        var before = new List<PropertyItem> { Flat("01000000001"), Flat("01000000002") };
        var after = new List<PropertyItem> { Flat("01000000001", 120), Flat("01000000003") };
        var r = TaxReconciliation.Compare(R(), before, 2024, after, 2026);
        Assert.Equal(r.Total, r.RuleEffect + r.DataEffect);
        Assert.Equal(r.New.Final - r.Old.Final, r.Total);
        Assert.Equal(new[] { "Μεταβολή", "Διαγραμμένο", "Νέο" }, r.Lines.Select(l => l.Status));
        Assert.Contains(r.Lines[0].Changes, c => c.StartsWith("Επιφάνεια"));
        Assert.True(r.Lines[0].DataEffect > 0);
        Assert.Equal(r.Total, r.Lines.Sum(l => l.NewTax - l.OldTax) + r.PortfolioLevel);
        var text = TaxReconciliation.Report(r, "Βάση", "Νέα");
        Assert.Contains("Συμφωνία ΕΝΦΙΑ", text); Assert.Contains(r.RulesVersion, text);
    }

    [Fact]
    public void ReconciliationDoesNotTouchItsInputsAndFlagsMissingValues()
    {
        var incomplete = Flat("01000000001"); incomplete.ZonePrice = 0;
        var rows = new List<PropertyItem> { incomplete };
        var json = JsonSerializer.Serialize(rows);
        var r = TaxReconciliation.Compare(R(), rows, 2025, rows, 2026);
        Assert.Equal(json, JsonSerializer.Serialize(rows));
        Assert.Contains("τιμή ζώνης (βάση)", r.Lines[0].Missing);
        Assert.Contains(r.Uncertainties, u => u.Contains("ελλιπή στοιχεία"));
        Assert.Equal(0, r.DataEffect);
    }

    [Fact]
    public void ReconciliationKeepsDuplicateRowsAndSaysSo()
    {
        var rows = new List<PropertyItem> { Flat("01000000001"), Flat("01000000001", 50) };
        var r = TaxReconciliation.Compare(R(), rows, 2026, rows, 2026);
        Assert.Equal(2, r.Lines.Count);
        Assert.Contains(r.Uncertainties, u => u.Contains("ίδια ταυτότητα"));
        Assert.Equal(0, r.Total);
    }

    [Fact]
    public void ReconciliationRefusesUnsupportedYear() =>
        Assert.Throws<InvalidOperationException>(() => TaxReconciliation.Compare(R(), new List<PropertyItem> { Flat("01000000001") }, 2010, new List<PropertyItem>(), 2026));

    [Fact]
    public void ConsistencyReportsGapsAndUnexplainedChanges()
    {
        var changed = Flat("01000000001", 130);
        var decls = new[]
        {
            new E9Declaration { Year = 2023, Properties = new() { Flat("01000000001"), Flat("01000000002") } },
            new E9Declaration { Year = 2024, Properties = new() { Flat("01000000001") } },
            new E9Declaration { Year = 2025, Properties = new() { changed, Flat("01000000002") } }
        };
        var f = E9Consistency.Check(decls);
        Assert.Contains(f, x => x.Contains("01000000002") && x.Contains("2024"));
        Assert.Contains(f, x => x.Contains("01000000001") && x.Contains("χωρίς κωδικό μεταβολής"));
        changed.ChangeCode = "2";
        Assert.DoesNotContain(E9Consistency.Check(decls), x => x.Contains("χωρίς κωδικό μεταβολής"));
    }

    [Fact]
    public void EncryptedProjectRoundTripsAndRejectsWrongPassword()
    {
        var dir = Temp();
        try
        {
            var path = Path.Combine(dir, "a.enfia");
            var data = new ProjectData { Owner = "Δοκιμή Πελάτης", Afm = "094014201", Properties = new() { Flat("01000000001") } };
            ProjectFile.Save(path, data, "σωστός-κωδικός");
            var stored = File.ReadAllText(path);
            Assert.True(ProjectCrypto.IsEncrypted(stored));
            Assert.DoesNotContain("094014201", stored); Assert.DoesNotContain("Πελάτης", stored);
            Assert.Equal("094014201", ProjectFile.Load(path, "σωστός-κωδικός").Afm);
            Assert.Throws<CryptographicException>(() => ProjectFile.Load(path, "λάθος-κωδικός"));
            Assert.Throws<InvalidDataException>(() => ProjectFile.Load(path));
            var tampered = stored[..^8] + (stored[^8] == 'A' ? 'B' : 'A') + stored[^7..];
            Assert.ThrowsAny<Exception>(() => ProjectCrypto.Decrypt(tampered, "σωστός-κωδικός"));
            Assert.Throws<ArgumentException>(() => ProjectCrypto.Encrypt("{}", "short"));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void ScenariosAndEvidenceRaiseTheSchemaSoOlderVersionsRefuse()
    {
        Assert.Contains("\"SchemaVersion\": 1", ProjectFile.Serialize(new ProjectData { Properties = new() { Flat("01000000001") } }));
        var linked = Flat("01000000001"); linked.Evidence = new() { new EvidenceLink { Path = "x.pdf", Sha256 = "00" } };
        var json = ProjectFile.Serialize(new ProjectData { Properties = new() { linked }, Scenarios = new() { new Scenario { Name = "Α", Properties = new() { Flat("01000000001", 90) } } } });
        Assert.Contains("\"SchemaVersion\": 3", json);
        var back = ProjectFile.Deserialize(json);
        Assert.Equal("x.pdf", back.Properties[0].Evidence![0].Path);
        Assert.Equal(90, back.Scenarios[0].Properties[0].Area);
    }

    [Fact]
    public void EvidencePackListsHashesAndDetectsChangedDocuments()
    {
        var dir = Temp();
        try
        {
            var doc = Path.Combine(dir, "συμβόλαιο.pdf"); File.WriteAllText(doc, "original");
            var other = Path.Combine(dir, "άλλο.pdf"); File.WriteAllText(other, "before");
            var p = Flat("01000000001"); p.Evidence = new() { Evidence.Link(doc, 3, "τίτλος"), Evidence.Link(other, 0, "") };
            File.WriteAllText(other, "after");
            var data = new ProjectData { Owner = "Δοκιμή", Afm = "094014201", Properties = new() { p } };
            var zipPath = Path.Combine(dir, "pack.zip");
            var entries = EvidencePack.Export(zipPath, R(), data, 2026, includeDocuments: true, hideAfm: false);
            Assert.Equal(new[] { true, false }, entries.Select(e => e.Included));
            Assert.Equal("ΑΛΛΑΞΕ μετά τη σύνδεση", entries[1].State);
            Assert.Equal("original", File.ReadAllText(doc));
            using (var zip = ZipFile.OpenRead(zipPath))
            {
                Assert.Equal(new[] { "anafora.html", "synepeia-e9.txt", "eggrafa/συμβόλαιο.pdf", "eggrafa.json", "manifest.json" }, zip.Entries.Select(e => e.FullName));
                using var reader = new StreamReader(zip.GetEntry("manifest.json")!.Open());
                using var manifest = JsonDocument.Parse(reader.ReadToEnd());
                Assert.Equal(Evidence.Sha256(doc), manifest.RootElement.GetProperty("files").GetProperty("eggrafa/συμβόλαιο.pdf").GetString());
            }
            var hidden = Path.Combine(dir, "hidden.zip");
            EvidencePack.Export(hidden, R(), data, 2026, includeDocuments: false, hideAfm: true);
            using (var zip = ZipFile.OpenRead(hidden))
                foreach (var e in zip.Entries) { using var reader = new StreamReader(e.Open()); Assert.DoesNotContain("094014201", reader.ReadToEnd()); }
            Assert.Throws<InvalidOperationException>(() => EvidencePack.Export(hidden, R(), data, 2026, true, true));
            Assert.Empty(Directory.GetFiles(dir, "*.tmp"));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void NetworkEvidencePathsAreNeverOpened() =>
        Assert.Equal(EvidenceState.Missing, Evidence.Check(new EvidenceLink { Path = @"\\server\share\a.pdf", Sha256 = "00" }));

    [Fact]
    public void ImportReviewReportsDuplicatesButNotValuesTheFormNeverCarries()
    {
        var a = Flat("01000000001"); a.ZonePrice = 0; a.ObjectiveValue = 0;
        var d = new E9Declaration { Year = 2025, Properties = new() { a, Flat("01000000001") } };
        var f = E9YearsView.ImportFindings(new E9ImportResult(d, new()), R());
        Assert.Contains(f, x => x.Contains("01000000001") && x.Contains("2 φορές"));
        Assert.DoesNotContain(f, x => x.Contains("τιμή ζώνης"));
    }

    [Fact]
    public void AnalysisWindowBuildsWithItsFiveTabs()
    {
        Exception? failure = null; var tabs = 0;
        var thread = new Thread(() =>
        {
            try
            {
                var data = new ProjectData { Properties = new() { Flat("01000000001") } };
                var w = new AnalysisWindow(R(), () => data, data.Properties[0], 2026, data.Scenarios, data.Audit, () => { });
                tabs = ((System.Windows.Controls.TabControl)w.Content).Items.Count;
                w.Close();
            }
            catch (Exception ex) { failure = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA); thread.Start(); thread.Join();
        Assert.Null(failure);
        Assert.Equal(5, tabs);
    }
}
