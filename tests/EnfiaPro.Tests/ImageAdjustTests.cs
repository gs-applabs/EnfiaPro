using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

public class ImageAdjustTests
{
    static byte[] Px(params byte[] gray) { var b = new byte[gray.Length * 4]; for (int i = 0; i < gray.Length; i++) { b[i * 4] = b[i * 4 + 1] = b[i * 4 + 2] = gray[i]; b[i * 4 + 3] = 255; } return b; }
    static byte G(byte[] b, int i) => b[i * 4];

    [Fact] public void Identity_KeepsGrayValues() { var o = ImageAdjust.Apply(Px(0, 100, 255), ImageAdjustSettings.Default); Assert.Equal(new byte[] { 0, 100, 255 }, new[] { G(o, 0), G(o, 1), G(o, 2) }); Assert.True(ImageAdjustSettings.Default.IsIdentity); }
    [Fact] public void Brightness_Adds_AndClamps() { var o = ImageAdjust.Apply(Px(100, 240), new ImageAdjustSettings(Brightness: 50)); Assert.Equal(150, G(o, 0)); Assert.Equal(255, G(o, 1)); }
    [Fact] public void Contrast_ScalesAround128() { var o = ImageAdjust.Apply(Px(100, 128, 160), new ImageAdjustSettings(Contrast: 2.0)); Assert.Equal(72, G(o, 0)); Assert.Equal(128, G(o, 1)); Assert.Equal(192, G(o, 2)); }
    [Fact] public void Gamma_BelowOne_LightensShadows() { var o = ImageAdjust.Apply(Px(64), new ImageAdjustSettings(Gamma: 0.5)); Assert.True(G(o, 0) > 100); }
    [Fact] public void BlackWhite_FixedThreshold() { var o = ImageAdjust.Apply(Px(100, 200), new ImageAdjustSettings(BlackWhite: true, Threshold: 128)); Assert.Equal(0, G(o, 0)); Assert.Equal(255, G(o, 1)); }
    [Fact] public void BlackWhite_AutoThreshold_SeparatesInkFromPaper()
    {
        var o = ImageAdjust.Apply(Px(60, 70, 80, 200, 210, 220), new ImageAdjustSettings(BlackWhite: true, Threshold: -1));
        Assert.All(new[] { 0, 1, 2 }, i => Assert.Equal(0, G(o, i))); Assert.All(new[] { 3, 4, 5 }, i => Assert.Equal(255, G(o, i)));
    }
    [Fact] public void Invert_MakesNegative() { var o = ImageAdjust.Apply(Px(0, 255, 100), new ImageAdjustSettings(Invert: true)); Assert.Equal(255, G(o, 0)); Assert.Equal(0, G(o, 1)); Assert.Equal(155, G(o, 2)); }
    [Fact] public void Output_IsOpaque_AndSameSize() { var src = Px(10, 20); src[3] = 0; var o = ImageAdjust.Apply(src, new ImageAdjustSettings(Brightness: 5)); Assert.Equal(src.Length, o.Length); Assert.Equal(255, o[3]); }
    [Fact] public void FadedScan_ContrastMakesTextDarker() { var faded = Px(170, 175, 230, 235); var o = ImageAdjust.Apply(faded, new ImageAdjustSettings(BlackWhite: true)); Assert.True(G(o, 0) < G(o, 2)); Assert.Equal(0, G(o, 0)); Assert.Equal(255, G(o, 3)); }
}
