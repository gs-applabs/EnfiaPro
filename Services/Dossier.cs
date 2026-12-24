using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EnfiaPro.Models;
namespace EnfiaPro.Services;

// R5 ENF-03 / R45-ENF-03: σύνδεση ακινήτου με έγγραφο, πακέτο τεκμηρίωσης και φάκελος με κωδικό.

public enum EvidenceState { Unchanged, Changed, Missing }

public static class Evidence
{
    public static string Sha256(string path)
    {
        using var s = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(s)).ToLowerInvariant();
    }

    /// Ο σύνδεσμος δημιουργείται μόνο με επιλογή του χρήστη. Το αρχικό αρχείο δεν αλλάζει ούτε αντιγράφεται.
    public static EvidenceLink Link(string path, int page, string note) => new()
    {
        Path = Path.GetFullPath(path), Page = Math.Max(0, page), Note = note.Trim(), Sha256 = Sha256(path),
        LinkedAt = DateTime.Now.ToString("s")
    };

    public static EvidenceState Check(EvidenceLink link)
    {
        try
        {
            // Οι διαδρομές δικτύου δεν ανοίγονται: ένας ξένος φάκελος δεν πρέπει να προκαλεί σύνδεση σε άλλον υπολογιστή.
            if (link.Path.StartsWith(@"\\", StringComparison.Ordinal) || !File.Exists(link.Path)) return EvidenceState.Missing;
            return string.Equals(Sha256(link.Path), link.Sha256, StringComparison.OrdinalIgnoreCase) ? EvidenceState.Unchanged : EvidenceState.Changed;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return EvidenceState.Missing; }
    }
}

public static class EvidencePack
{
    public sealed record Entry(string Property, string File, int Page, string Note, string Sha256, string State, bool Included);

    static string Mask(string afm) => afm.Length > 2 ? new string('•', afm.Length - 2) + afm[^2..] : afm;

    /// ZIP με αναφορά, συνέπεια ετών, κατάλογο εγγράφων και (προαιρετικά) τα ίδια τα έγγραφα. Τίποτα δεν αποστέλλεται.
    /// Με hideAfm αποκρύπτεται ο ΑΦΜ από την αναφορά και τα κείμενα· τα συνημμένα έγγραφα δεν μπορούν να αποκρυφτούν.
    public static List<Entry> Export(string target, Rules rules, ProjectData data, int year, bool includeDocuments, bool hideAfm)
    {
        if (hideAfm && includeDocuments)
            throw new InvalidOperationException("Τα συνημμένα έγγραφα δεν μπορούν να αποκρυφτούν. Επιλέξτε ή απόκρυψη ΑΦΜ ή συμπερίληψη εγγράφων.");
        var temp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
        var entries = new List<Entry>();
        try
        {
            using (var zip = ZipFile.Open(temp, ZipArchiveMode.Create))
            {
                var hashes = new SortedDictionary<string, string>(StringComparer.Ordinal);
                void Add(string name, byte[] bytes)
                {
                    using var s = zip.CreateEntry(name).Open(); s.Write(bytes);
                    hashes[name] = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
                }
                string Hide(string text)
                {
                    if (!hideAfm) return text;
                    var afms = new[] { data.Afm }.Concat(data.E9Declarations.Select(d => d.Afm))
                        .Concat(data.Properties.Select(p => p.UsufructAfm)).Where(a => !string.IsNullOrWhiteSpace(a)).Select(a => a.Trim()).Distinct();
                    foreach (var a in afms) text = text.Replace(a, Mask(a), StringComparison.Ordinal);
                    return text;
                }
                void Text(string name, string text) => Add(name, new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(Hide(text))).ToArray());

                Text("anafora.html", ReportService.Build(rules, data.Properties, data.Owner, data.Afm, year, data.Household));
                var findings = E9Consistency.Check(data.E9Declarations);
                Text("synepeia-e9.txt", findings.Count == 0 ? "Δεν εντοπίστηκαν ασυνέπειες στις τοπικές δηλώσεις Ε9." : string.Join(Environment.NewLine, findings));

                var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var all = data.Properties.Concat(data.E9Declarations.SelectMany(d => d.Properties));
                foreach (var p in all)
                    foreach (var link in p.Evidence ?? new())
                    {
                        if (entries.Any(e => e.Property == TaxReconciliation.Title(p) && e.Sha256 == link.Sha256 && e.Page == link.Page)) continue;
                        var state = Evidence.Check(link);
                        var include = includeDocuments && state == EvidenceState.Unchanged;
                        var name = Path.GetFileName(link.Path);
                        if (include)
                        {
                            var stored = name; int n = 2;
                            while (!used.Add(stored)) stored = $"{Path.GetFileNameWithoutExtension(name)} ({n++}){Path.GetExtension(name)}";
                            Add("eggrafa/" + stored, File.ReadAllBytes(link.Path));
                            name = stored;
                        }
                        entries.Add(new Entry(TaxReconciliation.Title(p), name, link.Page, link.Note, link.Sha256,
                            state switch { EvidenceState.Unchanged => "αμετάβλητο", EvidenceState.Changed => "ΑΛΛΑΞΕ μετά τη σύνδεση", _ => "ΔΕΝ ΒΡΕΘΗΚΕ" }, include));
                    }
                Text("eggrafa.json", JsonSerializer.Serialize(entries, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
                Text("manifest.json", JsonSerializer.Serialize(new
                {
                    app = AppSettings.Version, rules = rules.Version, year, created = DateTime.Now.ToString("s"),
                    note = "Ενδεικτικός υπολογισμός. Τα έγγραφα δεν συνιστούν αυτόματο νομικό συμπέρασμα.",
                    files = hashes
                }, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
            }
            File.Move(temp, target, true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
        return entries;
    }
}

/// Κρυπτογράφηση φακέλου πελάτη με κωδικό: AES-256-GCM, κλειδί με PBKDF2-SHA256. Χωρίς τον κωδικό ο φάκελος δεν ανακτάται.
public static class ProjectCrypto
{
    const string Magic = "ENFIAENC1";
    const int Iterations = 600_000, SaltLength = 16, NonceLength = 12, TagLength = 16;
    public const int MinimumPasswordLength = 8;

    public static bool IsEncrypted(string content) => content.StartsWith(Magic + "\n", StringComparison.Ordinal);

    public static string Encrypt(string plain, string password)
    {
        if (password.Length < MinimumPasswordLength) throw new ArgumentException($"Ο κωδικός χρειάζεται τουλάχιστον {MinimumPasswordLength} χαρακτήρες.");
        var salt = RandomNumberGenerator.GetBytes(SaltLength);
        var nonce = RandomNumberGenerator.GetBytes(NonceLength);
        var data = Encoding.UTF8.GetBytes(plain);
        var cipher = new byte[data.Length]; var tag = new byte[TagLength];
        using (var aes = new AesGcm(Key(password, salt), TagLength)) aes.Encrypt(nonce, data, cipher, tag, Encoding.ASCII.GetBytes(Magic));
        return Magic + "\n" + Convert.ToBase64String(salt.Concat(nonce).Concat(tag).Concat(cipher).ToArray());
    }

    public static string Decrypt(string content, string password)
    {
        if (!IsEncrypted(content)) throw new InvalidDataException("Ο φάκελος δεν είναι κρυπτογραφημένος.");
        byte[] all;
        try { all = Convert.FromBase64String(content[(Magic.Length + 1)..].Trim()); }
        catch (FormatException) { throw new InvalidDataException("Ο κρυπτογραφημένος φάκελος είναι κατεστραμμένος."); }
        if (all.Length < SaltLength + NonceLength + TagLength) throw new InvalidDataException("Ο κρυπτογραφημένος φάκελος είναι ελλιπής.");
        var salt = all.AsSpan(0, SaltLength).ToArray();
        var nonce = all.AsSpan(SaltLength, NonceLength);
        var tag = all.AsSpan(SaltLength + NonceLength, TagLength);
        var cipher = all.AsSpan(SaltLength + NonceLength + TagLength);
        var plain = new byte[cipher.Length];
        try { using var aes = new AesGcm(Key(password, salt), TagLength); aes.Decrypt(nonce, cipher, tag, plain, Encoding.ASCII.GetBytes(Magic)); }
        catch (AuthenticationTagMismatchException) { throw new CryptographicException("Λάθος κωδικός ή αλλοιωμένος φάκελος."); }
        return Encoding.UTF8.GetString(plain);
    }

    static byte[] Key(string password, byte[] salt) => Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
}
