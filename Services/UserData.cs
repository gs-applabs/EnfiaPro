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

        int w = 0, s = 0;
        foreach (var (entry, dest) in plan)
        {
            if (File.Exists(dest) && !overwrite) { s++; continue; }
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            AtomicLocalFile.Write(dest, stream => { using var input = entry.Open(); input.CopyTo(stream); });
            w++;
        }
        return (w, s);
    }

    private static bool IsDevice(string name)
    {
        var stem = name.Split('.')[0].TrimEnd().ToUpperInvariant();
        return stem is "CON" or "PRN" or "AUX" or "NUL" ||
            (stem.Length == 4 && (stem.StartsWith("COM") || stem.StartsWith("LPT")) &&
             "123456789¹²³".Contains(stem[3]));
    }
}
