using EnfiaPro.Services;
using System.IO;
using Xunit;

namespace EnfiaPro.Tests;

public class AdminCoverageTests
{
    static string Square(string name, double west, double east) =>
        System.Text.Json.JsonSerializer.Serialize(new
        {
            type = "Feature", properties = new { level = "MUNICIPALITY", name },
            geometry = new { type = "Polygon", coordinates = new[] { new[] {
                new[] {west,37.9}, new[] {east,37.9}, new[] {east,38.1}, new[] {west,38.1}, new[] {west,37.9}
            } } }
        });

    static string Dataset(params string[] features)
    {
        var dir = Path.Combine(Path.GetTempPath(), "enfia-admin-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir,"areas.geojson"), "{\"type\":\"FeatureCollection\",\"features\":[" + string.Join(",",features) + "]}");
        return dir;
    }

    [Fact] public void OverlappingMunicipalitiesDoNotChooseArbitraryFirst()
    {
        var dir = Dataset(Square("A",23.5,23.9),Square("B",23.7,24.0));
        try
        {
            var svc = new AdminService(dir);
            Assert.Empty(svc.Resolve(23.8,38));
            var (c,w) = svc.ResolvePolygon(new[] { Geo.Wgs84ToEgsa87(23.8,38) });
            Assert.Empty(c); Assert.Contains(w,s=>s.Contains("Αμφίβολη"));
        }
        finally { Directory.Delete(dir,true); }
    }

    [Fact] public void MissingVertexDoesNotSilentlyAssignCenterMunicipality()
    {
        var dir = Dataset(Square("A",23.5,23.9));
        try
        {
            var svc = new AdminService(dir);
            var (c,w) = svc.ResolvePolygon(new[] { Geo.Wgs84ToEgsa87(23.6,38), Geo.Wgs84ToEgsa87(23.95,38) });
            Assert.Empty(c); Assert.Contains(w,s=>s.Contains("Ελλιπής"));
        }
        finally { Directory.Delete(dir,true); }
    }

    [Fact] public void ConsistentSamplesRetainUniqueMunicipality()
    {
        var dir = Dataset(Square("A",23.5,23.9));
        try
        {
            var svc = new AdminService(dir);
            var (c,w) = svc.ResolvePolygon(new[] { Geo.Wgs84ToEgsa87(23.6,38), Geo.Wgs84ToEgsa87(23.7,38) });
            Assert.Equal("A",c["MUNICIPALITY"]); Assert.Empty(w);
        }
        finally { Directory.Delete(dir,true); }
    }
}
