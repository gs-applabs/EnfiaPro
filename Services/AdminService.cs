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
            var pr = ft.GetProperty("properties"); string lvl = Get(pr, levelKeys), name = Get(pr, nameKeys);
            var g = ft.GetProperty("geometry"); var c = g.GetProperty("coordinates");
            var list = g.GetProperty("type").GetString() switch { "Polygon" => new[] { c }, "MultiPolygon" => c.EnumerateArray().ToArray(), _ => Array.Empty<JsonElement>() };
            foreach (var pg in list)
            {
                var rings = pg.EnumerateArray().Select(r => r.EnumerateArray().Select(p =>
                { double x = p[0].GetDouble(), y = p[1].GetDouble(); var t = egsa ? Geo.Egsa87ToWgs84(x, y) : (x, y); return (X: t.Item1, Y: t.Item2); }).ToArray()).ToArray();
                if (rings.Length == 0) continue; var o = rings[0];
                polys.Add(new Poly(lvl, name, rings, o.Min(p => p.X), o.Min(p => p.Y), o.Max(p => p.X), o.Max(p => p.Y)));
            }
        }
    }
    static string Get(JsonElement o, string[] keys)
    { foreach (var k in keys) foreach (var p in o.EnumerateObject()) if (p.Name.Equals(k, StringComparison.OrdinalIgnoreCase)) return p.Value.ToString(); return ""; }

    static bool In((double X, double Y)[] r, double x, double y)
    { bool c = false; for (int i = 0, j = r.Length - 1; i < r.Length; j = i++)
        if ((r[i].Y > y) != (r[j].Y > y) && x < (r[j].X - r[i].X) * (y - r[i].Y) / (r[j].Y - r[i].Y) + r[i].X) c = !c; return c; }

    public Dictionary<string, string> Resolve(double lon, double lat) =>
        polys.Where(p => lon >= p.MinX && lon <= p.MaxX && lat >= p.MinY && lat <= p.MaxY && In(p.Rings[0], lon, lat) && !p.Rings.Skip(1).Any(h => In(h, lon, lat)))
             .GroupBy(p => p.Level).ToDictionary(g => g.Key, g => g.First().Name);

    /// Για πολύγωνο τοπογραφικού (ΕΓΣΑ87): ελέγχει όλες τις κορυφές + κέντρο. Επιστρέφει αποτέλεσμα κέντρου και προειδοποίηση αν οι κορυφές ανήκουν σε άλλη κοινότητα/δήμο.
    public (Dictionary<string, string> Center, List<string> Warnings) ResolvePolygon(IList<(double X, double Y)> egsaPts)
    {
        var w = new List<string>(); var pts = egsaPts.Select(p => Geo.Egsa87ToWgs84(p.X, p.Y)).ToList();
        var center = Resolve(pts.Average(p => p.Lon), pts.Average(p => p.Lat));
        foreach (var p in pts)
        {
            var r = Resolve(p.Lon, p.Lat);
            foreach (var kv in center) if (r.TryGetValue(kv.Key, out var n) && n != kv.Value)
            { w.Add($"Το ακίνητο εκτείνεται σε περισσότερες από μία υποδιαιρέσεις ({kv.Key}: {kv.Value} / {n}). Χρειάζεται χειροκίνητη επιβεβαίωση."); return (center, w); }
        }
        return (center, w);
    }
}
