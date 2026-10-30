using System.Text.Json;
using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

public class SettingsTests
{
    // Ctrl+M έκλεινε την εφαρμογή: το NaN στις ρυθμίσεις (θέση παραθύρου) δεν μπορεί να γραφτεί σε JSON
    [Fact] public void DefaultSettings_AreSerializable() => Assert.NotEmpty(JsonSerializer.Serialize(new AppSettings(), new JsonSerializerOptions { WriteIndented = true }));
    [Fact] public void WindowPlacement_RoundTrips()
    {
        var s = new AppSettings { WinW = 1200, WinH = 800, WinL = 10.5, WinT = 20.5, MenuVisible = true };
        var back = JsonSerializer.Deserialize<AppSettings>(JsonSerializer.Serialize(s))!;
        Assert.Equal(10.5, back.WinL); Assert.True(back.MenuVisible);
    }
}
