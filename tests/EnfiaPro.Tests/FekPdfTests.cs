using System.IO;
using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

/// Εξαγωγή κειμένου από ΦΕΚ Α΄ (PDFium, όπως το pipeline του legalize).
public class FekPdfTests
{
    [Fact] public void Clean_MergesHyphenation_DropsVerified_AndBlankLines()
    {
        var t = FekPdf.Clean(new[] { "Ο Κώδικας Φορολο-\nγίας Περιουσίας\n\nVerified by xyz\nΤέλος" });
        Assert.Contains("Φορολογίας Περιουσίας", t);
        Assert.DoesNotContain("Verified", t);
        Assert.DoesNotContain("\n\n", t);
    }

    [Fact] public void Clean_DoesNotMergeNumericRangesOrParagraphBoundaries()
    {
        var text=FekPdf.Clean(new[]{"άρθρα 10-\n12\nποσό 100−\n200\nΤίτλος-\n\nεπόμενη παράγραφος\nΦορολο-\nγία"});
        Assert.Contains("10-\n12",text);
        Assert.Contains("100−\n200",text);
        Assert.Contains("Τίτλος-\nεπόμενη",text);
        Assert.Contains("Φορολογία",text);
    }

    [Fact] public void Mojibake_Win1253_IsRecovered()
    {
        // «ΕΝΦΙΑ» όπως το διαβάζει λάθος το PDFium: bytes Windows-1253 ως Latin-1
        var greek = "Ενιαίος Φόρος Ιδιοκτησίας Ακινήτων του Κώδικα Φορολογίας Περιουσίας";
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
        var moji = new string(System.Text.Encoding.GetEncoding(1253).GetBytes(string.Concat(Enumerable.Repeat(greek + " ", 6))).Select(b => (char)b).ToArray());
        Assert.True(FekPdf.LooksLikeWin1253Mojibake(moji));
        Assert.Contains("Κώδικα Φορολογίας Περιουσίας", FekPdf.Clean(new[] { moji }));
    }

    [Fact] public void Clean_RecoversOnlyAffectedPagesAndPreservesUnicode()
    {
        const string greek = "Ενιαίος Φόρος Ιδιοκτησίας Ακινήτων του Κώδικα Φορολογίας Περιουσίας";
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
        var moji = new string(System.Text.Encoding.GetEncoding(1253).GetBytes(string.Concat(Enumerable.Repeat(greek + " ", 3))).Select(b => (char)b).ToArray());
        var text = FekPdf.Clean(new[] { "Άρθρο 1", moji + " Ω", "Άρθρο 2" });
        Assert.Contains("Άρθρο 1", text);
        Assert.Contains(greek, text);
        Assert.Contains("Ω", text);
        Assert.Contains("Άρθρο 2", text);
        Assert.DoesNotContain("?", text);
    }

    [Fact] public void GreekRatio_IgnoresGreekPunctuationAndStandaloneMarks()
    {
        Assert.Equal(0d,FekPdf.GreekRatio("·;·᾿ 123"));
        Assert.Equal(1d,FekPdf.GreekRatio("Αἄ;·᾿"));
        Assert.Equal(0.5d,FekPdf.GreekRatio("ΑA;·᾿"));
    }

    [Fact] public void RealGazettePdf_IsReadAsGreek_WhenSampleAvailable()
    {
        var f = Path.Combine(Environment.GetEnvironmentVariable("TEMP") ?? "", "fekA", "a74.pdf");
        if (!File.Exists(f)) return;   // δείγμα μόνο στο μηχάνημα ανάπτυξης (ΦΕΚ Α΄74/2026)
        var t = FekPdf.ExtractText(File.ReadAllBytes(f));
        Assert.Contains("Κώδικα Φορολογίας Περιουσίας", t);
        Assert.Contains("5219/2025", t);
    }
}
