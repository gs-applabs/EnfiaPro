using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

public class RulesRollbackTests : IDisposable
{
    readonly string dir = Directory.CreateTempSubdirectory("EnfiaRollback-").FullName;
    readonly string? previous = AiUpdate.BackupFolderOverride;
    public RulesRollbackTests() => AiUpdate.BackupFolderOverride = Path.Combine(dir, "backups");
    public void Dispose() { AiUpdate.BackupFolderOverride = previous; Directory.Delete(dir, true); }

    static string Rules(string v) => $"{{\"version\":\"{v}\"}}";
    string File_(string name, string content) { var p = Path.Combine(dir, name); File.WriteAllText(p, content); return p; }

    [Theory]
    [InlineData("2026.64.u10", "2026.64.u9")]
    [InlineData("2026.100", "2026.64")]
    [InlineData("2026.65", "2026.64.u1")]
    [InlineData("2026.64.u1", "2026.64")]
    public void CompareVersions_TreatsNumbersAsNumbers(string newer, string older)
    {
        Assert.True(RulesRepository.CompareRuleVersions(newer, older) > 0);
        Assert.True(RulesRepository.CompareRuleVersions(older, newer) < 0);
        Assert.Equal(0, RulesRepository.CompareRuleVersions(newer, newer));
    }

    [Fact] public void Rollback_RestoresBackup_AndCanItselfBeUndone()
    {
        var target = File_("rules.json", Rules("2026.64.u1"));
        var (first, _) = AiUpdate.Install(Rules("2026.64.u2"), File.ReadAllText(target), target);
        var (undo, _) = AiUpdate.Rollback(first, target, Path.Combine(dir, "none.json"));
        Assert.Equal("2026.64.u1", RulesRepository.ValidateRulesJson(File.ReadAllText(target)));
        Assert.Equal("2026.64.u2", RulesRepository.ValidateRulesJson(File.ReadAllText(undo)));
        Assert.Contains(first, AiUpdate.ListBackups());
        Assert.Empty(Directory.GetFiles(dir, "*.tmp", SearchOption.AllDirectories));
    }

    [Theory]
    [InlineData("{broken")]
    [InlineData("{\"enfiaEras\":[]}")]
    [InlineData("{\"version\":\"1\",\"version\":\"2\"}")]
    public void Rollback_RejectsInvalidBackup_WithoutTouchingRules(string content)
    {
        var target = File_("rules.json", Rules("2026.64"));
        var bad = File_("bad.json", content);
        Assert.ThrowsAny<Exception>(() => AiUpdate.Rollback(bad, target, Path.Combine(dir, "none.json")));
        Assert.Equal(Rules("2026.64"), File.ReadAllText(target));
        Assert.Empty(AiUpdate.ListBackups());
    }

    [Fact] public void Rollback_RefusesVersionThatBundledRulesWouldOverride()
    {
        var target = File_("rules.json", Rules("2026.65"));
        var bundled = File_("bundled.json", Rules("2026.64"));
        var old = File_("old.json", Rules("2026.63"));
        Assert.Throws<InvalidOperationException>(() => AiUpdate.Rollback(old, target, bundled));
        Assert.Equal(Rules("2026.65"), File.ReadAllText(target));
    }
}

