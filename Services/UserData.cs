using System.IO;
using System.IO.Compression;
namespace EnfiaPro.Services;

/// Αντίγραφο ασφαλείας / μεταφορά των δεδομένων χρήστη (%APPDATA%\EnfiaPro): ρυθμίσεις, βιβλιοθήκη εγγράφων (OCR/διορθώσεις), cache ζωνών, κατάσταση ελέγχου νόμων, σχέδια κανόνων, αυτόματη αποθήκευση.
/// Επαναφορά σε άλλον υπολογιστή = «Επαναφορά από αντίγραφο…» (ή αντιγραφή του φακέλου με το χέρι).
public static class UserData
{
    public static string? FolderOverride;   // για δοκιμές
    public static string Folder => FolderOverride ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EnfiaPro");

    private const string Marker = "_ENFIAPRO_BACKUP.txt";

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
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Folder));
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
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Folder));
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
            var parts = (isDirectory ? name[..^1] : name).Split('/');
            if (parts.Any(p => p.Length == 0 || p is "." or ".." || p.EndsWith('.') || p.EndsWith(' ') ||
                p.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || IsDevice(p)))
                throw new InvalidOperationException("Μη ασφαλής διαδρομή στο αντίγραφο: " + e.FullName);
            var dest = Path.GetFullPath(Path.Combine(root, Path.Combine(parts)));
            if (!Inside(root, dest)) throw new InvalidOperationException("Μη ασφαλής διαδρομή στο αντίγραφο: " + e.FullName);
            var current = root;
            foreach (var part in parts) { current = Path.Combine(current, part); RejectReparse(current); }
            if (isDirectory) continue;
            if (Directory.Exists(dest) || !paths.Add(dest) || string.Equals(dest, Path.GetFullPath(zipPath), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Σύγκρουση διαδρομής στο αντίγραφο: " + e.FullName);
            plan.Add((e, dest));
        }
        foreach (var (_, dest) in plan)
            for (var parent = Path.GetDirectoryName(dest); parent != null && Inside(root, parent); parent = Path.GetDirectoryName(parent))
                if (paths.Contains(parent) || File.Exists(parent))
                    throw new InvalidOperationException("Σύγκρουση αρχείου και φακέλου στο αντίγραφο: " + dest);

        var stage = Directory.CreateTempSubdirectory("enfia-restore-").FullName;
        var prepared = new List<(string Destination, string Payload, string? Original)>();
        var applied = new List<(string Destination, string? Original)>();
        var createdDirectories = new List<string>();
        bool retainStage = false;
        int skipped = 0;
        try
        {
            // Read the complete archive and capture originals before touching live files.
            foreach (var (entry, dest) in plan)
            {
                if (File.Exists(dest) && !overwrite) { skipped++; continue; }
                var payload = Path.Combine(stage, prepared.Count + ".new");
                using (var input = entry.Open())
                using (var output = new FileStream(payload, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    input.CopyTo(output);
                    if (output.Length != entry.Length) throw new InvalidDataException("Ελλιπές αρχείο αντιγράφου.");
                }
                string? original = null;
                if (File.Exists(dest))
                {
                    original = Path.Combine(stage, prepared.Count + ".old");
                    File.Copy(dest, original, false);
                }
                prepared.Add((dest, payload, original));
            }
            foreach (var item in prepared)
            {
                var parent = Path.GetDirectoryName(item.Destination)!;
                var missing = new Stack<string>();
                for (var dir = parent; !Directory.Exists(dir); dir = Path.GetDirectoryName(dir)!)
                    missing.Push(dir);
                while (missing.Count > 0) { var dir = missing.Pop(); Directory.CreateDirectory(dir); createdDirectories.Add(dir); }
                AtomicLocalFile.Write(item.Destination, stream => { using var input = File.OpenRead(item.Payload); input.CopyTo(stream); });
                applied.Add((item.Destination, item.Original));
            }
            return (applied.Count, skipped);
        }
        catch (Exception failure)
        {
            var rollbackErrors = new List<Exception>();
            foreach (var (dest, original) in applied.AsEnumerable().Reverse())
                try
                {
                    if (original is null) File.Delete(dest);
                    else AtomicLocalFile.Write(dest, stream => { using var input = File.OpenRead(original); input.CopyTo(stream); });
                }
                catch (Exception ex) { rollbackErrors.Add(ex); }
            foreach (var dir in createdDirectories.AsEnumerable().Reverse())
                try { if (!Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir); }
                catch (IOException) { } catch (UnauthorizedAccessException) { }
            if (rollbackErrors.Count > 0)
            {
                retainStage = true;
                throw new IOException("Η επαναφορά απέτυχε και δεν ολοκληρώθηκε η αναίρεση. Διατηρήθηκαν προσωρινά αντίγραφα στο: " + stage, new AggregateException(new[] { failure }.Concat(rollbackErrors)));
            }
            throw;
        }
        finally
        {
            if (!retainStage) try { Directory.Delete(stage, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    private static bool IsDevice(string name)
    {
        var stem = name.Split('.')[0].TrimEnd().ToUpperInvariant();
        return stem is "CON" or "PRN" or "AUX" or "NUL" ||
            (stem.Length == 4 && (stem.StartsWith("COM") || stem.StartsWith("LPT")) &&
             "123456789¹²³".Contains(stem[3]));
    }
}
