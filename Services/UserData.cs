using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
namespace EnfiaPro.Services;

/// Αντίγραφο ασφαλείας / μεταφορά των δεδομένων χρήστη (%APPDATA%\EnfiaPro): ρυθμίσεις, βιβλιοθήκη εγγράφων (OCR/διορθώσεις), cache ζωνών, κατάσταση ελέγχου νόμων, σχέδια κανόνων, αυτόματη αποθήκευση.
/// Επαναφορά σε άλλον υπολογιστή = «Επαναφορά από αντίγραφο…» (ή αντιγραφή του φακέλου με το χέρι).
public static class UserData
{
    public static string? FolderOverride;   // για δοκιμές
    public static string Folder => FolderOverride ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EnfiaPro");

    private const string Marker = "_ENFIAPRO_BACKUP.txt";
    private const string JournalName = "journal.json";
    private const string CommittedName = "committed";
    internal sealed record RestoreEntry(string RelativePath, bool HadOriginal);

    private static string Root => Path.TrimEndingDirectorySeparator(Path.GetFullPath(Folder));
    internal static string RestoreStage(string root) => root + ".restore-pending";

    // Serialize backup operations across processes in the current Windows session.
    private sealed class RestoreLease : IDisposable
    {
        private readonly Mutex mutex;
        internal RestoreLease(string root)
        {
            var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(root.ToUpperInvariant())));
            mutex = new Mutex(false, "EnfiaPro-UserData-" + key);
            try
            {
                try { if (!mutex.WaitOne(0)) throw new IOException("Εκτελείται άλλη εργασία αντιγράφου ασφαλείας."); }
                catch (AbandonedMutexException) { } // Ownership was granted; inspect persistent journal.
            }
            catch { mutex.Dispose(); throw; }
        }
        public void Dispose() { mutex.ReleaseMutex(); mutex.Dispose(); }
    }

    private static void CopyDurable(string source, string destination) =>
        AtomicLocalFile.Write(destination, stream => { using var input = File.OpenRead(source); input.CopyTo(stream); });

    private static string ValidateRelative(string root, string name, bool directory = false)
    {
        var normalized = name.Replace('\\', '/');
        var parts = (directory ? normalized[..^1] : normalized).Split('/');
        if (parts.Any(p => p.Length == 0 || p is "." or ".." || p.EndsWith('.') || p.EndsWith(' ') ||
            p.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || IsDevice(p)))
            throw new InvalidOperationException("Μη ασφαλής διαδρομή στο αντίγραφο: " + name);
        var dest = Path.GetFullPath(Path.Combine(root, Path.Combine(parts)));
        if (!Inside(root, dest)) throw new InvalidOperationException("Μη ασφαλής διαδρομή στο αντίγραφο: " + name);
        var current = root;
        RejectReparse(current);
        foreach (var part in parts) { current = Path.Combine(current, part); RejectReparse(current); }
        return dest;
    }

    private static void RetireStage(string stage)
    {
        // Rename before recursive deletion: an interrupted cleanup cannot leave a
        // partially deleted journal looking like a pending transaction.
        var retired = stage + ".retired-" + Guid.NewGuid().ToString("N");
        Directory.Move(stage, retired);
        try { Directory.Delete(retired, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private static bool SameFile(string a, string b)
    {
        if (!File.Exists(a)) return false;
        using var left = File.OpenRead(a);
        using var right = File.OpenRead(b);
        return left.Length == right.Length && SHA256.HashData(left).SequenceEqual(SHA256.HashData(right));
    }

    // Recovery is called before the application reads user settings, and before
    // any further backup operation. An unreadable journal fails closed.
    public static void RecoverPendingRestore()
    {
        var root = Root;
        using var lease = new RestoreLease(root);
        RecoverStage(root);
    }

    private static void RecoverStage(string root)
    {
        var stage = RestoreStage(root);
        RejectReparse(root);
        RejectReparse(stage);
        if (!Directory.Exists(stage)) return;
        // Never follow a junction/symlink during recovery or retirement.
        foreach (var _ in SafeFiles(stage)) { }
        var journal = Path.Combine(stage, JournalName);
        if (File.Exists(Path.Combine(stage, CommittedName))) { RetireStage(stage); return; }
        if (!File.Exists(journal))
        {
            // No live write can precede a published journal. Unexpected intent
            // markers without a journal mean corruption, not an empty transaction.
            if (Directory.EnumerateFiles(stage, "*.intent").Any())
                throw new InvalidDataException("Λείπει το ημερολόγιο επαναφοράς: " + stage);
            RetireStage(stage); return;
        }
        var entries = JsonSerializer.Deserialize<RestoreEntry[]>(File.ReadAllText(journal))
            ?? throw new InvalidDataException("Μη έγκυρο ημερολόγιο επαναφοράς.");
        var destinations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var actions = new List<(string Destination, string? Original)>();
        for (int i = 0; i < entries.Length; i++)
        {
            var entry = entries[i];
            var dest = ValidateRelative(root, entry.RelativePath);
            if (!destinations.Add(dest) || Directory.Exists(dest))
                throw new InvalidDataException("Σύγκρουση στο ημερολόγιο επαναφοράς.");
            if (!File.Exists(Path.Combine(stage, i + ".intent"))) continue;
            var original = entry.HadOriginal ? Path.Combine(stage, i + ".old") : null;
            if (original != null && !File.Exists(original))
                throw new InvalidDataException("Λείπει πρωτότυπο αρχείο επαναφοράς: " + original);
            actions.Add((dest, original));
        }
        // Intent is durable before each replacement; replay is idempotent.
        foreach (var (dest, original) in actions.AsEnumerable().Reverse())
        {
            if (original == null) File.Delete(dest);
            else if (!SameFile(dest, original)) CopyDurable(original, dest);
        }
        RetireStage(stage);
    }

    private static bool Inside(string root, string path) =>
        path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    private static void RejectReparse(string path)
    {
        if ((File.Exists(path) || Directory.Exists(path)) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidOperationException("Μη ασφαλής σύνδεσμος στον φάκελο δεδομένων: " + path);
    }

    private static IEnumerable<string> SafeFiles(string root)
    {
        RejectReparse(root);
        foreach (var file in Directory.EnumerateFiles(root))
        {
            RejectReparse(file);
            yield return file;
        }
        foreach (var dir in Directory.EnumerateDirectories(root))
            foreach (var file in SafeFiles(dir)) yield return file;
    }

    /// Δημιουργεί ZIP χωρίς να διαγράφει το προηγούμενο αντίγραφο αν αποτύχει η εξαγωγή.
    public static int Export(string zipPath)
    {
        var root = Root;
        using var lease = new RestoreLease(root);
        RecoverStage(root);
        var target = Path.GetFullPath(zipPath);
        if (!Directory.Exists(root)) throw new InvalidOperationException("Δεν υπάρχουν δεδομένα χρήστη για αντίγραφο.");
        if (Inside(root, target) || string.Equals(root, target, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Επιλέξτε θέση αντιγράφου έξω από τον φάκελο δεδομένων.");
        var files = SafeFiles(root).Where(f => !f.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)).ToArray();
        if (files.Any(f => string.Equals(Path.GetRelativePath(root, f), Marker, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Δεσμευμένο όνομα αρχείου στον φάκελο δεδομένων.");
        AtomicLocalFile.Write(target, stream =>
        {
            using var z = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true);
            foreach (var f in files)
                z.CreateEntryFromFile(f, Path.GetRelativePath(root, f).Replace('\\', '/'), CompressionLevel.Optimal);
            using var w = new StreamWriter(z.CreateEntry(Marker).Open());
            w.Write($"ΕΝΦΙΑ Pro – αντίγραφο δεδομένων χρήστη\nΗμερομηνία: {DateTime.Now:dd/MM/yyyy HH:mm}\nΑρχεία: {files.Length}\n");
        });
        return files.Length;
    }

    /// Ελέγχει όλες τις διαδρομές πριν αλλάξει οποιοδήποτε αρχείο· κάθε εγγραφή αντικαθίσταται ατομικά.
    public static (int Written, int Skipped) Import(string zipPath, bool overwrite)
    {
        var root = Root;
        using var lease = new RestoreLease(root);
        RecoverStage(root);
        RejectReparse(root);
        using var z = ZipFile.OpenRead(zipPath);
        if (z.Entries.Count(e => e.FullName == Marker) != 1)
            throw new InvalidOperationException("Το αρχείο δεν είναι έγκυρο αντίγραφο της ΕΝΦΙΑ Pro.");
        var plan = new List<(ZipArchiveEntry Entry, string Destination)>();
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var e in z.Entries)
        {
            if (e.FullName == Marker) continue;
            var name = e.FullName.Replace('\\', '/');
            var isDirectory = name.EndsWith('/');
            var dest = ValidateRelative(root, name, isDirectory);
            if (string.Equals(dest, Path.Combine(root, Marker), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Δεσμευμένο όνομα αρχείου στο αντίγραφο: " + e.FullName);
            if (isDirectory) continue;
            if (Directory.Exists(dest) || !paths.Add(dest) || string.Equals(dest, Path.GetFullPath(zipPath), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Σύγκρουση διαδρομής στο αντίγραφο: " + e.FullName);
            plan.Add((e, dest));
        }
        foreach (var (_, dest) in plan)
            for (var parent = Path.GetDirectoryName(dest); parent != null && Inside(root, parent); parent = Path.GetDirectoryName(parent))
                if (paths.Contains(parent) || File.Exists(parent))
                    throw new InvalidOperationException("Σύγκρουση αρχείου και φακέλου στο αντίγραφο: " + dest);

        var stage = RestoreStage(root);
        var prepared = new List<(string Destination, string Payload, RestoreEntry Entry)>();
        var createdDirectories = new List<string>();
        int skipped = 0;
        Directory.CreateDirectory(stage);
        try
        {
            foreach (var (entry, dest) in plan)
            {
                if (File.Exists(dest) && !overwrite) { skipped++; continue; }
                var payload = Path.Combine(stage, prepared.Count + ".new");
                AtomicLocalFile.Write(payload, output =>
                {
                    using var input = entry.Open();
                    input.CopyTo(output);
                    if (output.Length != entry.Length) throw new InvalidDataException("Ελλιπές αρχείο αντιγράφου.");
                });
                bool hadOriginal = File.Exists(dest);
                if (hadOriginal) CopyDurable(dest, Path.Combine(stage, prepared.Count + ".old"));
                prepared.Add((dest, payload, new RestoreEntry(Path.GetRelativePath(root, dest), hadOriginal)));
            }
            AtomicLocalFile.WriteText(Path.Combine(stage, JournalName), JsonSerializer.Serialize(prepared.Select(p => p.Entry).ToArray()));
            for (int i = 0; i < prepared.Count; i++)
            {
                var item = prepared[i];
                ValidateRelative(root, item.Entry.RelativePath);
                var parent = Path.GetDirectoryName(item.Destination)!;
                var missing = new Stack<string>();
                for (var dir = parent; !Directory.Exists(dir); dir = Path.GetDirectoryName(dir)!)
                    missing.Push(dir);
                while (missing.Count > 0) { var dir = missing.Pop(); Directory.CreateDirectory(dir); createdDirectories.Add(dir); }
                AtomicLocalFile.WriteText(Path.Combine(stage, i + ".intent"), "1");
                CopyDurable(item.Payload, item.Destination);
            }
            AtomicLocalFile.WriteText(Path.Combine(stage, CommittedName), "1");
        }
        catch (Exception failure)
        {
            try { RecoverStage(root); }
            catch (Exception rollback)
            {
                throw new IOException("Η επαναφορά απέτυχε και δεν ολοκληρώθηκε η αναίρεση. Διατηρήθηκαν προσωρινά αντίγραφα στο: " + stage, new AggregateException(failure, rollback));
            }
            foreach (var dir in createdDirectories.AsEnumerable().Reverse())
                try { if (!Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir); }
                catch (IOException) { } catch (UnauthorizedAccessException) { }
            throw;
        }
        // Once committed, failure to remove staging must never roll back the
        // successful transaction. The next startup can retry cleanup.
        try { RetireStage(stage); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        return (prepared.Count, skipped);
    }

    private static bool IsDevice(string name)
    {
        var stem = name.Split('.')[0].TrimEnd().ToUpperInvariant();
        return stem is "CON" or "PRN" or "AUX" or "NUL" ||
            (stem.Length == 4 && (stem.StartsWith("COM") || stem.StartsWith("LPT")) &&
             "123456789¹²³".Contains(stem[3]));
    }
}
