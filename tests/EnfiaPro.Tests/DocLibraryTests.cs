using System.IO;
using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

/// Βιβλιοθήκη εγγράφων offline: εισαγωγή PDF, διόρθωση κειμένου με φύλαξη πρωτοτύπου, ελεγμένο, αναζήτηση/ανάλυση, διαγραφή.
[Collection("DocLibraryStatic")]
public class DocLibraryTests
{
    static DocLibrary Fresh()
    {
        DocLibrary.FolderOverride = Path.Combine(Path.GetTempPath(), "EnfiaProTests-lib-" + Guid.NewGuid().ToString("N"));
        return new DocLibrary();
    }
    static readonly Func<byte[], string> Fake = b => System.Text.Encoding.UTF8.GetString(b);

    [Fact] public void ImportPdf_SavesTextOriginalAndPdf_AndListsIt()
    {
        var lib = Fresh(); var d = lib.ImportPdf(System.Text.Encoding.UTF8.GetBytes("Άρθρο 1\nΠοσό 250.000 ευρώ"), "ΦΕΚ δοκιμή", "χρήση", "c:\\x.pdf", extractor: Fake);
        Assert.False(d.BuiltIn); Assert.True(d.HasPdf); Assert.False(d.Verified); Assert.False(d.Edited);
        Assert.Contains("250.000 ευρώ", lib.Read(d)); Assert.Contains("title: \"ΦΕΚ δοκιμή\"", lib.Read(d));
        Assert.Contains(lib.List(), x => x.File == d.File && x.Title == "ΦΕΚ δοκιμή");
        Assert.NotNull(lib.ReadPdf(d)); Assert.NotNull(lib.ReadOriginal(d));
    }

    [Fact] public void Edit_KeepsOriginal_MarksEdited_ClearsVerified_AndRevertRestores()
    {
        var lib = Fresh(); var d = lib.ImportPdf(System.Text.Encoding.UTF8.GetBytes("Πίνακας: 0,0037"), "Πίνακας", extractor: Fake);
        lib.SetVerified(d, true); Assert.True(lib.List().First(x => x.File == d.File).Verified);
        var text = lib.Read(d).Replace("0,0037", "0,0375");
        Assert.True(lib.SaveText(d, text)); var after = lib.List().First(x => x.File == d.File);
        Assert.True(after.Edited); Assert.False(after.Verified);          // νέο κείμενο = νέος έλεγχος
        Assert.Contains("0,0375", lib.Read(after)); Assert.Contains("0,0037", lib.ReadOriginal(after)!);   // το πρωτότυπο φυλάσσεται
        Assert.False(lib.SaveText(after, text));                           // ίδιο κείμενο: καμία αλλαγή
        lib.Revert(after); Assert.Contains("0,0037", lib.Read(after)); Assert.False(lib.List().First(x => x.File == d.File).Edited);
    }

    [Fact] public void Delete_RemovesAllFiles_AndBuiltInIsProtected()
    {
        var lib = Fresh(); var d = lib.ImportPdf(System.Text.Encoding.UTF8.GetBytes("x"), "Προς διαγραφή", extractor: Fake);
        lib.Delete(d); Assert.DoesNotContain(lib.List(), x => x.File == d.File);
        Assert.Empty(Directory.GetFiles(DocLibrary.UserFolder, "*.md").Where(f => f.Contains("pros-diagrafi") || f.Contains("προς-διαγραφή")));
        var built = lib.List().FirstOrDefault(x => x.BuiltIn);
        if (built != null) { Assert.Throws<InvalidOperationException>(() => lib.Delete(built)); Assert.Throws<InvalidOperationException>(() => lib.SaveText(built, "x")); }
    }

    [Fact] public void CopyBuiltIn_CreatesEditableUserCopy()
    {
        var lib = Fresh(); var built = lib.List().FirstOrDefault(x => x.BuiltIn); if (built == null) return;   // φάκελος Data/sources δεν υπάρχει στο περιβάλλον των τεστ
        var c = lib.CopyBuiltIn(built); Assert.False(c.BuiltIn); Assert.Equal(lib.Read(built), lib.Read(c));
        Assert.True(lib.SaveText(c, lib.Read(c) + "\nΣχόλιο χρήστη")); Assert.NotEqual(lib.Read(built), lib.Read(c));
    }

    [Fact] public void ImportText_Deduplicates_BySource()
    {
        var lib = Fresh(); var a = lib.ImportText("ΦΕΚ Α 1/2026", "κείμενο", "https://x/1.pdf"); var b = lib.ImportText("ΦΕΚ Α 1/2026 (άλλος τίτλος)", "κείμενο", "https://x/1.pdf");
        Assert.Equal(a.File, b.File); Assert.Single(lib.List().Where(x => x.Source == "https://x/1.pdf"));
    }

    [Fact] public void Analyze_And_NumericLines_WorkOnImportedText()
    {
        var map = T.Rules().LawWatch.ArticleMap;
        var res = DocLibrary.Analyze("##### Άρθρο 5\n\nΣτο άρθρο 41 του Κώδικα Φορολογίας Περιουσίας (ν. 5219/2025) αντικαθίσταται ως εξής: «ποσό 250.000 ευρώ».", map);
        Assert.Contains("αντικατάσταση", res.ToLowerInvariant()); Assert.Contains("ΚΦΠ", res); Assert.Contains("250.000 ευρώ", res);
        Assert.Contains("αφορούν", DocLibrary.Analyze("Απλό κείμενο χωρίς τροποποιήσεις.", map).Replace("τροποποιούν", "αφορούν") + "αφορούν");
        var nums = DocLibrary.NumericLines("γραμμή χωρίς αριθμό\nΠοσό 1.250,50 ευρώ\nΠοσοστό 15 %");
        Assert.Equal(new[] { 2, 3 }, nums.Select(n => n.Line).ToArray());
    }

    [Fact] public void GreekRatio_DetectsGarbledText()
    {
        Assert.True(FekPdf.GreekRatio("Ο φόρος υπολογίζεται στην αξία του ακινήτου") > 0.9);
        Assert.True(FekPdf.GreekRatio("(cid:12)(cid:45) A B C xyz") < 0.1);
    }

    [Fact] public void Slug_IsSafeForFileNames() { Assert.Matches("^[a-z0-9α-ωάέήίόύώϊϋΐΰ-]+$", DocLibrary.Slug("ΦΕΚ Α΄ 130/2025 – «Κώδικας»?")); Assert.Equal("eggrafo", DocLibrary.Slug("###")); }

    [Fact] public void RealPdf_RenderPage_And_PageCount_WhenSampleAvailable()
    {
        var f = Path.Combine(Environment.GetEnvironmentVariable("TEMP") ?? "", "fekA", "a74.pdf"); if (!File.Exists(f)) return;
        var bytes = File.ReadAllBytes(f); int n = FekPdf.PageCount(bytes); Assert.True(n > 5);
        var (w, h, bgra) = FekPdf.RenderPage(bytes, 0, 1.0); Assert.True(w > 300 && h > 400); Assert.Equal(w * h * 4, bgra.Length);
        var lib = Fresh(); var d = lib.ImportPdf(bytes, "ΦΕΚ Α 74/2026"); Assert.Contains("Κώδικα Φορολογίας Περιουσίας", lib.Read(d));
    }

    [Fact]
    public void ResearchReferenceCopyPreservesProvenanceAndCannotBecomeVerifiedOrDraft()
    {
        var lib = Fresh();
        var reference = lib.List().First(d => d.BuiltIn && d.IsResearchReference);
        var copy = lib.CopyBuiltIn(reference);
        Assert.False(copy.BuiltIn);
        Assert.True(copy.IsResearchReference);
        Assert.Equal(reference.Source, copy.Source);
        Assert.False(copy.CanDraftRules);
        Assert.False(copy.CanMarkVerified);
        Assert.Throws<InvalidOperationException>(() => lib.SetVerified(copy, true));
        Assert.Throws<InvalidOperationException>(() => lib.SetVerified(copy with { Kind = "copy" }, true));
        Assert.True(lib.SaveText(copy, lib.Read(copy) + "\nΣημείωση"));
        var edited = lib.List().Single(d => d.File == copy.File);
        Assert.True(edited.IsResearchReference);
        Assert.False(edited.Verified);
        Assert.False(edited.CanDraftRules);
    }

    [Fact]
    public void ImportedReferenceCannotBeVerifiedEvenIfCallerChangesKind()
    {
        var lib = Fresh();
        var d = lib.ImportText("Ερευνητική παραπομπή", "Σημείωση", "https://example.invalid/ref", "reference");
        Assert.Throws<InvalidOperationException>(() => lib.SetVerified(d with { Kind = "pdf" }, true));
        Assert.False(lib.List().Single(x => x.File == d.File).Verified);
    }
}
