using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

/// Προσβασιμότητα (WCAG 2.1): αντίθεση κειμένου ≥4,5:1 σε όλα τα θέματα.
public class ContrastTests
{
    static double Lum(string hex)
    {
        double C(int s) { double v = Convert.ToInt32(hex.Substring(s, 2), 16) / 255.0; return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4); }
        return 0.2126 * C(1) + 0.7152 * C(3) + 0.0722 * C(5);
    }
    public static double Ratio(string a, string b) { var (l1, l2) = (Lum(a), Lum(b)); return (Math.Max(l1, l2) + 0.05) / (Math.Min(l1, l2) + 0.05); }
    public static IEnumerable<object[]> ThemeNames() => ThemeService.Themes.Keys.Select(k => new object[] { k });

    [Theory, MemberData(nameof(ThemeNames))] public void Text_OnBackgroundAndCard_AtLeast45(string t) { var th = ThemeService.Themes[t]; Assert.True(Ratio(th[3], th[1]) >= 4.5, $"{t} κείμενο/φόντο {Ratio(th[3], th[1]):0.00}"); Assert.True(Ratio(th[3], th[2]) >= 4.5, $"{t} κείμενο/κάρτα"); }
    [Theory, MemberData(nameof(ThemeNames))] public void Muted_OnBackgroundCardAndAltRow_AtLeast45(string t) { var th = ThemeService.Themes[t]; foreach (var bg in new[] { th[1], th[2], th[5] }) Assert.True(Ratio(th[6], bg) >= 4.5, $"{t} δευτερεύον/{bg} {Ratio(th[6], bg):0.00}"); }
    public static IEnumerable<object[]> AccentNames() => ThemeService.Accents.Keys.Select(k => new object[] { k });
    [Theory, MemberData(nameof(AccentNames))] public void SideText_OnSidebar_AtLeast45(string a) { var ac = ThemeService.Accents[a]; Assert.True(Ratio("#E8F0F6", ac[2]) >= 4.5, $"{a} φωτ. πλευρική {Ratio("#E8F0F6", ac[2]):0.00}"); Assert.True(Ratio("#E8F0F6", ac[3]) >= 4.5, $"{a} σκούρα πλευρική"); }
    [Theory, MemberData(nameof(AccentNames))] public void WhiteOnAccent_Light_AtLeast3(string a) { var ac = ThemeService.Accents[a]; Assert.True(Ratio("#FFFFFF", ac[0]) >= 3.0, $"{a} λευκό/έμφαση {Ratio("#FFFFFF", ac[0]):0.00}"); }
}
