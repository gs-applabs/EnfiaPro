using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace EnfiaPro.Services;

/// Ενημέρωση της ΙΔΙΑΣ της εφαρμογής (όχι των κανόνων νομοθεσίας — γι' αυτό υπάρχει το RulesRepository).
/// Η πηγή είναι ΡΥΘΜΙΖΟΜΕΝΗ από τον χρήστη (manifest JSON: URL https, κοινόχρηστος φάκελος/UNC ή τοπικό αρχείο)· το αποθετήριο είναι ιδιωτικό και
/// στην εφαρμογή δεν υπάρχει ΚΑΝΕΝΑ token. Χωρίς ρυθμισμένη πηγή ο μηχανισμός είναι ανενεργός.
/// Ροή: manifest → σύγκριση εκδόσεων → λήψη σε προσωρινό φάκελο → SHA-256 → (αν υπογεγραμμένο) WinVerifyTrust → εκτέλεση με UAC.
/// Δεν χρησιμοποιείται PowerShell, ούτε -ExecutionPolicy Bypass· τον installer τον ξεκινά η ίδια η εφαρμογή.
public enum UpdateStatus { NotConfigured, Throttled, UpToDate, Available, SkippedByUser, Error }

public record UpdateManifest(string Version, string Url, string Sha256, string Notes)
{
    public string? OfficialReleasePage { get; init; }
    public bool CanInstall => OfficialReleasePage == null || (!string.IsNullOrEmpty(Url) && Regex.IsMatch(Sha256, @"\A[0-9a-fA-F]{64}\z"));
}
public record UpdateCheckResult(UpdateStatus Status, string Message, UpdateManifest? Manifest = null);

public class UpdateException : Exception { public UpdateException(string m, Exception? inner = null) : base(m, inner) { } }
/// Το hash δεν ταιριάζει — ο installer ΔΕΝ εκτελείται και το αρχείο διαγράφεται.
public class HashMismatchException : UpdateException { public HashMismatchException(string expected, string actual) : base($"Αποτυχία ελέγχου SHA-256 (αναμενόμενο {expected[..12]}…, βρέθηκε {actual[..12]}…). Ο installer ΔΕΝ εκτελέστηκε.") { } }

public enum SignatureState { Trusted, Unsigned, Invalid }

/// Επαληθευμένος installer· κρατά ανοιχτό handle (μόνο ανάγνωση, FileShare.Read) ώστε το αρχείο να μην αλλάξει μεταξύ ελέγχου και εκτέλεσης (TOCTOU).
public sealed class VerifiedInstaller : IDisposable
{
    public string Path { get; }
    public string Version { get; }
    public SignatureState Signature { get; }
    readonly FileStream handle;
    internal VerifiedInstaller(string path, string version, SignatureState sig, FileStream h) { Path = path; Version = version; Signature = sig; handle = h; }
    public void Dispose() { try { handle.Dispose(); } catch { } }
}

public static class AppUpdateService
{
    public const string OfficialSource = "https://api.github.com/repos/gs-applabs/EnfiaPro/releases/latest";
    public const long MaxManifestBytes = 64 * 1024;
    public const long MaxInstallerBytes = 300L * 1024 * 1024;
    public static readonly TimeSpan AutoInterval = TimeSpan.FromHours(24);
    public static readonly TimeSpan RetryAfterFailure = TimeSpan.FromHours(1);

    /// Για τα τεστ: αντικαθιστά τον φάκελο %LOCALAPPDATA%\EnfiaPro\update (ποτέ τα πραγματικά δεδομένα του χρήστη).
    public static string? UpdateDirOverride;
    public static string UpdateDir => UpdateDirOverride ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EnfiaPro", "update");
    public static string LogFile => Path.Combine(UpdateDir, "last-update.log");

    // ---------------- πηγή ----------------
    public enum SourceKind { None, Remote, Local }
    static bool IsLoopback(Uri u) => u.IsLoopback;
    static bool IsAllowedRemote(Uri u) => string.IsNullOrEmpty(u.UserInfo) && (u.Scheme == Uri.UriSchemeHttps || (u.Scheme == Uri.UriSchemeHttp && IsLoopback(u)));

    /// Ταξινομεί την ρύθμιση: https:// (ή http://127.0.0.1 για δοκιμές) = Remote· file://, UNC ή τοπική διαδρομή = Local· αλλιώς άκυρο (εξαίρεση).
    public static SourceKind Classify(string? source, out string normalized)
    {
        normalized = (source ?? "").Trim().Trim('"');
        if (normalized == "") return SourceKind.None;
        if (Uri.TryCreate(normalized, UriKind.Absolute, out var u) && !normalized.StartsWith("\\\\") && !(normalized.Length > 1 && normalized[1] == ':'))
        {
            if (u.Scheme == Uri.UriSchemeFile) { normalized = u.LocalPath; return SourceKind.Local; }
            if (IsAllowedRemote(u)) { normalized = u.AbsoluteUri; return SourceKind.Remote; }
            throw new UpdateException(u.Scheme == Uri.UriSchemeHttp ? "Η πηγή ενημερώσεων πρέπει να είναι https:// (το απλό http δεν επιτρέπεται)." : "Μη υποστηριζόμενο πρωτόκολλο πηγής ενημερώσεων: " + u.Scheme);
        }
        if (normalized.StartsWith("\\\\") || (normalized.Length > 2 && char.IsLetter(normalized[0]) && normalized[1] == ':' && (normalized[2] == '\\' || normalized[2] == '/'))) return SourceKind.Local;
        throw new UpdateException("Μη έγκυρη πηγή ενημερώσεων: δώστε διεύθυνση https://…, κοινόχρηστο φάκελο (\\\\διακομιστής\\φάκελος\\manifest.json) ή τοπικό αρχείο.");
    }

    // ---------------- manifest ----------------
    static readonly Regex VerRe = new(@"\Av?([0-9]{1,4})\.([0-9]{1,4})\.([0-9]{1,4})\z", RegexOptions.Compiled);
    static readonly Regex HexRe = new(@"^[0-9a-fA-F]{64}$", RegexOptions.Compiled);

    public static Version? ParseVersion(string? s)
    { var m = VerRe.Match((s ?? "").Trim()); return m.Success ? new Version(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value)) : null; }

    /// Διαβάζει το manifest· τα url/sha256 μπορεί να λείπουν (sha256 → αρχείο «.sha256» δίπλα στον installer). Σχετικό url αναλύεται ως προς την πηγή.
    public static UpdateManifest ParseManifest(string json, string normalizedSource, SourceKind kind)
    {
        JsonElement root;
        try { using var d = JsonDocument.Parse(json); root = d.RootElement.Clone(); }
        catch (JsonException ex) { throw new UpdateException("Το manifest ενημερώσεων δεν είναι έγκυρο JSON.", ex); }
        if (root.ValueKind != JsonValueKind.Object) throw new UpdateException("Το manifest ενημερώσεων δεν είναι αντικείμενο JSON.");
        RejectDuplicateProperties(root);
        string Get(string k) => root.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
        var ver = Get("version"); var pv = ParseVersion(ver);
        if (pv == null) throw new UpdateException("Το manifest δεν έχει έγκυρο πεδίο version (π.χ. \"3.0.1\").");
        var url = Get("url").Trim();
        if (url == "") throw new UpdateException("Το manifest δεν έχει πεδίο url.");
        var sha = Get("sha256").Trim();
        if (sha != "" && !HexRe.IsMatch(sha)) throw new UpdateException("Το πεδίο sha256 του manifest δεν είναι έγκυρο (64 δεκαεξαδικά ψηφία).");
        string notes = "";
        if (root.TryGetProperty("notes", out var n))
            notes = n.ValueKind == JsonValueKind.Array ? string.Join(Environment.NewLine, n.EnumerateArray().Select(x => x.ToString())) : n.ToString();
        var full = ResolveUrl(url, normalizedSource, kind);
        return new UpdateManifest(pv.ToString(3), full, sha.ToLowerInvariant(), notes.Trim());
    }

    // The official GitHub adapter feeds the SAME existing manifest/installer
    // service; the custom enterprise manifest remains an explicit alternative.
    public static UpdateManifest ParseOfficialRelease(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            RejectDuplicateProperties(root);
            if (root.ValueKind != JsonValueKind.Object ||
                root.GetProperty("draft").ValueKind != JsonValueKind.False ||
                root.GetProperty("prerelease").ValueKind != JsonValueKind.False)
                throw new UpdateException("Μη σταθερή έκδοση.");
            var tag = root.GetProperty("tag_name").GetString() ?? "";
            var version = ParseVersion(tag) ?? throw new UpdateException("Μη έγκυρη έκδοση.");
            if (tag != "v" + version.ToString(3) && tag != version.ToString(3))
                throw new UpdateException("Μη κανονική ετικέτα έκδοσης.");
            var name = $"EnfiaPro-Setup-{version.ToString(3)}.exe";
            var expectedUrl = $"https://github.com/gs-applabs/EnfiaPro/releases/download/{Uri.EscapeDataString(tag)}/{name}";
            var assets = root.GetProperty("assets");
            if (assets.ValueKind != JsonValueKind.Array || assets.GetArrayLength() > 200)
                throw new UpdateException("Μη έγκυρα πακέτα έκδοσης.");
            foreach (var item in assets.EnumerateArray()) RejectDuplicateProperties(item);
            var matches = assets.EnumerateArray().Where(a => a.GetProperty("name").GetString() == name).ToArray();
            var notes = root.TryGetProperty("body", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() ?? "" : "";
            var page = $"https://github.com/gs-applabs/EnfiaPro/releases/tag/{Uri.EscapeDataString(tag)}";
            var fallback = new UpdateManifest(version.ToString(3), "", "", notes) { OfficialReleasePage = page };
            if (matches.Length != 1) return fallback;
            var asset = matches[0];
            if (asset.GetProperty("browser_download_url").GetString() != expectedUrl ||
                !asset.GetProperty("size").TryGetInt64(out long size) || size <= 0 || size > MaxInstallerBytes)
                return fallback;
            string? digest = asset.TryGetProperty("digest", out var d) && d.ValueKind == JsonValueKind.String ? d.GetString() : null;
            if (digest == null || !Regex.IsMatch(digest, @"\Asha256:[0-9a-fA-F]{64}\z"))
                return fallback;
            return new UpdateManifest(version.ToString(3), expectedUrl, digest[7..].ToLowerInvariant(), notes) { OfficialReleasePage = page };
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or KeyNotFoundException or ArgumentException)
        { throw new UpdateException("Μη έγκυρη απάντηση GitHub.", ex); }
    }

    static void RejectDuplicateProperties(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object) throw new UpdateException("Μη έγκυρα μεταδεδομένα.");
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in element.EnumerateObject())
            if (!keys.Add(p.Name)) throw new UpdateException("Διπλό πεδίο μεταδεδομένων.");
    }

    /// Επιτρέπεται: https://… (ή http loopback), και — μόνο όταν η πηγή είναι τοπική/κοινόχρηστη — τοπική διαδρομή. Remote πηγή ΔΕΝ μπορεί να δείξει σε τοπικό αρχείο.
    static string ResolveUrl(string url, string source, SourceKind kind)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var abs) && !(url.Length > 1 && url[1] == ':') && !url.StartsWith("\\\\"))
        {
            if (IsAllowedRemote(abs)) return abs.AbsoluteUri;
            throw new UpdateException("Το url του installer πρέπει να είναι https://.");
        }
        if (kind == SourceKind.Remote)
        {
            if (url.Contains(':') || url.StartsWith("\\\\")) throw new UpdateException("Το url του installer δεν επιτρέπεται να δείχνει σε τοπικό αρχείο.");
            if (!Uri.TryCreate(new Uri(source), url, out var rel) || !IsAllowedRemote(rel)) throw new UpdateException("Μη έγκυρο σχετικό url του installer.");
            return rel.AbsoluteUri;
        }
        var path = Path.IsPathRooted(url) ? url : Path.Combine(Path.GetDirectoryName(source) ?? "", url);
        return Path.GetFullPath(path);
    }

    // ---------------- ρυθμός ελέγχων ----------------
    /// Αυτόματος έλεγχος: το πολύ μία φορά ανά 24 ώρες· μετά από αποτυχία δικτύου, το πολύ μία προσπάθεια ανά ώρα.
    public static bool ShouldAutoCheck(DateTime lastSuccessUtc, DateTime lastAttemptUtc, DateTime nowUtc)
        => nowUtc - lastSuccessUtc >= AutoInterval && nowUtc - lastAttemptUtc >= RetryAfterFailure;

    // ---------------- έλεγχος ----------------
    static HttpClient NewClient(bool allowRedirect = true)
    {
        var client = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = allowRedirect, MaxAutomaticRedirections = 5, ConnectTimeout = TimeSpan.FromSeconds(10) }) { Timeout = TimeSpan.FromSeconds(20) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("EnfiaPro-Update");
        return client;
    }

    static async Task<byte[]> ReadLimitedAsync(Stream s, long limit, CancellationToken ct)
    {
        using var ms = new MemoryStream(); var buf = new byte[8192]; int n;
        while ((n = await s.ReadAsync(buf, ct)) > 0) { ms.Write(buf, 0, n); if (ms.Length > limit) throw new UpdateException("Η απάντηση της πηγής ενημερώσεων είναι υπερβολικά μεγάλη."); }
        return ms.ToArray();
    }

    static async Task<byte[]> FetchSmallAsync(string loc, bool remote, long limit, CancellationToken ct)
    {
        if (!remote)
        {
            var fi = new FileInfo(loc); if (!fi.Exists) throw new UpdateException("Δεν βρέθηκε το αρχείο: " + loc);
            if (fi.Length > limit) throw new UpdateException("Το αρχείο είναι υπερβολικά μεγάλο: " + Path.GetFileName(loc));
            using var input = new FileStream(loc, FileMode.Open, FileAccess.Read, FileShare.Read);
            return await ReadLimitedAsync(input, limit, ct);
        }
        // ResponseHeadersRead does not cover the response body with HttpClient.Timeout.
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(20));
        using var http = NewClient(allowRedirect: !string.Equals(loc, OfficialSource, StringComparison.Ordinal));
        using var resp = await http.GetAsync(loc, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
        if (!IsAllowedRemote(resp.RequestMessage!.RequestUri!)) throw new UpdateException("Η πηγή ανακατευθύνθηκε σε μη ασφαλή διεύθυνση.");
        if (!resp.IsSuccessStatusCode) throw new UpdateException($"Η πηγή ενημερώσεων απάντησε HTTP {(int)resp.StatusCode}.");
        if (resp.Content.Headers.ContentLength is long length && length > limit) throw new UpdateException("Η απάντηση της πηγής ενημερώσεων είναι υπερβολικά μεγάλη.");
        return await ReadLimitedAsync(await resp.Content.ReadAsStreamAsync(deadline.Token), limit, deadline.Token);
    }

    /// Ελέγχει την πηγή. manual=true παρακάμπτει τον περιορισμό συχνότητας. Δεν πετά εξαιρέσεις δικτύου — επιστρέφει Status.Error με μήνυμα.
    public static async Task<UpdateCheckResult> CheckAsync(string? source, string currentVersion, string? skippedVersion, bool manual,
        DateTime lastSuccessUtc, DateTime lastAttemptUtc, DateTime nowUtc, CancellationToken ct = default)
    {
        SourceKind kind; string src;
        try { kind = Classify(source, out src); } catch (UpdateException ex) { return new(UpdateStatus.Error, ex.Message); }
        if (kind == SourceKind.None) return new(UpdateStatus.NotConfigured, "Δεν έχει ρυθμιστεί πηγή ενημερώσεων. Ορίστε τη στις Ρυθμίσεις → Ενημέρωση (βλ. docs\\UPDATE-HOSTING-OPTIONS.md).");
        if (!manual && !ShouldAutoCheck(lastSuccessUtc, lastAttemptUtc, nowUtc)) return new(UpdateStatus.Throttled, "Ο τελευταίος έλεγχος έγινε πρόσφατα.");
        try
        {
            bool official = string.Equals(src, OfficialSource, StringComparison.Ordinal);
            var bytes = await FetchSmallAsync(src, kind == SourceKind.Remote, official ? 2 * 1024 * 1024 : MaxManifestBytes, ct);
            var json = Encoding.UTF8.GetString(bytes).TrimStart('﻿');
            var m = official ? ParseOfficialRelease(json) : ParseManifest(json, src, kind);
            var cur = ParseVersion(currentVersion) ?? new Version(0, 0, 0);
            var rem = ParseVersion(m.Version)!;
            if (rem <= cur) return new(UpdateStatus.UpToDate, $"Η εφαρμογή είναι ενημερωμένη (έκδοση {currentVersion}).", m);
            var sk = ParseVersion(skippedVersion);
            if (!manual && sk != null && sk == rem) return new(UpdateStatus.SkippedByUser, $"Η έκδοση {m.Version} έχει παραλειφθεί από τον χρήστη.", m);
            return new(UpdateStatus.Available, $"Διαθέσιμη νέα έκδοση {m.Version} (τρέχουσα {currentVersion}).", m);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { return new(UpdateStatus.Error, "Ο έλεγχος ακυρώθηκε."); }
        catch (UpdateException ex) { return new(UpdateStatus.Error, ex.Message); }
        catch (HttpRequestException ex) { return new(UpdateStatus.Error, "Δεν ήταν δυνατή η σύνδεση με την πηγή ενημερώσεων: " + (ex.InnerException?.Message ?? ex.Message)); }
        catch (OperationCanceledException) { return new(UpdateStatus.Error, "Λήξη χρόνου αναμονής της πηγής ενημερώσεων."); }
        catch (IOException ex) { return new(UpdateStatus.Error, "Σφάλμα ανάγνωσης της πηγής ενημερώσεων: " + ex.Message); }
        catch (UnauthorizedAccessException ex) { return new(UpdateStatus.Error, "Δεν επιτρέπεται η πρόσβαση στην πηγή ενημερώσεων: " + ex.Message); }
    }

    // ---------------- λήψη + επαλήθευση ----------------
    static string? ParseSha256File(byte[] data)
    {
        var t = Encoding.UTF8.GetString(data).TrimStart('﻿').Trim();
        var tok = t.Split(new[] { ' ', '\t', '\r', '\n', '*' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return tok != null && HexRe.IsMatch(tok) ? tok.ToLowerInvariant() : null;
    }

    public static async Task<string> ExpectedHashAsync(UpdateManifest m, bool remote, CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(m.Sha256))
        {
            if (!Regex.IsMatch(m.Sha256, @"\A[0-9a-fA-F]{64}\z")) throw new UpdateException("Μη έγκυρο SHA-256.");
            return m.Sha256.ToLowerInvariant();
        }
        string? h = null;
        try { h = ParseSha256File(await FetchSmallAsync(m.Url + ".sha256", remote, 4096, ct)); } catch (UpdateException) { } catch (HttpRequestException) { } catch (IOException) { }
        return h ?? throw new UpdateException("Δεν υπάρχει δημοσιευμένο SHA-256 (ούτε στο manifest ούτε αρχείο .sha256)· η ενημέρωση δεν μπορεί να επαληθευτεί και ΔΕΝ γίνεται.");
    }

    /// Κατεβάζει τον installer σε προσωρινό φάκελο, ελέγχει SHA-256 και υπογραφή. Σε οποιαδήποτε αποτυχία το αρχείο διαγράφεται και δεν επιστρέφεται τίποτα εκτελέσιμο.
    public static async Task<VerifiedInstaller> DownloadAndVerifyAsync(UpdateManifest m, IProgress<int>? progress = null, CancellationToken ct = default)
    {
        if (!m.CanInstall) throw new UpdateException("Δεν υπάρχει επαληθεύσιμο SHA-256 επίσημου installer.");
        var version = ParseVersion(m.Version);
        if (version is null || m.Version != version.ToString(3)) throw new UpdateException("Μη έγκυρη έκδοση installer.");
        var sourceKind = Classify(m.Url, out var source);
        if (sourceKind == SourceKind.None) throw new UpdateException("Δεν ορίστηκε installer.");
        m = m with { Url = source };
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromMinutes(20));
        ct = deadline.Token;
        var remote = sourceKind == SourceKind.Remote;
        var expected = await ExpectedHashAsync(m, remote, ct);
        Directory.CreateDirectory(UpdateDir);
        var attempt = Guid.NewGuid().ToString("N");
        var final = Path.Combine(UpdateDir, $"EnfiaPro-Setup-{m.Version}-{attempt}.exe");
        var part = final + ".part";
        try
        {
            string actual;
            using (var sha = SHA256.Create())
            {
                Stream src; long total = -1; HttpClient? http = null; HttpResponseMessage? resp = null;
                try
                {
                    if (remote)
                    {
                        http = NewClient(); http.Timeout = TimeSpan.FromMinutes(20);
                        resp = await http.GetAsync(m.Url, HttpCompletionOption.ResponseHeadersRead, ct);
                        if (!IsAllowedRemote(resp.RequestMessage!.RequestUri!)) throw new UpdateException("Η λήψη ανακατευθύνθηκε σε μη ασφαλή διεύθυνση.");
                        if (!resp.IsSuccessStatusCode) throw new UpdateException($"Η λήψη απέτυχε (HTTP {(int)resp.StatusCode}).");
                        total = resp.Content.Headers.ContentLength ?? -1; src = await resp.Content.ReadAsStreamAsync(ct);
                    }
                    else
                    {
                        if (!File.Exists(m.Url)) throw new UpdateException("Δεν βρέθηκε ο installer: " + m.Url);
                        total = new FileInfo(m.Url).Length; src = new FileStream(m.Url, FileMode.Open, FileAccess.Read, FileShare.Read);
                    }
                    if (total > MaxInstallerBytes) throw new UpdateException("Ο installer είναι μεγαλύτερος από το επιτρεπτό όριο.");
                    using (src)
                    using (var dst = new FileStream(part, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        var buf = new byte[81920]; long done = 0; int n, last = -1;
                        while ((n = await src.ReadAsync(buf, ct)) > 0)
                        {
                            done += n; if (done > MaxInstallerBytes) throw new UpdateException("Ο installer ξεπέρασε το επιτρεπτό όριο μεγέθους.");
                            sha.TransformBlock(buf, 0, n, null, 0); await dst.WriteAsync(buf.AsMemory(0, n), ct);
                            if (total > 0) { int pc = (int)(done * 100 / total); if (pc != last) { last = pc; progress?.Report(pc); } }
                        }
                        if (done == 0 || (total >= 0 && done != total)) throw new UpdateException("Ελλιπής λήψη installer.");
                        dst.Flush(flushToDisk: true);
                        sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                    }
                }
                finally { resp?.Dispose(); http?.Dispose(); }
                actual = Convert.ToHexString(sha.Hash!).ToLowerInvariant();
            }
            if (!string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase)) throw new HashMismatchException(expected, actual);
            ct.ThrowIfCancellationRequested();
            File.Move(part, final, false);
            // Κρατάμε handle ανάγνωσης (FileShare.Read: κανείς δεν μπορεί να γράψει/διαγράψει) και ξαναελέγχουμε το hash ΠΑΝΩ στο ίδιο handle.
            var h = new FileStream(final, FileMode.Open, FileAccess.Read, FileShare.Read);
            try
            {
                string again; using (var sha2 = SHA256.Create()) again = Convert.ToHexString(await sha2.ComputeHashAsync(h, ct)).ToLowerInvariant();
                if (again != expected) throw new HashMismatchException(expected, again);
                var sig = Authenticode.Verify(final);
                if (sig == SignatureState.Invalid) throw new UpdateException("Η ψηφιακή υπογραφή του installer δεν είναι έγκυρη. Ο installer ΔΕΝ εκτελέστηκε.");
                return new VerifiedInstaller(final, m.Version, sig, h);
            }
            catch { h.Dispose(); throw; }
        }
        catch
        {
            try { File.Delete(part); } catch { }
            try { File.Delete(final); } catch { }
            throw;
        }
    }

    // ---------------- εκτέλεση ----------------
    /// Παράμετροι Inno Setup: αθόρυβη εγκατάσταση με ορατή πρόοδο, κλείσιμο της εφαρμογής μέσω Restart Manager και επανεκκίνηση από τον installer (/RELAUNCH=1).
    public static string InstallerArguments => $"/SILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS /RELAUNCH=1 \"/LOG={Path.Combine(UpdateDir, "setup.log")}\"";

    /// Ξεκινά τον installer με UAC (Verb=runas). Επιστρέφει false αν ο χρήστης αρνήθηκε το UAC. Η εφαρμογή πρέπει να τερματίσει μόνο όταν επιστραφεί true.
    public static bool Launch(VerifiedInstaller v, string fromVersion, out string error)
    {
        error = "";
        try
        {
            AppendLog("started", fromVersion, v.Version, "installer ξεκίνησε με UAC");
            var psi = new ProcessStartInfo(v.Path, InstallerArguments) { UseShellExecute = true, Verb = "runas", WorkingDirectory = UpdateDir };
            using var p = Process.Start(psi);
            return true;
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        { error = "Ακυρώθηκε το αίτημα δικαιωμάτων διαχειριστή (UAC)· η ενημέρωση δεν έγινε."; AppendLog("failed", fromVersion, v.Version, "UAC refused (1223)"); return false; }
        catch (Exception ex)
        { error = "Δεν ήταν δυνατή η εκκίνηση του installer: " + ex.Message; AppendLog("failed", fromVersion, v.Version, ex.GetType().Name + ": " + ex.Message); return false; }
    }

    // ---------------- last-update.log ----------------
    public static void AppendLog(string state, string from, string to, string text)
    {
        try
        {
            Directory.CreateDirectory(UpdateDir);
            File.AppendAllText(LogFile, $"{DateTime.Now.ToString("s", CultureInfo.InvariantCulture)}|{state}|{from}|{to}|{text.Replace('|', '/').Replace('\r', ' ').Replace('\n', ' ')}{Environment.NewLine}", Encoding.UTF8);
        }
        catch { }
    }

    public record LogEntry(string Time, string State, string From, string To, string Text);
    public static LogEntry? ReadLastLog()
    {
        try
        {
            if (!File.Exists(LogFile)) return null;
            var line = File.ReadAllLines(LogFile, Encoding.UTF8).LastOrDefault(l => l.Count(c => c == '|') >= 4);
            if (line == null) return null;
            var p = line.Split('|', 5); return new LogEntry(p[0], p[1], p[2], p[3], p[4]);
        }
        catch { return null; }
    }

    /// Στην επόμενη εκκίνηση: αν η τελευταία προσπάθεια έφτασε στην έκδοση-στόχο, το log σβήνεται (επιτυχία)· αλλιώς επιστρέφεται μήνυμα (να εμφανιστεί μία φορά).
    public static string? ConsumeLastUpdateOutcome(string currentVersion)
    {
        var e = ReadLastLog(); if (e == null) return null;
        var cur = ParseVersion(currentVersion); var to = ParseVersion(e.To);
        try { File.Delete(LogFile); } catch { }
        if (cur != null && to != null && cur >= to) return null;
        return $"Η τελευταία ενημέρωση προς την έκδοση {e.To} δεν ολοκληρώθηκε ({(e.State == "failed" ? e.Text : "ο installer δεν τελείωσε ή ακυρώθηκε")}). Παραμένει η έκδοση {currentVersion}. Λεπτομέρειες: {UpdateDir}";
    }
}

/// Έλεγχος Authenticode μέσω WinVerifyTrust (χωρίς PowerShell). Unsigned = επιτρέπεται (προστατεύει το SHA-256)· Invalid = υπογεγραμμένο αλλά κατεστραμμένο/μη έμπιστο → απόρριψη.
public static class Authenticode
{
    const uint TRUST_E_NOSIGNATURE = 0x800B0100, TRUST_E_PROVIDER_UNKNOWN = 0x800B0001, TRUST_E_SUBJECT_FORM_UNKNOWN = 0x800B0003;
    static readonly Guid ActionGenericVerifyV2 = new("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct WINTRUST_FILE_INFO { public uint cbStruct; public string pcwszFilePath; public IntPtr hFile, pgKnownSubject; }
    [StructLayout(LayoutKind.Sequential)]
    struct WINTRUST_DATA
    {
        public uint cbStruct; public IntPtr pPolicyCallbackData, pSIPClientData; public uint dwUIChoice, fdwRevocationChecks, dwUnionChoice; public IntPtr pFile;
        public uint dwStateAction; public IntPtr hWVTStateData; public IntPtr pwszURLReference; public uint dwProvFlags, dwUIContext; public IntPtr pSignatureSettings;
    }
    [DllImport("wintrust.dll", ExactSpelling = true, SetLastError = false)] static extern uint WinVerifyTrust(IntPtr hwnd, [MarshalAs(UnmanagedType.LPStruct)] Guid action, ref WINTRUST_DATA data);

    public static SignatureState Verify(string path)
    {
        var fi = new WINTRUST_FILE_INFO { cbStruct = (uint)Marshal.SizeOf<WINTRUST_FILE_INFO>(), pcwszFilePath = path };
        var pFi = Marshal.AllocHGlobal(Marshal.SizeOf<WINTRUST_FILE_INFO>());
        try
        {
            Marshal.StructureToPtr(fi, pFi, false);
            var d = new WINTRUST_DATA { cbStruct = (uint)Marshal.SizeOf<WINTRUST_DATA>(), dwUIChoice = 2 /*none*/, fdwRevocationChecks = 0, dwUnionChoice = 1 /*file*/, pFile = pFi, dwStateAction = 0, dwProvFlags = 0x80 /*WTD_CACHE_ONLY_URL_RETRIEVAL: χωρίς δίκτυο*/ };
            var r = WinVerifyTrust(new IntPtr(-1), ActionGenericVerifyV2, ref d);
            if (r == 0) return SignatureState.Trusted;
            if (r == TRUST_E_NOSIGNATURE || r == TRUST_E_PROVIDER_UNKNOWN || r == TRUST_E_SUBJECT_FORM_UNKNOWN) return SignatureState.Unsigned;
            return SignatureState.Invalid;
        }
        finally { Marshal.FreeHGlobal(pFi); }
    }
}
