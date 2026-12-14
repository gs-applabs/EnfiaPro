using System.Windows;
using System.Windows.Controls;
using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

/// Κουμπί «Επαναφορά κανόνων»: τίποτα δεν αλλάζει χωρίς επιβεβαίωση.
public class RulesRestoreButtonTests : IDisposable
{
    readonly string dir = Directory.CreateTempSubdirectory("EnfiaRestoreUi-").FullName;
    readonly string? pb = AiUpdate.BackupFolderOverride, pu = RulesRepository.UserFileOverride;
    readonly string target, backup;
    const string Current = "{\"version\":\"2099.2\"}", Old = "{\"version\":\"2099.1\"}";

    public RulesRestoreButtonTests()
    {
        AiUpdate.BackupFolderOverride = Path.Combine(dir, "backups");
        RulesRepository.UserFileOverride = target = Path.Combine(dir, "rules.json");
        Directory.CreateDirectory(AiUpdate.BackupFolder);
        File.WriteAllText(target, Current);
        File.WriteAllText(backup = Path.Combine(AiUpdate.BackupFolder, "rules_20990101_000000_000.json"), Old);
    }
    public void Dispose() { AiUpdate.BackupFolderOverride = pb; RulesRepository.UserFileOverride = pu; Directory.Delete(dir, true); }

    static void Sta(Action act)
    {
        Exception? ex = null;
        var t = new Thread(() => { try { act(); } catch (Exception e) { ex = e; } }); t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join();
        Assert.True(ex == null, ex?.ToString());
    }

    [Fact] public void Declined_ChangesNothing() => Sta(() =>
    {
        int reloads = 0; string? asked = null;
        var w = new AiUpdateWindow(onInstalled: () => reloads++);
        Assert.Null(w.RestoreBackup(backup, q => { asked = q; return false; }));
        Assert.Contains("2099.1", asked); Assert.Contains("2099.2", asked);
        Assert.Equal(Current, File.ReadAllText(target)); Assert.Equal(0, reloads); Assert.Single(AiUpdate.ListBackups());
    });

    [Fact] public void Confirmed_RestoresReloads_AndKeepsUndoCopy() => Sta(() =>
    {
        int reloads = 0;
        var w = new AiUpdateWindow(onInstalled: () => reloads++);
        Assert.Null(w.RestoreBackup(backup, _ => true));
        Assert.Equal("2099.1", RulesRepository.ValidateRulesJson(File.ReadAllText(target)));
        Assert.Equal(1, reloads); Assert.Equal(2, AiUpdate.ListBackups().Count);
    });

    [Fact] public void BrokenBackup_ReportsError_WithoutAsking() => Sta(() =>
    {
        File.WriteAllText(backup, "{broken");
        var w = new AiUpdateWindow();
        Assert.NotNull(w.RestoreBackup(backup, _ => throw new Xunit.Sdk.XunitException("asked")));
        Assert.Equal(Current, File.ReadAllText(target));
    });
}
