using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

public class TopoFormatTests
{
    static string Tmp(string ext, string content) { var p = Path.Combine(Path.GetTempPath(), "topo_" + Guid.NewGuid().ToString("N") + ext); File.WriteAllText(p, content); return p; }
    static string Dxf(params string[] pairs) => string.Join("\n", pairs) + "\n";

    [Fact] public void Dxf_LwPolyline_Area()
    {
        var dxf = Dxf("0", "SECTION", "2", "ENTITIES", "0", "LWPOLYLINE", "8", "0", "90", "4", "70", "1",
            "10", "478000.0", "20", "4205000.0", "10", "478100.0", "20", "4205000.0", "10", "478100.0", "20", "4205050.0", "10", "478000.0", "20", "4205050.0", "0", "ENDSEC", "0", "EOF");
        var (pts, area, per) = TopoService.Load(Tmp(".dxf", dxf));
        Assert.Equal(4, pts.Count); Assert.Equal(5000, area, 3); Assert.Equal(300, per, 3);
    }
    [Fact] public void Dxf_PicksLargestPolygon()
    {
        string[] Poly(int s) => new[] { "0", "LWPOLYLINE", "10", "0", "20", "0", "10", s.ToString(), "20", "0", "10", s.ToString(), "20", s.ToString(), "10", "0", "20", s.ToString() };
        var (_, area, _) = TopoService.Load(Tmp(".dxf", Dxf(Poly(10).Concat(Poly(30)).Concat(new[] { "0", "EOF" }).ToArray())));
        Assert.Equal(900, area, 3);
    }
    [Fact] public void GeoJson_Egsa87_Polygon()
    {
        var gj = "{\"type\":\"Feature\",\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[478000,4205000],[478100,4205000],[478100,4205200],[478000,4205200],[478000,4205000]]]}}";
        var (pts, area, _) = TopoService.Load(Tmp(".geojson", gj));
        Assert.Equal(4, pts.Count); Assert.Equal(20000, area, 3);
    }
    [Fact] public void Geo_RoundTrip_Egsa87_Wgs84()
    {
        var (lon, lat) = Geo.Egsa87ToWgs84(478000, 4205000); var (x, y) = Geo.Wgs84ToEgsa87(lon, lat);
        Assert.Equal(478000, x, 2); Assert.Equal(4205000, y, 2);
    }
    [Fact] public void GeoJson_Wgs84_IsConverted()
    {
        var (l1, f1) = Geo.Egsa87ToWgs84(478000, 4205000); var (l2, f2) = Geo.Egsa87ToWgs84(478100, 4205200);
        string C(double a, double b) => "[" + a.ToString(System.Globalization.CultureInfo.InvariantCulture) + "," + b.ToString(System.Globalization.CultureInfo.InvariantCulture) + "]";
        var gj = "{\"type\":\"Polygon\",\"coordinates\":[[" + string.Join(",", C(l1, f1), C(l2, f1), C(l2, f2), C(l1, f2), C(l1, f1)) + "]]}";
        var (_, area, _) = TopoService.Load(Tmp(".geojson", gj));
        Assert.InRange(area, 19900, 20100);
    }
    [Fact] public void Kml_Polygon_IsConverted()
    {
        var (l1, f1) = Geo.Egsa87ToWgs84(478000, 4205000); var (l2, f2) = Geo.Egsa87ToWgs84(478100, 4205100);
        string C(double a, double b) => a.ToString(System.Globalization.CultureInfo.InvariantCulture) + "," + b.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",0";
        var kml = "<kml xmlns=\"http://www.opengis.net/kml/2.2\"><Placemark><Polygon><outerBoundaryIs><LinearRing><coordinates>" + string.Join(" ", C(l1, f1), C(l2, f1), C(l2, f2), C(l1, f2), C(l1, f1)) + "</coordinates></LinearRing></outerBoundaryIs></Polygon></Placemark></kml>";
        var (pts, area, _) = TopoService.Load(Tmp(".kml", kml));
        Assert.Equal(4, pts.Count); Assert.InRange(area, 9950, 10050);
    }
    [Fact] public void Text_XY_StillWorks() => Assert.Equal(10000, TopoService.Load(Tmp(".txt", Dxf("0;0", "100;0", "100;100", "0;100"))).area, 3);
}
