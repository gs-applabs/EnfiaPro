using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

public class ZoneCacheTests
{
    [Fact] public void SavedLocalZone_IsFoundAgain_Offline()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "enfia_zone_" + Guid.NewGuid().ToString("N")); var empty = Path.Combine(tmp, "app");
        Directory.CreateDirectory(empty); ZoneService.UserFolderOverride = Path.Combine(tmp, "user");
        try
        {
            var ring = new List<(double X, double Y)> { (478000, 4205000), (478100, 4205000), (478100, 4205100), (478000, 4205100) };
            var svc = new ZoneService(empty);
            Assert.Null(svc.LookupEgsa87(478050, 4205050));                 // δεν υπάρχει ακόμα
            ZoneService.SaveLocalZone(ring, 2500, "Δοκιμή");
            var hit = new ZoneService(empty).LookupEgsa87(478050, 4205050);  // νέο αντικείμενο = άμεση εύρεση από το τοπικό αρχείο
            Assert.NotNull(hit); Assert.Equal(2500, hit!.Price);
            var outside = new ZoneService(empty).LookupEgsa87(479500, 4206500);   // εκτός πολυγώνου: το ZoneService δίνει «εκτός ζώνης» (το UI το αγνοεί για το τοπικό αρχείο)
            Assert.True(outside == null || (outside.OutOfZoneFallback && outside.File == "local_zones.geojson"));
        }
        finally { ZoneService.UserFolderOverride = null; try { Directory.Delete(tmp, true); } catch { } }
    }

    [Fact] public void LocalPolygonIsNotARegionalMinimumAndReloadsInExistingService()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "enfia_zone_" + Guid.NewGuid().ToString("N"));
        ZoneService.UserFolderOverride = Path.Combine(tmp, "user");
        try
        {
            var svc = new ZoneService(Path.Combine(tmp, "app"));
            var ring = new[] { (478000d,4205000d), (478100d,4205000d), (478100d,4205100d), (478000d,4205100d) };
            ZoneService.SaveLocalZone(ring, 2500, "Δοκιμή");
            Assert.Equal(2500, svc.LookupEgsa87(478050,4205050, "Δοκιμή")!.Price);
            Assert.Null(svc.LookupEgsa87(479500,4206500,"Δοκιμή"));
            ZoneService.SaveLocalZone(ring.Select(p => (p.Item1 + 1000,p.Item2)), 3000, "Δοκιμή");
            Assert.Equal(3000, svc.LookupEgsa87(479050,4205050,"Δοκιμή")!.Price);
        }
        finally { ZoneService.UserFolderOverride = null; if (Directory.Exists(tmp)) Directory.Delete(tmp,true); }
    }

    [Fact] public void CorruptLocalFileIsPreservedInsteadOfOverwritten()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "enfia_zone_" + Guid.NewGuid().ToString("N"));
        ZoneService.UserFolderOverride = tmp;
        try
        {
            Directory.CreateDirectory(tmp); File.WriteAllText(ZoneService.LocalFile, "{broken");
            var ring = new[] { (478000d,4205000d), (478100d,4205000d), (478100d,4205100d) };
            Assert.ThrowsAny<System.Text.Json.JsonException>(() => ZoneService.SaveLocalZone(ring, 2500,"Δοκιμή"));
            Assert.Equal("{broken", File.ReadAllText(ZoneService.LocalFile));
        }
        finally { ZoneService.UserFolderOverride = null; if (Directory.Exists(tmp)) Directory.Delete(tmp,true); }
    }

    [Fact] public void UserWgs84PolygonIgnoresExternalEgsaSchemaAndCustomKeys()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "enfia_zone_" + Guid.NewGuid().ToString("N"));
        ZoneService.UserFolderOverride = Path.Combine(tmp,"user");
        try
        {
            var app = Path.Combine(tmp,"app"); Directory.CreateDirectory(app);
            File.WriteAllText(Path.Combine(app,"schema.json"), """{"crsDefault":"EGSA87","priceKeys":["TZ_CUSTOM"],"unitKeys":["UNIT_CUSTOM"]}""");
            var svc = new ZoneService(app);
            ZoneService.SaveLocalZone(new[] { (478000d,4205000d), (478100d,4205000d), (478100d,4205100d), (478000d,4205100d) },2500,"Δοκιμή");
            var hit = svc.LookupEgsa87(478050,4205050);
            Assert.Equal(2500,hit!.Price); Assert.Equal("Δοκιμή",hit.Unit); Assert.True(hit.RequiresReview);
        }
        finally { ZoneService.UserFolderOverride = null; if (Directory.Exists(tmp)) Directory.Delete(tmp,true); }
    }

    [Fact] public void OverlappingLocalPolygonsWithDifferentPricesRequireReview()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "enfia_zone_" + Guid.NewGuid().ToString("N"));
        ZoneService.UserFolderOverride = tmp;
        try
        {
            var ring = new[] { (478000d,4205000d), (478100d,4205000d), (478100d,4205100d), (478000d,4205100d) };
            ZoneService.SaveLocalZone(ring,2500,"Δοκιμή"); ZoneService.SaveLocalZone(ring,3000,"Δοκιμή");
            var hit = new ZoneService(Path.Combine(tmp,"app")).LookupEgsa87(478050,4205050);
            Assert.True(hit!.RequiresReview); Assert.Contains("Επικαλυπτόμενες",hit.Note);
        }
        finally { ZoneService.UserFolderOverride = null; if (Directory.Exists(tmp)) Directory.Delete(tmp,true); }
    }

    [Theory]
    [InlineData("1500.50",1500.5)]
    [InlineData("1.500,50",1500.5)]
    [InlineData("1.500",1500)]
    public void TextPriceDoesNotMultiplyDecimalValue(string price, double expected)
    {
        var tmp = Path.Combine(Path.GetTempPath(), "enfia_zone_" + Guid.NewGuid().ToString("N"));
        ZoneService.UserFolderOverride = Path.Combine(tmp,"user");
        try
        {
            Directory.CreateDirectory(tmp);
            var feature = new { type = "Feature", properties = new { price, unit = "A" },
                geometry = new { type = "Polygon", coordinates = new[] { new[] {
                    new[] {23.5,37.9},new[] {23.9,37.9},new[] {23.9,38.1},new[] {23.5,38.1},new[] {23.5,37.9}
                } } } };
            File.WriteAllText(Path.Combine(tmp,"a.geojson"),System.Text.Json.JsonSerializer.Serialize(new { type = "FeatureCollection", features = new[] {feature} }));
            Assert.Equal(expected,new ZoneService(tmp).Lookup(23.7,38)!.Price);
        }
        finally { ZoneService.UserFolderOverride = null; if (Directory.Exists(tmp)) Directory.Delete(tmp,true); }
    }
}
