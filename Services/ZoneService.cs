using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace EnfiaPro.Services;

public record ZoneHit(double Price, string Kind, string Unit, string File, bool OutOfZoneFallback, string Note)
{
    public bool RequiresReview { get; init; }
}

public class ZoneService
{
    class Feat
    {
        public double MinX, MinY, MaxX, MaxY, Price; public string Unit = "";
        public List<List<(double X, double Y)[]>> Polys = new();   // πολύγωνο = [εξωτ. δακτύλιος, οπές...]
        public List<(double X, double Y)[]> Lines = new();
    }
    readonly string folder; readonly Dictionary<string, (long Length, DateTime Modified, List<Feat> Features)> cache = new();
    static readonly object LocalWriteLock = new();
    /// Φάκελος χρήστη (εγγράψιμος) με τις ζώνες που έχει εισαγάγει ο ίδιος (lazy cache)· διαβάζεται μαζί με τον φάκελο της εφαρμογής.
    public static string? UserFolderOverride;   // για δοκιμές
    public static string UserFolder => UserFolderOverride ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EnfiaPro", "zones");
    public static string LocalFile => Path.Combine(UserFolder, "local_zones.geojson");
    static bool IsLocal(string file) => Path.GetFullPath(file).Equals(Path.GetFullPath(LocalFile), StringComparison.OrdinalIgnoreCase);
    string[] priceKeys = { "price", "timi_zonis", "zone_price", "tz", "value" };
    string[] unitKeys = { "unit", "dimotiki_enotita", "municipal_unit" };
    double buffer = 25; bool defaultEgsa = false;

    public ZoneService(string zonesFolder)
    {
        folder = zonesFolder;
        var sp = Path.Combine(folder, "schema.json");
        if (File.Exists(sp))
        {
            var r = JsonDocument.Parse(File.ReadAllText(sp)).RootElement;
            if (r.TryGetProperty("priceKeys", out var pk)) priceKeys = pk.EnumerateArray().Select(x => x.GetString()!).ToArray();
            if (r.TryGetProperty("unitKeys", out var uk)) unitKeys = uk.EnumerateArray().Select(x => x.GetString()!).ToArray();
            if (r.TryGetProperty("streetBufferMeters", out var b)) buffer = b.GetDouble();
            if (r.TryGetProperty("crsDefault", out var c)) defaultEgsa = (c.GetString() ?? "").Contains("EGSA", StringComparison.OrdinalIgnoreCase);
        }
    }

    public IEnumerable<string> Files =>
        (Directory.Exists(folder) ? Directory.GetFiles(folder, "*.geojson") : Array.Empty<string>())
        .Concat(Directory.Exists(UserFolder) ? Directory.GetFiles(UserFolder, "*.geojson") : Array.Empty<string>());

    /// Αποθηκεύει μια ζώνη που έδωσε ο χρήστης (από το ValueMaps/πιστοποιητικό ΑΑΔΕ) ώστε την επόμενη φορά η αναζήτηση να γίνεται άμεσα και εκτός σύνδεσης.
    /// Το πολύγωνο δίνεται σε ΕΓΣΑ87 και αποθηκεύεται σε WGS84 (πρότυπο GeoJSON).
    public static void SaveLocalZone(IEnumerable<(double X, double Y)> egsaRing, double price, string unit)
    {
        if (!double.IsFinite(price) || price <= 0) throw new ArgumentOutOfRangeException(nameof(price));
        var input = egsaRing.ToArray();
        if (input.Distinct().Count() < 3 || input.Any(p => !double.IsFinite(p.X) || !double.IsFinite(p.Y)))
            throw new ArgumentException("Απαιτούνται τουλάχιστον τρεις έγκυρες κορυφές.", nameof(egsaRing));
        lock (LocalWriteLock)
        {
        Directory.CreateDirectory(UserFolder);
        var ring = input.Select(p => Geo.Egsa87ToWgs84(p.X, p.Y)).ToList(); if (ring.Count > 0 && ring[0] != ring[^1]) ring.Add(ring[0]);
        var feature = new Dictionary<string, object>
        {
            ["type"] = "Feature",
            ["properties"] = new Dictionary<string, object> { ["price"] = price, ["unit"] = unit, ["source"] = "Εισαγωγή χρήστη " + DateTime.Now.ToString("yyyy-MM-dd") },
            ["geometry"] = new Dictionary<string, object> { ["type"] = "Polygon", ["coordinates"] = new[] { ring.Select(p => new[] { Math.Round(p.Lon, 7), Math.Round(p.Lat, 7) }).ToArray() } }
        };
        var list = new List<object>();
        if (File.Exists(LocalFile))
            { using var d = JsonDocument.Parse(File.ReadAllText(LocalFile)); foreach (var f in d.RootElement.GetProperty("features").EnumerateArray()) list.Add(JsonSerializer.Deserialize<object>(f.GetRawText())!); }
        list.Add(feature);
        AtomicLocalFile.WriteText(LocalFile, JsonSerializer.Serialize(new Dictionary<string, object> { ["type"] = "FeatureCollection", ["features"] = list }));
        }
    }

    /// Αναζήτηση τιμής ζώνης για σημείο ΕΓΣΑ87. fileHint: π.χ. όνομα νομού/δημοτικής ενότητας για περιορισμό φόρτωσης.
    public ZoneHit? LookupEgsa87(double x, double y, string? fileHint = null)
    { var (lon, lat) = Geo.Egsa87ToWgs84(x, y); return Lookup(lon, lat, fileHint); }

    public ZoneHit? Lookup(double lon, double lat, string? fileHint = null)
    {
        if (!double.IsFinite(lon) || !double.IsFinite(lat) || lon < -180 || lon > 180 || lat < -90 || lat > 90)
            throw new ArgumentOutOfRangeException(nameof(lon), "Μη έγκυρες γεωγραφικές συντεταγμένες.");
        var files = Files.Distinct(StringComparer.OrdinalIgnoreCase).Where(f => string.IsNullOrWhiteSpace(fileHint) ||
            Path.GetFileNameWithoutExtension(f).Contains(fileHint, StringComparison.OrdinalIgnoreCase) ||
            Path.GetFullPath(f).Equals(Path.GetFullPath(LocalFile), StringComparison.OrdinalIgnoreCase)).ToList();
        var polygons = new List<(ZoneHit Hit, bool Local)>();
        var streets = new List<(ZoneHit Hit, double Distance)>();
        foreach (var f in files)
        {
            foreach (var ft in Load(f))
            {
                if (lon < ft.MinX - 0.001 || lon > ft.MaxX + 0.001 || lat < ft.MinY - 0.001 || lat > ft.MaxY + 0.001) continue;
                foreach (var pg in ft.Polys)
                    if (Inside(pg[0], lon, lat) && !pg.Skip(1).Any(h => Inside(h, lon, lat)))
                        polygons.Add((new ZoneHit(ft.Price, "Ζώνη περιοχής", ft.Unit, Path.GetFileName(f), false,
                            IsLocal(f) ? "Καταχώριση χρήστη — όχι επίσημο όριο ζώνης." : "") { RequiresReview = IsLocal(f) }, IsLocal(f)));
                foreach (var ln in ft.Lines)
                {
                    double distance = double.MaxValue;
                    for (int i = 0; i + 1 < ln.Length; i++)
                        distance = Math.Min(distance, Geo.DistMeters(lon, lat, ln[i], ln[i + 1]));
                    if (distance <= buffer)
                        streets.Add((new ZoneHit(ft.Price, "Ζώνη οδού", ft.Unit, Path.GetFileName(f), false,
                            $"απόσταση {distance:F0} μ. — επιβεβαιώστε την πρόσοψη του ακινήτου.") { RequiresReview = true }, distance));
                }
            }
        }
        if (streets.Count > 0)
        {
            var street = streets.OrderBy(s => s.Distance).ThenBy(s => s.Hit.File, StringComparer.OrdinalIgnoreCase).ThenBy(s => s.Hit.Price).First().Hit;
            return streets.Select(s => s.Hit.Price).Distinct().Count() > 1
                ? street with { Note = street.Note + " Βρέθηκαν διαφορετικές τιμές οδού." } : street;
        }
        if (polygons.Count > 0)
        {
            var poly = polygons.OrderBy(p => p.Local).ThenBy(p => p.Hit.File, StringComparer.OrdinalIgnoreCase).ThenBy(p => p.Hit.Price).First().Hit;
            return polygons.Select(p => (p.Hit.Price, p.Hit.Unit)).Distinct().Count() > 1
                ? poly with { RequiresReview = true, Note = (poly.Note + " Επικαλυπτόμενες ζώνες με διαφορετικά στοιχεία — απαιτείται επιβεβαίωση.").Trim() } : poly;
        }
        // εκτός ζώνης: χαμηλότερη τιμή της δημοτικής ενότητας (αρχείου)
        // A minimum is only a candidate, and only for a named, matching
        // area. User polygons are never a complete municipal dataset.
        if (string.IsNullOrWhiteSpace(fileHint)) return null;
        var all = files.Where(f => !Path.GetFullPath(f).Equals(Path.GetFullPath(LocalFile), StringComparison.OrdinalIgnoreCase))
            .SelectMany(f => Load(f).Select(ft => (f, ft))).Where(t => t.ft.Price > 0 &&
                string.Equals(t.ft.Unit.Trim(), fileHint.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (all.Count == 0) return null;
        var min = all.OrderBy(t => t.ft.Price).First();
        return new ZoneHit(min.ft.Price, "Εκτός ζώνης", min.ft.Unit, Path.GetFileName(min.f), true,
            "Χαμηλότερη τιμή αρχείου – ελέγξτε ότι το αρχείο αντιστοιχεί στη σωστή δημοτική ενότητα.");
    }

    static bool Inside((double X, double Y)[] r, double x, double y)
    {
        bool c = false;
        for (int i = 0, j = r.Length - 1; i < r.Length; j = i++)
            if ((r[i].Y > y) != (r[j].Y > y) && x < (r[j].X - r[i].X) * (y - r[i].Y) / (r[j].Y - r[i].Y) + r[i].X) c = !c;
        return c;
    }

    List<Feat> Load(string file)
    {
        var info = new FileInfo(file);
        if (cache.TryGetValue(file, out var c) && c.Length == info.Length && c.Modified == info.LastWriteTimeUtc) return c.Features;
        var list = new List<Feat>();
        using var doc = JsonDocument.Parse(File.ReadAllText(file));
        bool isLocal = IsLocal(file);
        bool egsa = !isLocal && defaultEgsa; var root = doc.RootElement;
        if (!isLocal && root.TryGetProperty("crs", out var crs))
        {
            var declared = crs.ToString();
            if (declared.Contains("2100")) egsa = true;
            else if (declared.Contains("4326") || declared.Contains("CRS84", StringComparison.OrdinalIgnoreCase)) egsa = false;
        }
        foreach (var f in root.GetProperty("features").EnumerateArray())
        {
            var ft = new Feat(); var pr = f.GetProperty("properties");
            foreach (var k in isLocal ? new[] { "price" } : priceKeys) if (Find(pr, k) is JsonElement v) { ft.Price = ParseNum(v); break; }
            foreach (var k in isLocal ? new[] { "unit" } : unitKeys) if (Find(pr, k) is JsonElement u) { ft.Unit = u.ToString(); break; }
            if (!double.IsFinite(ft.Price) || ft.Price <= 0) continue;
            var g = f.GetProperty("geometry"); var coords = g.GetProperty("coordinates");
            switch (g.GetProperty("type").GetString())
            {
                case "Polygon": ft.Polys.Add(Rings(coords, egsa)); break;
                case "MultiPolygon": foreach (var p in coords.EnumerateArray()) ft.Polys.Add(Rings(p, egsa)); break;
                case "LineString": ft.Lines.Add(Pts(coords, egsa)); break;
                case "MultiLineString": foreach (var l in coords.EnumerateArray()) ft.Lines.Add(Pts(l, egsa)); break;
                default: continue;
            }
            ft.Polys.RemoveAll(p => p.Count == 0 || p[0].Length < 3 || p.Any(r => r.Any(q => !double.IsFinite(q.X) || !double.IsFinite(q.Y))));
            ft.Lines.RemoveAll(l => l.Length < 2 || l.Any(q => !double.IsFinite(q.X) || !double.IsFinite(q.Y)));
            var pts = ft.Polys.SelectMany(p => p[0]).Concat(ft.Lines.SelectMany(l => l)).ToList();
            if (pts.Count == 0) continue;
            ft.MinX = pts.Min(p => p.X); ft.MaxX = pts.Max(p => p.X); ft.MinY = pts.Min(p => p.Y); ft.MaxY = pts.Max(p => p.Y);
            list.Add(ft);
        }
        cache[file] = (info.Length, info.LastWriteTimeUtc, list);
        return list;
    }
    static JsonElement? Find(JsonElement o, string key)
    { foreach (var p in o.EnumerateObject()) if (p.Name.Equals(key, StringComparison.OrdinalIgnoreCase)) return p.Value; return null; }
    static double ParseNum(JsonElement v)
    {
        if (v.ValueKind == JsonValueKind.Number) return v.GetDouble();
        if (v.ValueKind != JsonValueKind.String) return 0;
        var s = (v.GetString() ?? "").Trim();
        // Greek grouping/decimal convention, then unambiguous plain dot
        // decimals. Never strip a dot from a non-grouped decimal such as 1500.50.
        if (Regex.IsMatch(s, @"^\d{1,3}(?:\.\d{3})+(?:,\d+)?$"))
            s = s.Replace(".", "").Replace(',', '.');
        else if (Regex.IsMatch(s, @"^\d+(?:,\d+)?$"))
            s = s.Replace(',', '.');
        else if (!Regex.IsMatch(s, @"^\d+\.\d+$")) return 0;
        return double.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var d) ? d : 0;
    }
    static (double, double)[] Pts(JsonElement a, bool egsa) => a.EnumerateArray().Select(p =>
    { double x = p[0].GetDouble(), y = p[1].GetDouble(); return egsa ? Geo.Egsa87ToWgs84(x, y) : (x, y); }).ToArray();
    static List<(double X, double Y)[]> Rings(JsonElement a, bool egsa) => a.EnumerateArray().Select(r => Pts(r, egsa)).ToList();
}
