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
}
