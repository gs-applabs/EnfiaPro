using System.IO;
using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

public class OcrTests
{
    static string Repo()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !File.Exists(Path.Combine(d.FullName, "EnfiaPro.csproj"))) d = d.Parent;
        return d!.FullName;
    }

    static byte[] Canvas(int w, int h, params (int x0, int x1)[] blocks)
    {
        var b = new byte[w * h * 4]; for (int i = 0; i < b.Length; i++) b[i] = 255;
        foreach (var (x0, x1) in blocks)
            for (int y = (int)(h * 0.12); y < (int)(h * 0.9); y += 6)
                for (int x = x0; x < x1; x++) { int i = (y * w + x) * 4; b[i] = b[i + 1] = b[i + 2] = 0; }
        return b;
    }

    [Fact] public void FindGutter_TwoColumns_ReturnsCentralGap()
    {
        int g = OcrService.FindGutter(Canvas(1000, 1400, (80, 480), (520, 920)), 1000, 1400);
        Assert.InRange(g, 480, 520);
    }
    [Fact] public void FindGutter_SingleColumn_ReturnsMinusOne() => Assert.Equal(-1, OcrService.FindGutter(Canvas(1000, 1400, (80, 920)), 1000, 1400));
    [Fact] public void FindGutter_BlankPage_ReturnsMinusOne() => Assert.Equal(-1, OcrService.FindGutter(Canvas(1000, 1400), 1000, 1400));

    [Fact] public void Ocr_ScannedFek1986_ReadsFirstHomeAmounts_WhenGreekOcrInstalled()
    {
        if (!OcrService.IsAvailable()) return;   // χωρίς πακέτο OCR ελληνικών στα Windows δεν ελέγχεται
        var pdf = File.ReadAllBytes(Path.Combine(Repo(), "Data", "sources", "pdf", "FEK-A-50-1986-sel.pdf"));
        var text = OcrService.OcrPdf(pdf);
        File.WriteAllText(Path.Combine(Path.GetTempPath(), "enfia-ocr-1986.txt"), text);
        Assert.True(FekPdf.GreekRatio(text) > 0.5, "το κείμενο OCR πρέπει να είναι κυρίως ελληνικό");
        Assert.Contains("1078", text); Assert.Contains("Αττικής", text);
        int hits = new[] { "3.000.000", "800.000", "1.500.000", "900.000", "700.000", "2.000.000" }.Count(k => text.Contains(k));
        Assert.True(hits >= 5, $"το OCR πρέπει να διαβάζει τα ποσά (βρέθηκαν {hits}/6)");
    }
}
