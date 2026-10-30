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
}
