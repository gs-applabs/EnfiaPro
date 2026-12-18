using System.IO;
using System.Text.Json;
namespace EnfiaPro.Services;

/// Διοικητική υπαγωγή σημείου/πολυγώνου (Περιφέρεια, Νομός, Δήμος, Δημ. Ενότητα, Κοινότητα) από GeoJSON στο Data/admin.
public class AdminService
{
    record Poly(string Level, string Name, (double X, double Y)[][] Rings, double MinX, double MinY, double MaxX, double MaxY);
    readonly List<Poly> polys = new(); string[] levelKeys = { "level" }, nameKeys = { "name_el", "name" }; bool egsaDefault;
    public bool Loaded => polys.Count > 0;

    public AdminService(string folder)
    {
        if (!Directory.Exists(folder)) return;
        var sp = Path.Combine(folder, "schema.json");
        if (File.Exists(sp)) { var r = JsonDocument.Parse(File.ReadAllText(sp)).RootElement;
            if (r.TryGetProperty("levelKeys", out var l)) levelKeys = l.EnumerateArray().Select(x => x.GetString()!).ToArray();
            if (r.TryGetProperty("nameKeys", out var n)) nameKeys = n.EnumerateArray().Select(x => x.GetString()!).ToArray();
            if (r.TryGetProperty("crsDefault", out var c)) egsaDefault = (c.GetString() ?? "").Contains("EGSA", StringComparison.OrdinalIgnoreCase); }
        foreach (var f in Directory.GetFiles(folder, "*.geojson")) Load(f);
    }

    void Load(string file)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(file)); var root = doc.RootElement;
        bool egsa = egsaDefault || (root.TryGetProperty("crs", out var crs) && crs.ToString().Contains("2100"));
        foreach (var ft in root.GetProperty("features").EnumerateArray())
        {
            var pr = ft.GetProperty("properties"); string lvl = Get(pr, levelKeys).Trim(), name = Get(pr, nameKeys).Trim();
            if (lvl.Length == 0 || name.Length == 0) continue;
            var g = ft.GetProperty("geometry"); var c = g.GetProperty("coordinates");
            var list = g.GetProperty("type").GetString() switch { "Polygon" => new[] { c }, "MultiPolygon" => c.EnumerateArray().ToArray(), _ => Array.Empty<JsonElement>() };
            foreach (var pg in list)
            {
                var rings = pg.EnumerateArray().Select(r => r.EnumerateArray().Select(p =>
                { double x = p[0].GetDouble(), y = p[1].GetDouble(); var t = egsa ? Geo.Egsa87ToWgs84(x, y) : (x, y); return (X: t.Item1, Y: t.Item2); }).ToArray()).ToArray();
                if (rings.Length == 0 || rings[0].Length < 3 || rings.Any(r => r.Length < 3 || r.Any(p => !double.IsFinite(p.X) || !double.IsFinite(p.Y)))) continue;
                var o = rings[0];
                polys.Add(new Poly(lvl, name, rings, o.Min(p => p.X), o.Min(p => p.Y), o.Max(p => p.X), o.Max(p => p.Y)));
            }
        }
    }
    static string Get(JsonElement o, string[] keys)
    { foreach (var k in keys) foreach (var p in o.EnumerateObject()) if (p.Name.Equals(k, StringComparison.OrdinalIgnoreCase)) return p.Value.ToString(); return ""; }

    static bool In((double X, double Y)[] r, double x, double y)
    { bool c = false; for (int i = 0, j = r.Length - 1; i < r.Length; j = i++)
        if ((r[i].Y > y) != (r[j].Y > y) && x < (r[j].X - r[i].X) * (y - r[i].Y) / (r[j].Y - r[i].Y) + r[i].X) c = !c; return c; }

    Dictionary<string, string[]> Candidates(double lon, double lat) =>
        polys.Where(p => lon >= p.MinX && lon <= p.MaxX && lat >= p.MinY && lat <= p.MaxY && In(p.Rings[0], lon, lat) && !p.Rings.Skip(1).Any(h => In(h, lon, lat)))
             .GroupBy(p => p.Level).ToDictionary(g => g.Key, g => g.Select(p => p.Name).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToArray());

    public Dictionary<string, string> Resolve(double lon, double lat) =>
        Candidates(lon, lat).Where(kv => kv.Value.Length == 1).ToDictionary(kv => kv.Key, kv => kv.Value[0]);

    /// Sampling vertices and center is indicative, not a full polygon overlay.
    /// Conflicting or uncovered levels must not silently overwrite property data.
    public (Dictionary<string, string> Center, List<string> Warnings) ResolvePolygon(IList<(double X, double Y)> egsaPts)
    {
        if (egsaPts.Count == 0 || egsaPts.Any(p => !double.IsFinite(p.X) || !double.IsFinite(p.Y)))
            throw new ArgumentException("Απαιτούνται έγκυρες συντεταγμένες.", nameof(egsaPts));
        var pts = egsaPts.Select(p => Geo.Egsa87ToWgs84(p.X, p.Y)).ToList();
        var center = Candidates(pts.Average(p => p.Lon), pts.Average(p => p.Lat));
        var samples = new[] { center }.Concat(pts.Select(p => Candidates(p.Lon, p.Lat))).ToArray();
        var levels = samples.SelectMany(s => s.Keys).Distinct().OrderBy(x => x).ToArray();
        var result = new Dictionary<string, string>();
        var warnings = new List<string>();
        foreach (var level in levels)
        {
            var names = samples.SelectMany(s => s.TryGetValue(level, out var n) ? n : Array.Empty<string>()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            if (names.Length > 1)
                warnings.Add($"Αμφίβολη διοικητική υπαγωγή ({level}: {string.Join(" / ", names)}). Απαιτείται χειροκίνητη επιβεβαίωση.");
            else if (samples.Any(s => !s.ContainsKey(level)))
                warnings.Add($"Ελλιπής κάλυψη ορίων ({level}) στο κέντρο ή στις κορυφές. Απαιτείται χειροκίνητη επιβεβαίωση.");
            else if (names.Length == 1)
                result[level] = names[0];
        }
        if (levels.Length == 0) warnings.Add("Δεν βρέθηκε διοικητική υπαγωγή στα διαθέσιμα όρια.");
        return (result, warnings);
    }
}
