using System.IO;
using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;
[Collection("ZoneStatic")]
public class OnlineZoneLive
{
    [Fact] public async Task Live()
    {
        if (Environment.GetEnvironmentVariable("ENFIA_LIVE") != "1") return;
        OnlineZoneService.CacheFolderOverride = Path.Combine(Path.GetTempPath(), "enfia-live-zones-" + Guid.NewGuid().ToString("N"));
        var z = await new OnlineZoneService().LookupAsync(23.7311, 37.9813);
        File.WriteAllText(Path.Combine(Path.GetTempPath(), "live_zone.txt"), z == null ? "NULL" : OnlineZoneService.Describe(z));
        Assert.NotNull(z); Assert.True(z!.Price > 1000);
    }
}
