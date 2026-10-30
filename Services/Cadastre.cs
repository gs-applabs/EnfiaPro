using System.IO;
using System.IO.Compression;
using System.Text;
namespace EnfiaPro.Services;

/// Γεωτεμάχιο από ΚΑΕΚ: διαβάζει τα ανοιχτά δεδομένα του Ελληνικού Κτηματολογίου (data.gov.gr, «Γεωτεμάχια (όρια και ΚΑΕΚ)», shapefile ΕΓΣΑ87,
/// ένα .zip ανά Περιφέρεια) και επιστρέφει το πολύγωνο του ακινήτου. Δεν υπάρχει δημόσιο API ερώτησης ανά ΚΑΕΚ· το αρχείο της Περιφέρειας κατεβαίνει μία φορά από τον χρήστη.
/// Επιστρέφει γεωμετρία/εμβαδόν γεωτεμαχίου – ΟΧΙ αξία (η αξία προκύπτει από ζώνη/αντικειμενικό σύστημα).
public static class CadastreService
{
    public record Parcel(string Kaek, List<(double X, double Y)> Ring, double Area, double Perimeter, int RecordNumber);

    public static string Normalize(string? kaek) => new string((kaek ?? "").Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

    /// path: .zip της Περιφέρειας ή απευθείας .shp (με το .dbf δίπλα του). Επιστρέφει null αν δεν βρεθεί ο ΚΑΕΚ.
    public static Parcel? FindByKaek(string path, string kaek)
    {
        string want = Normalize(kaek);
        if (want.Length < 6) throw new ArgumentException("Μη έγκυρος ΚΑΕΚ.");
        string? tmp = null; string shp = path;
        try
        {
            if (path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                tmp = Path.Combine(Path.GetTempPath(), "enfia_kaek_" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(tmp);
                using var zip = ZipFile.OpenRead(path);
                var es = zip.Entries.Where(e => e.FullName.EndsWith(".shp", StringComparison.OrdinalIgnoreCase)).ToList();
                if (es.Count == 0) throw new InvalidDataException("Το zip δεν περιέχει αρχείο .shp.");
                foreach (var shpEntry in es)
                {
                    string stem = shpEntry.FullName[..^4];
                    var dbfEntry = zip.Entries.FirstOrDefault(e => string.Equals(e.FullName, stem + ".dbf", StringComparison.OrdinalIgnoreCase));
                    if (dbfEntry == null) continue;
                    string local = Path.Combine(tmp, "p" + Math.Abs(stem.GetHashCode()));
                    shpEntry.ExtractToFile(local + ".shp", true); dbfEntry.ExtractToFile(local + ".dbf", true);
                    var found = FindInFiles(local + ".shp", want);
                    if (found != null) return found;
                    File.Delete(local + ".shp"); File.Delete(local + ".dbf");
                }
                return null;
            }
            return FindInFiles(shp, want);
        }
        finally { if (tmp != null) try { Directory.Delete(tmp, true); } catch { } }
    }

    static Parcel? FindInFiles(string shpPath, string want)
    {
        string dbfPath = Path.ChangeExtension(shpPath, ".dbf");
        if (!File.Exists(dbfPath)) throw new FileNotFoundException("Λείπει το αρχείο .dbf δίπλα στο .shp.", dbfPath);
        int index = FindDbfRecord(dbfPath, want, out string kaekText);
        if (index < 0) return null;
        var ring = ReadPolygonRecord(shpPath, index);
        if (ring == null || ring.Count < 3) throw new InvalidDataException("Το γεωτεμάχιο δεν έχει έγκυρο πολύγωνο.");
        return new Parcel(kaekText, ring, PolygonArea(ring), PolygonPerimeter(ring), index + 1);
    }

    /// Επιστρέφει τον δείκτη εγγραφής (0-based) της γραμμής του DBF με ΚΑΕΚ = want ή −1.
    public static int FindDbfRecord(string dbfPath, string want, out string kaekText)
    {
        kaekText = "";
        using var fs = new FileStream(dbfPath, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16);
        var head = new byte[32]; if (fs.Read(head, 0, 32) < 32) throw new InvalidDataException("Μη έγκυρο DBF.");
        int count = BitConverter.ToInt32(head, 4), hdrLen = BitConverter.ToUInt16(head, 8), recLen = BitConverter.ToUInt16(head, 10);
        var fields = new List<(string Name, int Len, int Off)>(); int off = 1;
        fs.Position = 32;
        var fd = new byte[32];
        while (fs.Position < hdrLen - 1)
        {
            if (fs.Read(fd, 0, 32) < 32 || fd[0] == 0x0D) break;
            string name = Encoding.ASCII.GetString(fd, 0, 11).TrimEnd('\0', ' '); int len = fd[16];
            fields.Add((name, len, off)); off += len;
        }
        int ki = fields.FindIndex(f => f.Name.Contains("KAEK", StringComparison.OrdinalIgnoreCase));
        if (ki < 0) ki = fields.FindIndex(f => f.Name.Contains("ΚΑΕΚ", StringComparison.OrdinalIgnoreCase));
        if (ki < 0) throw new InvalidDataException("Το DBF δεν έχει πεδίο ΚΑΕΚ (αναμενόμενο όνομα: KAEK).");
        var (_, klen, koff) = fields[ki];
        fs.Position = hdrLen; var buf = new byte[recLen * 2048];
        int idx = 0;
        while (idx < count)
        {
            int n = Math.Min(2048, count - idx), read = fs.Read(buf, 0, n * recLen); int got = read / recLen;
            if (got == 0) break;
            for (int i = 0; i < got; i++)
            {
                string v = Normalize(Encoding.ASCII.GetString(buf, i * recLen + koff, klen));
                if (v == want) { kaekText = v; return idx + i; }
            }
            idx += got;
        }
        return -1;
    }

    /// Διαβάζει το πολύγωνο της εγγραφής record (0-based) από .shp (τύποι 5, 15, 25): επιστρέφει τον μεγαλύτερο εξωτερικό δακτύλιο.
    public static List<(double X, double Y)>? ReadPolygonRecord(string shpPath, int record)
    {
        using var fs = new FileStream(shpPath, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16);
        using var br = new BinaryReader(fs);
        fs.Position = 100;
        for (int i = 0; ; i++)
        {
            if (fs.Position + 8 > fs.Length) return null;
            br.ReadBytes(4); int lenWords = ToBigEndian(br.ReadBytes(4)); long start = fs.Position, end = start + lenWords * 2L;
            if (i == record)
            {
                int type = br.ReadInt32();
                if (type == 0) return null;
                if (type is not (5 or 15 or 25)) throw new InvalidDataException($"Τύπος γεωμετρίας {type} δεν υποστηρίζεται (αναμένεται πολύγωνο).");
                fs.Position += 32; int parts = br.ReadInt32(), pts = br.ReadInt32();
                var pi = new int[parts]; for (int k = 0; k < parts; k++) pi[k] = br.ReadInt32();
                var xy = new List<(double, double)>(pts); for (int k = 0; k < pts; k++) xy.Add((br.ReadDouble(), br.ReadDouble()));
                List<(double X, double Y)>? best = null; double bestA = -1;
                for (int k = 0; k < parts; k++)
                {
                    int a = pi[k], b = k + 1 < parts ? pi[k + 1] : pts; var ring = xy.GetRange(a, b - a).Select(p => (p.Item1, p.Item2)).ToList();
                    if (ring.Count > 1 && ring[0] == ring[^1]) ring.RemoveAt(ring.Count - 1);
                    double ar = PolygonArea(ring); if (ar > bestA) { bestA = ar; best = ring; }
                }
                return best;
            }
            fs.Position = end;
        }
    }
    static int ToBigEndian(byte[] b) => (b[0] << 24) | (b[1] << 16) | (b[2] << 8) | b[3];

    public static double PolygonArea(List<(double X, double Y)> q) { double a = 0; for (int i = 0; i < q.Count; i++) { var (x1, y1) = q[i]; var (x2, y2) = q[(i + 1) % q.Count]; a += x1 * y2 - x2 * y1; } return Math.Abs(a) / 2; }
    public static double PolygonPerimeter(List<(double X, double Y)> q) { double p = 0; for (int i = 0; i < q.Count; i++) { var (x1, y1) = q[i]; var (x2, y2) = q[(i + 1) % q.Count]; p += Math.Sqrt((x2 - x1) * (x2 - x1) + (y2 - y1) * (y2 - y1)); } return p; }
}
