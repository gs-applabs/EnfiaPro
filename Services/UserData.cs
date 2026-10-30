using System.IO;
using System.IO.Compression;
namespace EnfiaPro.Services;

/// Αντίγραφο ασφαλείας / μεταφορά των δεδομένων χρήστη (%APPDATA%\EnfiaPro): ρυθμίσεις, βιβλιοθήκη εγγράφων (OCR/διορθώσεις), cache ζωνών, κατάσταση ελέγχου νόμων, σχέδια κανόνων, αυτόματη αποθήκευση.
/// Επαναφορά σε άλλον υπολογιστή = «Επαναφορά από αντίγραφο…» (ή αντιγραφή του φακέλου με το χέρι).
public static class UserData
{
    public static string? FolderOverride;   // για δοκιμές
    public static string Folder => FolderOverride ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EnfiaPro");

    /// Δημιουργεί ZIP με όλα τα αρχεία του φακέλου δεδομένων. Επιστρέφει το πλήθος αρχείων.
    public static int Export(string zipPath)
    {
        var root = Folder; if (!Directory.Exists(root)) throw new InvalidOperationException("Δεν υπάρχουν δεδομένα χρήστη για αντίγραφο (δεν έχει δημιουργηθεί ο φάκελος " + root + ").");
        if (File.Exists(zipPath)) File.Delete(zipPath);
        int n = 0;
        using var z = ZipFile.Open(zipPath, ZipArchiveMode.Create);
        foreach (var f in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(root, f).Replace('\\', '/');
            if (rel.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)) continue;
            try { z.CreateEntryFromFile(f, rel, CompressionLevel.Optimal); n++; } catch (IOException) { /* αρχείο σε χρήση: παραλείπεται */ }
        }
        var info = z.CreateEntry("_ENFIAPRO_BACKUP.txt"); using (var w = new StreamWriter(info.Open())) w.Write($"ΕΝΦΙΑ Pro – αντίγραφο δεδομένων χρήστη\nΗμερομηνία: {DateTime.Now:dd/MM/yyyy HH:mm}\nΑρχεία: {n}\nΕπαναφορά: Αρχείο → Επαναφορά δεδομένων από αντίγραφο…\n");
        return n;
    }

    /// Επαναφορά: αντιγράφει τα αρχεία του ZIP στον φάκελο δεδομένων. overwrite=false → διατηρεί τα υπάρχοντα. Προστασία από «zip-slip».
    public static (int Written, int Skipped) Import(string zipPath, bool overwrite)
    {
        var root = Path.GetFullPath(Folder); Directory.CreateDirectory(root); int w = 0, s = 0;
        using var z = ZipFile.OpenRead(zipPath);
        if (!z.Entries.Any(e => e.FullName == "_ENFIAPRO_BACKUP.txt")) throw new InvalidOperationException("Το αρχείο δεν είναι αντίγραφο της ΕΝΦΙΑ Pro (λείπει το _ENFIAPRO_BACKUP.txt).");
        foreach (var e in z.Entries)
        {
            if (e.FullName == "_ENFIAPRO_BACKUP.txt" || e.FullName.EndsWith("/")) continue;
            var dest = Path.GetFullPath(Path.Combine(root, e.FullName.Replace('/', Path.DirectorySeparatorChar)));
            if (!dest.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Μη ασφαλής διαδρομή στο αντίγραφο: " + e.FullName);
            if (File.Exists(dest) && !overwrite) { s++; continue; }
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!); e.ExtractToFile(dest, true); w++;
        }
        return (w, s);
    }
}
