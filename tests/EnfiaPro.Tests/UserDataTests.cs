using System.IO;
using System.IO.Compression;
using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

[Collection("UserDataStatic")]
public class UserDataTests
{
    static string Tmp() => Path.Combine(Path.GetTempPath(), "enfia-ud-" + Guid.NewGuid().ToString("N"));

    [Fact] public void ExportThenImport_OnAnotherFolder_RestoresFilesAndSubfolders()
    {
        var a = Tmp(); var b = Tmp(); var zip = Tmp() + ".zip";
        try
        {
            UserData.FolderOverride = a; Directory.CreateDirectory(Path.Combine(a, "sources")); File.WriteAllText(Path.Combine(a, "settings.json"), "{\"x\":1}"); File.WriteAllText(Path.Combine(a, "sources", "doc.md"), "Ελληνικά κείμενο");
            File.WriteAllText(Path.Combine(a, "junk.tmp"), "tmp");
            Assert.Equal(2, UserData.Export(zip));
            UserData.FolderOverride = b; var (w, s) = UserData.Import(zip, false);
            Assert.Equal(2, w); Assert.Equal(0, s);
            Assert.Equal("Ελληνικά κείμενο", File.ReadAllText(Path.Combine(b, "sources", "doc.md"))); Assert.False(File.Exists(Path.Combine(b, "junk.tmp")));
        }
        finally { UserData.FolderOverride = null; foreach (var d in new[] { a, b }) try { Directory.Delete(d, true); } catch { } try { File.Delete(zip); } catch { } }
    }
    [Fact] public void Import_NoOverwrite_KeepsExisting_ThenOverwriteReplaces()
    {
        var a = Tmp(); var b = Tmp(); var zip = Tmp() + ".zip";
        try
        {
            UserData.FolderOverride = a; Directory.CreateDirectory(a); File.WriteAllText(Path.Combine(a, "settings.json"), "NEW"); UserData.Export(zip);
            UserData.FolderOverride = b; Directory.CreateDirectory(b); File.WriteAllText(Path.Combine(b, "settings.json"), "OLD");
            var (w, s) = UserData.Import(zip, false); Assert.Equal((0, 1), (w, s)); Assert.Equal("OLD", File.ReadAllText(Path.Combine(b, "settings.json")));
            UserData.Import(zip, true); Assert.Equal("NEW", File.ReadAllText(Path.Combine(b, "settings.json")));
        }
        finally { UserData.FolderOverride = null; foreach (var d in new[] { a, b }) try { Directory.Delete(d, true); } catch { } try { File.Delete(zip); } catch { } }
    }
    [Fact] public void Import_RejectsForeignZip_AndZipSlip()
    {
        var b = Tmp(); var foreign = Tmp() + ".zip"; var evil = Tmp() + ".zip";
        try
        {
            UserData.FolderOverride = b;
            using (var z = ZipFile.Open(foreign, ZipArchiveMode.Create)) z.CreateEntry("a.txt");
            Assert.Throws<InvalidOperationException>(() => UserData.Import(foreign, true));
            using (var z = ZipFile.Open(evil, ZipArchiveMode.Create)) { z.CreateEntry("_ENFIAPRO_BACKUP.txt"); using var w = new StreamWriter(z.CreateEntry("../evil.txt").Open()); w.Write("x"); }
            Assert.Throws<InvalidOperationException>(() => UserData.Import(evil, true));
            Assert.False(File.Exists(Path.Combine(Path.GetDirectoryName(b)!, "evil.txt")));
        }
        finally { UserData.FolderOverride = null; try { Directory.Delete(b, true); } catch { } try { File.Delete(foreign); File.Delete(evil); } catch { } }
    }
    [Fact] public void Export_WithoutFolder_Throws() { UserData.FolderOverride = Tmp(); try { Assert.Throws<InvalidOperationException>(() => UserData.Export(Tmp() + ".zip")); } finally { UserData.FolderOverride = null; } }
    [Fact] public void InvalidLaterEntryDoesNotOverwriteEarlierFile()
    {
        var b = Tmp(); var zip = Tmp() + ".zip";
        try
        {
            UserData.FolderOverride = b; Directory.CreateDirectory(b);
            var path = Path.Combine(b, "settings.json"); File.WriteAllText(path, "OLD");
            using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                z.CreateEntry("_ENFIAPRO_BACKUP.txt");
                using (var w = new StreamWriter(z.CreateEntry("settings.json").Open())) w.Write("NEW");
                using (var w = new StreamWriter(z.CreateEntry("../bad.txt").Open())) w.Write("bad");
            }
            Assert.Throws<InvalidOperationException>(() => UserData.Import(zip, true));
            Assert.Equal("OLD", File.ReadAllText(path));
        }
        finally { UserData.FolderOverride = null; try { Directory.Delete(b, true); } catch { } File.Delete(zip); }
    }

    [Fact] public void ExportInsideDataFolderRejectedWithoutDeletingExistingFile()
    {
        var b = Tmp();
        try
        {
            UserData.FolderOverride = b; Directory.CreateDirectory(b);
            var path = Path.Combine(b, "backup.zip"); File.WriteAllText(path, "OLD");
            Assert.Throws<InvalidOperationException>(() => UserData.Export(path));
            Assert.Equal("OLD", File.ReadAllText(path));
        }
        finally { UserData.FolderOverride = null; Directory.Delete(b, true); }
    }

    [Fact] public void DuplicateCaseInsensitiveArchivePathsRejectedBeforeRestore()
    {
        var b = Tmp(); var zip = Tmp() + ".zip";
        try
        {
            UserData.FolderOverride = b;
            using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                z.CreateEntry("_ENFIAPRO_BACKUP.txt");
                z.CreateEntry("settings.json"); z.CreateEntry("SETTINGS.JSON");
            }
            Assert.Throws<InvalidOperationException>(() => UserData.Import(zip, true));
            Assert.False(File.Exists(Path.Combine(b, "settings.json")));
        }
        finally { UserData.FolderOverride = null; try { Directory.Delete(b, true); } catch { } File.Delete(zip); }
    }
    [Fact]
    public void RestoreFailureRollsBackEarlierReplacement()
    {
        var b = Tmp(); var zip = Tmp() + ".zip";
        try
        {
            UserData.FolderOverride = b; Directory.CreateDirectory(b);
            var first = Path.Combine(b, "first.txt"); var second = Path.Combine(b, "second.txt");
            File.WriteAllText(first, "old-first"); File.WriteAllText(second, "old-second");
            using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                z.CreateEntry("_ENFIAPRO_BACKUP.txt");
                using (var w = new StreamWriter(z.CreateEntry("first.txt").Open())) w.Write("new-first");
                using (var w = new StreamWriter(z.CreateEntry("second.txt").Open())) w.Write("new-second");
            }
            using (var locked = new FileStream(second, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var error = Record.Exception(() => UserData.Import(zip, true));
                Assert.True(error is IOException or UnauthorizedAccessException, error?.ToString());
                Assert.Equal("old-first", File.ReadAllText(first));
            }
            Assert.Equal("old-second", File.ReadAllText(second));
        }
        finally { UserData.FolderOverride = null; try { Directory.Delete(b, true); } catch { } File.Delete(zip); }
    }

    [Fact]
    public void InterruptedRestoreRecoversReplacedAndNewFilesButNotUnattempted()
    {
        var root = Tmp(); var stage = UserData.RestoreStage(root);
        try
        {
            UserData.FolderOverride = root;
            Directory.CreateDirectory(root); Directory.CreateDirectory(stage);
            File.WriteAllText(Path.Combine(root, "first.txt"), "new");
            File.WriteAllText(Path.Combine(root, "created.txt"), "new");
            File.WriteAllText(Path.Combine(root, "untouched.txt"), "current");
            File.WriteAllText(Path.Combine(stage, "0.old"), "old");
            File.WriteAllText(Path.Combine(stage, "2.old"), "previous");
            File.WriteAllText(Path.Combine(stage, "journal.json"), System.Text.Json.JsonSerializer.Serialize(new[]
            {
                new UserData.RestoreEntry("first.txt", true),
                new UserData.RestoreEntry("created.txt", false),
                new UserData.RestoreEntry("untouched.txt", true)
            }));
            File.WriteAllText(Path.Combine(stage, "0.intent"), "1");
            File.WriteAllText(Path.Combine(stage, "1.intent"), "1");
            UserData.RecoverPendingRestore();
            UserData.RecoverPendingRestore();
            Assert.Equal("old", File.ReadAllText(Path.Combine(root, "first.txt")));
            Assert.False(File.Exists(Path.Combine(root, "created.txt")));
            Assert.Equal("current", File.ReadAllText(Path.Combine(root, "untouched.txt")));
            Assert.False(Directory.Exists(stage));
        }
        finally { UserData.FolderOverride = null; if (Directory.Exists(root)) Directory.Delete(root, true); if (Directory.Exists(stage)) Directory.Delete(stage, true); }
    }

    [Fact]
    public void CommittedRestoreIsNotRolledBackOnRestart()
    {
        var root = Tmp(); var stage = UserData.RestoreStage(root);
        try
        {
            UserData.FolderOverride = root;
            Directory.CreateDirectory(root); Directory.CreateDirectory(stage);
            File.WriteAllText(Path.Combine(root, "first.txt"), "new");
            File.WriteAllText(Path.Combine(stage, "0.old"), "old");
            File.WriteAllText(Path.Combine(stage, "journal.json"), System.Text.Json.JsonSerializer.Serialize(new[] { new UserData.RestoreEntry("first.txt", true) }));
            File.WriteAllText(Path.Combine(stage, "0.intent"), "1");
            File.WriteAllText(Path.Combine(stage, "committed"), "1");
            UserData.RecoverPendingRestore();
            Assert.Equal("new", File.ReadAllText(Path.Combine(root, "first.txt")));
            Assert.False(Directory.Exists(stage));
        }
        finally { UserData.FolderOverride = null; if (Directory.Exists(root)) Directory.Delete(root, true); if (Directory.Exists(stage)) Directory.Delete(stage, true); }
    }

    [Fact]
    public void MissingOriginalFailsClosedBeforeChangingAnyDestination()
    {
        var root = Tmp(); var stage = UserData.RestoreStage(root);
        try
        {
            UserData.FolderOverride = root;
            Directory.CreateDirectory(root); Directory.CreateDirectory(stage);
            File.WriteAllText(Path.Combine(root, "first.txt"), "new");
            File.WriteAllText(Path.Combine(root, "second.txt"), "new2");
            File.WriteAllText(Path.Combine(stage, "1.old"), "old2");
            File.WriteAllText(Path.Combine(stage, "journal.json"), System.Text.Json.JsonSerializer.Serialize(new[]
            {
                new UserData.RestoreEntry("first.txt", true), new UserData.RestoreEntry("second.txt", true)
            }));
            File.WriteAllText(Path.Combine(stage, "0.intent"), "1");
            File.WriteAllText(Path.Combine(stage, "1.intent"), "1");
            Assert.Throws<InvalidDataException>(() => UserData.RecoverPendingRestore());
            Assert.Equal("new", File.ReadAllText(Path.Combine(root, "first.txt")));
            Assert.Equal("new2", File.ReadAllText(Path.Combine(root, "second.txt")));
            Assert.True(Directory.Exists(stage));
        }
        finally { UserData.FolderOverride = null; if (Directory.Exists(root)) Directory.Delete(root, true); if (Directory.Exists(stage)) Directory.Delete(stage, true); }
    }

    [Fact]
    public void RecoveryRejectsTraversalInJournal()
    {
        var root = Tmp(); var stage = UserData.RestoreStage(root);
        try
        {
            UserData.FolderOverride = root; Directory.CreateDirectory(stage);
            File.WriteAllText(Path.Combine(stage, "journal.json"), System.Text.Json.JsonSerializer.Serialize(new[] { new UserData.RestoreEntry("../outside.txt", false) }));
            File.WriteAllText(Path.Combine(stage, "0.intent"), "1");
            Assert.Throws<InvalidOperationException>(() => UserData.RecoverPendingRestore());
            Assert.True(Directory.Exists(stage));
        }
        finally { UserData.FolderOverride = null; if (Directory.Exists(root)) Directory.Delete(root, true); if (Directory.Exists(stage)) Directory.Delete(stage, true); }
    }
}
