using System.Globalization;
using System.IO;
using EnfiaPro.Models;
namespace EnfiaPro.Services;

public static class TopoService
{
    /// CSV/TXT: "X;Y" ανά γραμμή (ΕΓΣΑ87) με σειρά κορυφών. Εμβαδόν με τον τύπο του Gauss (shoelace).
    public static (List<(double, double)> pts, double area, double perimeter) Load(string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        var pts = ext == ".dxf" ? LoadDxf(path) : ext is ".geojson" or ".json" ? LoadGeoJson(path) : ext == ".kml" ? LoadKml(path) : LoadText(path);
        return Measure(pts);
    }

    static (List<(double, double)>, double, double) Measure(List<(double, double)> pts)
    {
        double a = 0, p = 0;
        for (int i = 0; i < pts.Count; i++)
        {
            var (x1, y1) = pts[i]; var (x2, y2) = pts[(i + 1) % pts.Count];
            a += x1 * y2 - x2 * y1; p += Math.Sqrt((x2 - x1) * (x2 - x1) + (y2 - y1) * (y2 - y1));
        }
        return (pts, Math.Abs(a) / 2, p);
    }
    static double Area(List<(double X, double Y)> q) { double a = 0; for (int i = 0; i < q.Count; i++) { var (x1, y1) = q[i]; var (x2, y2) = q[(i + 1) % q.Count]; a += x1 * y2 - x2 * y1; } return Math.Abs(a) / 2; }

    /// DXF (ASCII): το μεγαλύτερο πολύγωνο (LWPOLYLINE ή POLYLINE/VERTEX) σε ΕΓΣΑ87 – το τυπικό τοπογραφικό διάγραμμα μηχανικού.
    public static List<(double, double)> LoadDxf(string path)
    {
        var lines = File.ReadAllLines(path); var polys = new List<List<(double X, double Y)>>(); List<(double X, double Y)>? cur = null; string entity = ""; double? px = null;
        for (int i = 0; i + 1 < lines.Length; i += 2)
        {
            var code = lines[i].Trim(); var val = lines[i + 1].Trim();
            if (code == "0")
            {
                if (cur != null && (val is not "VERTEX")) { if (cur.Count >= 3) polys.Add(cur); cur = null; }
                entity = val; px = null;
                if (val is "LWPOLYLINE" or "POLYLINE") cur = new();
                continue;
            }
            if (cur == null) continue;
            if (code == "10" && double.TryParse(val.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var x)) px = x;
            else if (code == "20" && px.HasValue && double.TryParse(val.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var y)) { cur.Add((px.Value, y)); px = null; }
        }
        if (cur != null && cur.Count >= 3) polys.Add(cur);
        if (polys.Count == 0) throw new InvalidDataException("Δεν βρέθηκε πολυγραμμή (LWPOLYLINE/POLYLINE) στο αρχείο DXF. Εξαγάγετε το οικόπεδο ως κλειστή πολυγραμμή ή χρησιμοποιήστε αρχείο X;Y.");
        var best = polys.OrderByDescending(Area).First();
        if (best.Count > 1 && best[0] == best[^1]) best.RemoveAt(best.Count - 1);
        return best.Select(p => (p.X, p.Y)).ToList();
    }

    /// GeoJSON με συντεταγμένες ΕΓΣΑ87 (EPSG:2100): το μεγαλύτερο εξωτερικό όριο Polygon/MultiPolygon.
    public static List<(double, double)> LoadGeoJson(string path)
    {
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path)); var rings = new List<List<(double X, double Y)>>();
        void Walk(System.Text.Json.JsonElement e)
        {
            if (e.ValueKind == System.Text.Json.JsonValueKind.Object)
            {
                if (e.TryGetProperty("geometry", out var g) && g.ValueKind == System.Text.Json.JsonValueKind.Object) { Walk(g); return; }
                if (e.TryGetProperty("features", out var fs)) { foreach (var f in fs.EnumerateArray()) Walk(f); return; }
                if (e.TryGetProperty("type", out var t) && e.TryGetProperty("coordinates", out var c))
                {
                    if (t.GetString() == "Polygon") rings.Add(Ring(c[0]));
                    else if (t.GetString() == "MultiPolygon") foreach (var pg in c.EnumerateArray()) rings.Add(Ring(pg[0]));
                }
            }
        }
        static List<(double X, double Y)> Ring(System.Text.Json.JsonElement r) => r.EnumerateArray().Select(p => (p[0].GetDouble(), p[1].GetDouble())).ToList();
        Walk(doc.RootElement);
        if (rings.Count == 0) throw new InvalidDataException("Δεν βρέθηκε Polygon στο GeoJSON.");
        var best = rings.OrderByDescending(Area).First();
        if (best[0].X is > -400 and < 400) best = best.Select(p => Geo.Wgs84ToEgsa87(p.X, p.Y)).ToList();   // μοίρες (WGS84) → ΕΓΣΑ87
        if (best.Count > 1 && best[0] == best[^1]) best.RemoveAt(best.Count - 1);
        return best.Select(p => (p.X, p.Y)).ToList();
    }

    /// KML (Google Earth/Maps): το μεγαλύτερο Polygon· συντεταγμένες lon,lat (WGS84) → ΕΓΣΑ87.
    public static List<(double, double)> LoadKml(string path)
    {
        var doc = System.Xml.Linq.XDocument.Load(path); var rings = new List<List<(double X, double Y)>>();
        foreach (var el in doc.Descendants().Where(e => e.Name.LocalName == "coordinates"))
        {
            var ring = el.Value.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries).Select(t => t.Split(',')).Where(c => c.Length >= 2)
                .Select(c => (X: double.Parse(c[0], CultureInfo.InvariantCulture), Y: double.Parse(c[1], CultureInfo.InvariantCulture))).ToList();
            if (ring.Count >= 4) rings.Add(ring);
        }
        if (rings.Count == 0) throw new InvalidDataException("Δεν βρέθηκε πολύγωνο στο KML.");
        var best = rings.OrderByDescending(Area).First(); if (best[0] == best[^1]) best.RemoveAt(best.Count - 1);
        return best.Select(p => Geo.Wgs84ToEgsa87(p.X, p.Y)).Select(p => (p.X, p.Y)).ToList();
    }

    static List<(double, double)> LoadText(string path)
    {
        var pts = new List<(double, double)>();
        foreach (var l in File.ReadAllLines(path))
        {
            // Διαχωριστής: ; ή tab, αλλιώς κενό (επιτρέπεται δεκαδικό κόμμα)· μόνο αν δεν υπάρχει κανένα, το κόμμα είναι διαχωριστής (X,Y)
            var seps = l.IndexOfAny(new[] { ';', '\t' }) >= 0 ? new[] { ';', '\t' } : l.Trim().Contains(' ') ? new[] { ' ' } : new[] { ',' };
            var s = l.Split(seps, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (s.Length >= 2 && double.TryParse(s[^2].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var x)
                && double.TryParse(s[^1].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var y)) pts.Add((x, y));
        }
        return pts;
    }
}

public class CommercialValueService
{
    record Row(string Region, string Unit, string Municipality, string Community, int Year, string Cls, double Obj, double CommVal);
    readonly List<Row> rows = new();
    public CommercialValueService(string csv)
    {
        if (!File.Exists(csv)) return;
        foreach (var l in File.ReadAllLines(csv).Where(l => !l.StartsWith('#') && l.Trim().Length > 0))
        {
            var c = l.Split(';'); if (c.Length < 8) continue;
            rows.Add(new Row(c[0], c[1], c[2], c[3], int.Parse(c[4]), c[5],
                double.Parse(c[6], CultureInfo.InvariantCulture), double.Parse(c[7], CultureInfo.InvariantCulture)));
        }
    }
    /// Εκτίμηση για οικόπεδο: τ.μ. × €/τ.μ. κοινότητας/έτους ανάλογα με άρτιο/εντός-εκτός οικισμού
    public void Estimate(PropertyItem p, int year)
    {
        var r = rows.Where(x => x.Community == p.Community && x.Municipality == p.Municipality && x.Cls == p.LandClass.ToString() && x.Year <= year)
                    .OrderByDescending(x => x.Year).FirstOrDefault();
        if (r == null) return;
        p.UnitValue = r.Obj; p.ObjectiveValue = p.Area * r.Obj; p.CommercialValue = p.Area * r.CommVal;
    }
}
