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
}
