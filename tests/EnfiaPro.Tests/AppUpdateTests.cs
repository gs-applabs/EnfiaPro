using System.Net;
using System.Security.Cryptography;
using System.Text;
using EnfiaPro.Services;
namespace EnfiaPro.Tests;

/// Ενημέρωση της ίδιας της εφαρμογής (3.0.0): τοπικός mock server (127.0.0.1) και προσωρινοί φάκελοι — ποτέ πραγματικό δίκτυο, registry ή δεδομένα χρήστη.
public class AppUpdateTests : IDisposable
{
    readonly string dir = Path.Combine(Path.GetTempPath(), "EnfiaProTests-upd-" + Guid.NewGuid().ToString("N"));
    readonly byte[] payload = Encoding.UTF8.GetBytes("MZ-not-a-real-installer-" + Guid.NewGuid());
    public AppUpdateTests() { Directory.CreateDirectory(dir); AppUpdateService.UpdateDirOverride = Path.Combine(dir, "update"); }
    public void Dispose() { try { Directory.Delete(dir, true); } catch { } }
    static string Sha(byte[] b) => Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant();

    sealed class Mock : IDisposable
    {
        readonly HttpListener l = new(); public string Base { get; } = "";
        public Dictionary<string, (int code, byte[] body)> Routes = new();
        public int Hits;
        public Mock()
        {
            for (int port = 20000 + Random.Shared.Next(20000); ; port++)
            { try { l.Prefixes.Clear(); l.Prefixes.Add($"http://127.0.0.1:{port}/"); l.Start(); Base = $"http://127.0.0.1:{port}/"; break; } catch (HttpListenerException) { } }
            _ = Task.Run(async () =>
            {
                while (l.IsListening)
                {
                    HttpListenerContext c; try { c = await l.GetContextAsync(); } catch { break; }
                    Interlocked.Increment(ref Hits);
                    var key = c.Request.Url!.AbsolutePath; var (code, body) = Routes.TryGetValue(key, out var r) ? r : (404, Array.Empty<byte>());
                    c.Response.StatusCode = code; c.Response.ContentLength64 = body.Length; await c.Response.OutputStream.WriteAsync(body); c.Response.Close();
                }
            });
        }
        public void Dispose() { try { l.Stop(); l.Close(); } catch { } }
    }
    static byte[] B(string s) => Encoding.UTF8.GetBytes(s);
    static string Manifest(string ver, string url, string? sha, string notes = "τι νέο") => "{\"version\":\"" + ver + "\",\"url\":\"" + url.Replace("\\", "\\\\") + "\"" + (sha != null ? ",\"sha256\":\"" + sha + "\"" : "") + ",\"notes\":\"" + notes + "\"}";
    static Task<UpdateCheckResult> Check(string src, string cur = "3.0.0", string? skipped = null, bool manual = true, DateTime? ok = null, DateTime? att = null)
        => AppUpdateService.CheckAsync(src, cur, skipped, manual, ok ?? DateTime.MinValue, att ?? DateTime.MinValue, DateTime.UtcNow);

    static string Official(string url, string digest) => System.Text.Json.JsonSerializer.Serialize(new
    {
        draft = false, prerelease = false, tag_name = "v3.2.0", body = "notes",
        assets = new[] { new { name = "EnfiaPro-Setup-3.2.0.exe", browser_download_url = url, size = 1234, digest } }
    });

    [Fact]
    public void OfficialRelease_ExactInstallerAndDigestRequired()
    {
        const string url = "https://github.com/gs-applabs/EnfiaPro/releases/download/v3.2.0/EnfiaPro-Setup-3.2.0.exe";
        string digest = "sha256:" + new string('a',64);
        var good = AppUpdateService.ParseOfficialRelease(Official(url,digest));
        Assert.True(good.CanInstall);
        Assert.Equal(url,good.Url);
        Assert.Equal("https://github.com/gs-applabs/EnfiaPro/releases/tag/v3.2.0",good.OfficialReleasePage);
        foreach (var bad in new[] { Official(url,""), Official(url.Replace("v3.2.0","v3.1.0"),digest), Official(url+"?other=1",digest) })
        {
            var offer = AppUpdateService.ParseOfficialRelease(bad);
            Assert.False(offer.CanInstall);
            Assert.Equal("",offer.Url);
            Assert.Equal(good.OfficialReleasePage,offer.OfficialReleasePage);
        }
    }

    [Fact]
    public void OfficialRelease_DuplicateMetadataRefused()
    {
        const string url = "https://github.com/gs-applabs/EnfiaPro/releases/download/v3.2.0/EnfiaPro-Setup-3.2.0.exe";
        var json = Official(url,"sha256:"+new string('a',64));
        Assert.Throws<UpdateException>(() => AppUpdateService.ParseOfficialRelease(json.Replace("\"draft\":false","\"draft\":true,\"draft\":false")));
    }

    // ---------- πηγή ----------
    [Fact] public void Source_Empty_IsNotConfigured() => Assert.Equal(AppUpdateService.SourceKind.None, AppUpdateService.Classify("  ", out _));
    [Theory] [InlineData("http://example.com/m.json")] [InlineData("ftp://example.com/m.json")] [InlineData("manifest.json")] [InlineData("javascript:alert(1)")]
    public void Source_Unsafe_IsRejected(string s) => Assert.Throws<UpdateException>(() => AppUpdateService.Classify(s, out _));
    [Theory] [InlineData("https://example.com/m.json", AppUpdateService.SourceKind.Remote)] [InlineData("http://127.0.0.1:5000/m.json", AppUpdateService.SourceKind.Remote)]
    [InlineData(@"\\server\share\m.json", AppUpdateService.SourceKind.Local)] [InlineData(@"C:\x\m.json", AppUpdateService.SourceKind.Local)] [InlineData("file:///C:/x/m.json", AppUpdateService.SourceKind.Local)]
    public void Source_Valid(string s, AppUpdateService.SourceKind k) => Assert.Equal(k, AppUpdateService.Classify(s, out _));

    // ---------- manifest ----------
    [Fact] public void Manifest_Valid_ParsesAllFields()
    {
        var m = AppUpdateService.ParseManifest(Manifest("3.0.1", "https://h.example/EnfiaPro-Setup-3.0.1.exe", new string('A', 64)), "https://h.example/m.json", AppUpdateService.SourceKind.Remote);
        Assert.Equal("3.0.1", m.Version); Assert.Equal("https://h.example/EnfiaPro-Setup-3.0.1.exe", m.Url); Assert.Equal(new string('a', 64), m.Sha256); Assert.Equal("τι νέο", m.Notes);
    }
    [Theory] [InlineData("not json")] [InlineData("[1,2]")] [InlineData("{}")] [InlineData("{\"version\":\"abc\",\"url\":\"https://x/y.exe\"}")] [InlineData("{\"version\":\"3.0.1\"}")]
    [InlineData("{\"version\":\"3.0.1\",\"url\":\"https://x/y.exe\",\"sha256\":\"123\"}")] [InlineData("{\"version\":\"3.0.1\",\"url\":\"http://evil.example/y.exe\"}")]
    public void Manifest_Bad_Throws(string json) => Assert.Throws<UpdateException>(() => AppUpdateService.ParseManifest(json, "https://h.example/m.json", AppUpdateService.SourceKind.Remote));
    [Fact] public void Manifest_RemoteCannotPointToLocalFile()
    {
        Assert.Throws<UpdateException>(() => AppUpdateService.ParseManifest(Manifest("3.0.1", @"C:\Windows\System32\cmd.exe", null), "https://h.example/m.json", AppUpdateService.SourceKind.Remote));
        Assert.Throws<UpdateException>(() => AppUpdateService.ParseManifest(Manifest("3.0.1", @"\\evil\share\x.exe", null), "https://h.example/m.json", AppUpdateService.SourceKind.Remote));
    }
    [Fact] public void Manifest_RelativeUrl_ResolvedAgainstSource()
    {
        var r = AppUpdateService.ParseManifest(Manifest("3.0.1", "EnfiaPro-Setup-3.0.1.exe", null), "https://h.example/dir/m.json", AppUpdateService.SourceKind.Remote);
        Assert.Equal("https://h.example/dir/EnfiaPro-Setup-3.0.1.exe", r.Url);
        var l = AppUpdateService.ParseManifest(Manifest("3.0.1", "EnfiaPro-Setup-3.0.1.exe", null), @"C:\share\m.json", AppUpdateService.SourceKind.Local);
        Assert.Equal(@"C:\share\EnfiaPro-Setup-3.0.1.exe", l.Url);
    }
    [Fact] public void Version_Parsing() { Assert.Equal(new Version(3, 0, 1), AppUpdateService.ParseVersion("v3.0.1")); Assert.Null(AppUpdateService.ParseVersion("3.0")); Assert.Null(AppUpdateService.ParseVersion("3.0.1-beta")); }

    // ---------- έλεγχος με mock server ----------
    [Fact] public async Task Check_NotConfigured() => Assert.Equal(UpdateStatus.NotConfigured, (await Check("")).Status);
    [Fact] public async Task Check_NewerVersion_IsAvailable()
    {
        using var s = new Mock(); s.Routes["/m.json"] = (200, B(Manifest("3.0.1", s.Base + "x.exe", Sha(payload))));
        var r = await Check(s.Base + "m.json"); Assert.Equal(UpdateStatus.Available, r.Status); Assert.Equal("3.0.1", r.Manifest!.Version);
    }
    [Theory] [InlineData("3.0.0")] [InlineData("2.9.9")]
    public async Task Check_SameOrOlder_IsUpToDate(string remote)
    {
        using var s = new Mock(); s.Routes["/m.json"] = (200, B(Manifest(remote, s.Base + "x.exe", Sha(payload))));
        Assert.Equal(UpdateStatus.UpToDate, (await Check(s.Base + "m.json")).Status);
    }
    [Fact] public async Task Check_BadJson_IsErrorNotException()
    {
        using var s = new Mock(); s.Routes["/m.json"] = (200, B("{oops"));
        var r = await Check(s.Base + "m.json"); Assert.Equal(UpdateStatus.Error, r.Status); Assert.Contains("JSON", r.Message);
    }
    [Fact] public async Task Check_Http404_IsError()
    {
        using var s = new Mock(); var r = await Check(s.Base + "missing.json"); Assert.Equal(UpdateStatus.Error, r.Status); Assert.Contains("404", r.Message);
    }
    [Fact] public async Task Check_NoNetwork_IsErrorNotException()
    {
        string dead; using (var s = new Mock()) dead = s.Base;   // ο server έκλεισε → η θύρα δεν ακούει
        var r = await Check(dead + "m.json"); Assert.Equal(UpdateStatus.Error, r.Status); Assert.False(string.IsNullOrWhiteSpace(r.Message));
    }
    [Fact] public async Task Check_OversizedManifest_IsError()
    {
        using var s = new Mock(); s.Routes["/m.json"] = (200, new byte[200_000]);
        Assert.Equal(UpdateStatus.Error, (await Check(s.Base + "m.json")).Status);
    }
    [Fact] public async Task Check_SkippedVersion_OnlyAutoRespects()
    {
        using var s = new Mock(); s.Routes["/m.json"] = (200, B(Manifest("3.0.1", s.Base + "x.exe", Sha(payload))));
        Assert.Equal(UpdateStatus.SkippedByUser, (await Check(s.Base + "m.json", skipped: "3.0.1", manual: false)).Status);
        Assert.Equal(UpdateStatus.Available, (await Check(s.Base + "m.json", skipped: "3.0.1", manual: true)).Status);
        Assert.Equal(UpdateStatus.Available, (await Check(s.Base + "m.json", skipped: "3.0.0", manual: false)).Status);   // η παράλειψη ισχύει μόνο για ΑΥΤΗ την έκδοση
    }
    [Fact] public async Task Check_AutoIsThrottled_ManualIsNot()
    {
        using var s = new Mock(); s.Routes["/m.json"] = (200, B(Manifest("3.0.1", s.Base + "x.exe", Sha(payload))));
        var recent = DateTime.UtcNow.AddMinutes(-5);
        Assert.Equal(UpdateStatus.Throttled, (await Check(s.Base + "m.json", manual: false, ok: recent, att: recent)).Status); Assert.Equal(0, s.Hits);
        Assert.Equal(UpdateStatus.Available, (await Check(s.Base + "m.json", manual: true, ok: recent, att: recent)).Status);
    }
    [Fact] public void Throttle_Rules()
    {
        var n = DateTime.UtcNow;
        Assert.True(AppUpdateService.ShouldAutoCheck(DateTime.MinValue, DateTime.MinValue, n));
        Assert.False(AppUpdateService.ShouldAutoCheck(n.AddHours(-23), n.AddHours(-23), n));
        Assert.True(AppUpdateService.ShouldAutoCheck(n.AddHours(-25), n.AddHours(-25), n));
        Assert.False(AppUpdateService.ShouldAutoCheck(n.AddDays(-3), n.AddMinutes(-10), n));   // πρόσφατη αποτυχημένη προσπάθεια → όχι ξανά αμέσως
        Assert.True(AppUpdateService.ShouldAutoCheck(n.AddDays(-3), n.AddHours(-2), n));
    }
    [Fact] public async Task Check_LocalManifestFile_Works()
    {
        var f = Path.Combine(dir, "m.json"); File.WriteAllText(f, Manifest("3.1.0", "EnfiaPro-Setup-3.1.0.exe", Sha(payload)));
        var r = await Check(f); Assert.Equal(UpdateStatus.Available, r.Status); Assert.Equal(Path.Combine(dir, "EnfiaPro-Setup-3.1.0.exe"), r.Manifest!.Url);
        Assert.Equal(UpdateStatus.Error, (await Check(Path.Combine(dir, "nope.json"))).Status);
    }

    // ---------- λήψη και επαλήθευση ----------
    [Fact] public async Task Download_ValidHash_ReturnsVerifiedInstaller()
    {
        using var s = new Mock(); s.Routes["/x.exe"] = (200, payload);
        var prog = new List<int>();
        using var v = await AppUpdateService.DownloadAndVerifyAsync(new("3.0.1", s.Base + "x.exe", Sha(payload), ""), new Progress<int>(prog.Add));
        Assert.True(File.Exists(v.Path)); Assert.Equal(SignatureState.Unsigned, v.Signature);
        Assert.StartsWith(AppUpdateService.UpdateDir, v.Path);
        Assert.ThrowsAny<IOException>(() => File.WriteAllBytes(v.Path, new byte[] { 1 }));   // το αρχείο είναι κλειδωμένο μέχρι την εκτέλεση (TOCTOU)
    }
    [Fact] public async Task Download_WrongHash_Throws_AndLeavesNothing()
    {
        using var s = new Mock(); s.Routes["/x.exe"] = (200, payload);
        await Assert.ThrowsAsync<HashMismatchException>(() => AppUpdateService.DownloadAndVerifyAsync(new("3.0.1", s.Base + "x.exe", Sha(B("άλλο")), "")));
        Assert.Empty(Directory.GetFiles(AppUpdateService.UpdateDir));
    }
    [Fact] public async Task Download_TamperedFile_Rejected()
    {
        using var s = new Mock(); var good = Sha(payload); var bad = (byte[])payload.Clone(); bad[5] ^= 1; s.Routes["/x.exe"] = (200, bad);
        await Assert.ThrowsAsync<HashMismatchException>(() => AppUpdateService.DownloadAndVerifyAsync(new("3.0.1", s.Base + "x.exe", good, "")));
    }
    [Fact] public async Task Download_HashFromSidecarFile()
    {
        using var s = new Mock(); s.Routes["/x.exe"] = (200, payload); s.Routes["/x.exe.sha256"] = (200, B(Sha(payload).ToUpperInvariant() + " *x.exe\r\n"));
        using var v = await AppUpdateService.DownloadAndVerifyAsync(new("3.0.1", s.Base + "x.exe", "", "")); Assert.True(File.Exists(v.Path));
    }
    [Fact] public async Task Download_SidecarWrongHash_Rejected()
    {
        using var s = new Mock(); s.Routes["/x.exe"] = (200, payload); s.Routes["/x.exe.sha256"] = (200, B(Sha(B("x"))));
        await Assert.ThrowsAsync<HashMismatchException>(() => AppUpdateService.DownloadAndVerifyAsync(new("3.0.1", s.Base + "x.exe", "", "")));
    }
    [Fact] public async Task Download_NoHashAnywhere_Refused_BeforeDownloading()
    {
        using var s = new Mock(); s.Routes["/x.exe"] = (200, payload);
        var ex = await Assert.ThrowsAsync<UpdateException>(() => AppUpdateService.DownloadAndVerifyAsync(new("3.0.1", s.Base + "x.exe", "", ""))); Assert.Contains("SHA-256", ex.Message);
        Assert.Equal(1, s.Hits);   // μόνο η αναζήτηση του .sha256 — ο installer ούτε κατέβηκε
    }
    [Fact] public async Task Download_ServerError_Throws()
    {
        using var s = new Mock();
        await Assert.ThrowsAsync<UpdateException>(() => AppUpdateService.DownloadAndVerifyAsync(new("3.0.1", s.Base + "x.exe", Sha(payload), "")));
    }
    [Fact] public async Task Download_LocalSharedFolder_Works()
    {
        var f = Path.Combine(dir, "EnfiaPro-Setup-3.0.1.exe"); File.WriteAllBytes(f, payload);
        using (var v = await AppUpdateService.DownloadAndVerifyAsync(new("3.0.1", f, Sha(payload), ""))) Assert.NotEqual(f, v.Path);
        await Assert.ThrowsAsync<HashMismatchException>(() => AppUpdateService.DownloadAndVerifyAsync(new("3.0.1", f, Sha(B("x")), "")));
    }
    [Fact] public void Authenticode_NeverInvalidForSystemFile_UnsignedForPlainFile()
    {
        var notepad = Path.Combine(Environment.SystemDirectory, "notepad.exe");
        if (File.Exists(notepad)) Assert.NotEqual(SignatureState.Invalid, Authenticode.Verify(notepad));
        var f = Path.Combine(dir, "plain.exe"); File.WriteAllBytes(f, payload); Assert.Equal(SignatureState.Unsigned, Authenticode.Verify(f));
    }
    [Fact] public async Task Download_SignedButTampered_Rejected()
    {   // υπογεγραμμένο αρχείο με αλλαγμένο byte: το hash «ταιριάζει» (ο εκδότης το δημοσίευσε) αλλά η υπογραφή είναι άκυρη → απόρριψη
        var src = Path.Combine(Environment.SystemDirectory, "where.exe"); if (!File.Exists(src) || Authenticode.Verify(src) != SignatureState.Trusted) return;
        var bytes = File.ReadAllBytes(src); var tampered = (byte[])bytes.Clone(); tampered[tampered.Length / 2] ^= 0xFF;
        var copy = Path.Combine(dir, "t.exe"); File.WriteAllBytes(copy, tampered);
        if (Authenticode.Verify(copy) != SignatureState.Invalid) return;   // αν η υπογραφή είναι μέσω καταλόγου, δεν μπορεί να δοκιμαστεί εδώ
        await Assert.ThrowsAsync<UpdateException>(() => AppUpdateService.DownloadAndVerifyAsync(new("3.0.1", copy, Sha(tampered), "")));
        Assert.Empty(Directory.GetFiles(AppUpdateService.UpdateDir));
    }

    // ---------- εκτέλεση / log ----------
    [Fact] public void InstallerArguments_NoPowerShellNoBypass()
    {
        var a = AppUpdateService.InstallerArguments;
        Assert.Contains("/CLOSEAPPLICATIONS", a); Assert.Contains("/RELAUNCH=1", a); Assert.Contains("/SILENT", a); Assert.DoesNotContain("/VERYSILENT", a);
        Assert.DoesNotContain("Bypass", a, StringComparison.OrdinalIgnoreCase); Assert.DoesNotContain("powershell", a, StringComparison.OrdinalIgnoreCase);
    }
    [Fact] public void Installer_Script_HasRelaunchAndRestartManager()
    {
        var iss = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "installer", "EnfiaPro.iss"));
        Assert.Contains("CloseApplications=yes", iss); Assert.Contains("RELAUNCH", iss); Assert.Contains("runasoriginaluser", iss); Assert.Contains("PrivilegesRequired=admin", iss);
    }
    [Fact] public void Log_FailedOrUnfinished_ShownOnce_SuccessDeleted()
    {
        Directory.CreateDirectory(AppUpdateService.UpdateDir); File.Delete(AppUpdateService.LogFile);
        AppUpdateService.AppendLog("started", "3.0.0", "3.0.1", "x|y");
        var e = AppUpdateService.ReadLastLog(); Assert.Equal("started", e!.State); Assert.Equal("3.0.1", e.To);
        var msg = AppUpdateService.ConsumeLastUpdateOutcome("3.0.0"); Assert.NotNull(msg); Assert.Contains("3.0.1", msg);
        Assert.Null(AppUpdateService.ConsumeLastUpdateOutcome("3.0.0"));            // εμφανίζεται μία φορά
        AppUpdateService.AppendLog("started", "3.0.0", "3.0.1", "ok");
        Assert.Null(AppUpdateService.ConsumeLastUpdateOutcome("3.0.1")); Assert.False(File.Exists(AppUpdateService.LogFile));   // επιτυχία: καθαρίζει
        AppUpdateService.AppendLog("failed", "3.0.0", "3.0.2", "UAC refused (1223)");
        Assert.Contains("UAC", AppUpdateService.ConsumeLastUpdateOutcome("3.0.0"));
    }
    [Fact] public void Settings_DefaultsAreDisabled()
    {
        var s = new AppSettings(); Assert.Equal("", s.AppUpdateSource); Assert.False(s.AppUpdateAuto);
    }
    [Fact]
    public void CustomManifestRejectsAmbiguousFieldsAndCredentials()
    {
        Assert.Throws<UpdateException>(() => AppUpdateService.ParseManifest("{\"version\":\"3.0.1\",\"Version\":\"3.0.2\",\"url\":\"https://example.com/x.exe\"}", "https://example.com/m.json", AppUpdateService.SourceKind.Remote));
        Assert.Throws<UpdateException>(() => AppUpdateService.Classify("https://user:password@example.com/m.json", out _));
        Assert.Null(AppUpdateService.ParseVersion("٣.٠.١"));
    }

    [Fact]
    public async Task InstallerRejectsUnsafeVersionAndInvalidHashBeforeIo()
    {
        await Assert.ThrowsAsync<UpdateException>(() => AppUpdateService.DownloadAndVerifyAsync(new("../escape", "https://example.com/x.exe", Sha(payload), "")));
        await Assert.ThrowsAsync<UpdateException>(() => AppUpdateService.DownloadAndVerifyAsync(new("3.0.1", "https://example.com/x.exe", "invalid", "")));
        Assert.False(Directory.Exists(AppUpdateService.UpdateDir));
    }

    [Fact]
    public async Task FailedConcurrentDownloadDoesNotDeleteVerifiedInstaller()
    {
        var path = Path.Combine(dir, "source.exe"); File.WriteAllBytes(path, payload);
        using var first = await AppUpdateService.DownloadAndVerifyAsync(new("3.0.1", path, Sha(payload), ""));
        await Assert.ThrowsAsync<HashMismatchException>(() => AppUpdateService.DownloadAndVerifyAsync(new("3.0.1", path, Sha(B("different")), "")));
        Assert.True(File.Exists(first.Path));
        Assert.Equal(payload, File.ReadAllBytes(first.Path));
    }
}
