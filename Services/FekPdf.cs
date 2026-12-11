using System.Text;
using System.Text.RegularExpressions;
using Docnet.Core;
using Docnet.Core.Models;
namespace EnfiaPro.Services;

/// Εξαγωγή κειμένου από PDF ΦΕΚ Α΄ (Εθνικό Τυπογραφείο) με PDFium – η ίδια προσέγγιση με το pipeline του legalize
/// (legalize-dev/legalize-pipeline, src/legalize/fetcher/gr/pdf_extractor.py, MIT): κείμενο ανά σελίδα, αποκατάσταση
/// Windows-1253 mojibake των παλιών ΦΕΚ, αφαίρεση ελεγκτικών χαρακτήρων, συγχώνευση συλλαβισμού.
/// Το pdftotext/poppler ΔΕΝ διαβάζει σωστά τα ελληνικά αυτών των PDF (δοκιμάστηκε 13/10/2026).
public static class FekPdf
{
    static readonly Regex Invisible = new(@"[\x00-\x08\x0B\x0C\x0E-\x1F\x7F￾￿​-‏  ﻿]", RegexOptions.Compiled);

    public static string ExtractText(byte[] pdf)
    {
        var pages = new List<string>();
        using (var doc = DocLib.Instance.GetDocReader(pdf, new PageDimensions(1, 1)))
            for (int i = 0; i < doc.GetPageCount(); i++)
                using (var page = doc.GetPageReader(i)) pages.Add(page.GetText() ?? "");
        return Clean(pages);
    }

    public static int PageCount(byte[] pdf) { using var doc = DocLib.Instance.GetDocReader(pdf, new PageDimensions(1, 1)); return doc.GetPageCount(); }

    /// Απόδοση σελίδας PDF σε εικόνα (BGRA) για οπτικό έλεγχο/διόρθωση του κειμένου (π.χ. πίνακες που δεν διαβάζονται ως κείμενο).
    public static (int Width, int Height, byte[] Bgra) RenderPage(byte[] pdf, int page, double scale = 1.5)
    {
        using var doc = DocLib.Instance.GetDocReader(pdf, new PageDimensions(scale));
        using var pr = doc.GetPageReader(page);
        return (pr.GetPageWidth(), pr.GetPageHeight(), pr.GetImage());
    }

    /// Ποσοστό ελληνικών γραμμάτων επί των γραμμάτων του κειμένου – χαμηλό σημαίνει σκαναρισμένο PDF ή προβληματική γραμματοσειρά (χρειάζεται οπτικός έλεγχος).
    public static double GreekRatio(string text)
    {
        // Count only letters in both numerator and denominator. Greek-block
        // punctuation and standalone breathing marks are not extracted words.
        int letters = text.Count(char.IsLetter); if (letters == 0) return 0;
        return text.Count(c => char.IsLetter(c) && (c >= 0x370 && c <= 0x3FF || c >= 0x1F00 && c <= 0x1FFF)) / (double)letters;
    }

    /// Καθαρισμός (καθαρή συνάρτηση – ελέγχεται με unit tests).
    public static string Clean(IReadOnlyList<string> pages)
    {
        // Gazette PDFs may contain pages with different embedded fonts/encodings.
        // Do not infer the encoding of later pages from the first nonempty page.
        var sb = new StringBuilder();
        foreach (var raw in pages)
        {
            var t = LooksLikeWin1253Mojibake(raw) ? RecoverWin1253(raw) : raw;
            t = Invisible.Replace(t, "");
            sb.AppendLine(t);
        }
        var lines = sb.ToString().Split('\n').Select(l => l.TrimEnd('\r')).ToList();
        var outl = new List<string>();
        foreach (var l in lines)
        {
            if (l.StartsWith("Verified", StringComparison.Ordinal)) continue;
            // Only join an apparent split word, never an article number, date,
            // negative value or range. A blank line is a paragraph boundary.
            var next = l.TrimStart();
            if (outl.Count > 0 && outl[^1].EndsWith('-') && outl[^1].Length > 1 &&
                char.IsLetter(outl[^1][^2]) && next.Length > 0 && char.IsLower(next[0]))
                outl[^1] = outl[^1][..^1] + next;
            else outl.Add(l);
        }
        return string.Join("\n", outl.Where(l => l.Trim().Length > 0)).Replace("  ", " ");
    }

    public static bool LooksLikeWin1253Mojibake(string text)
    {
        var s = text.Length > 4000 ? text[..4000] : text;
        int latin = s.Count(c => c >= 0x80 && c <= 0xFF), greek = s.Count(c => c >= 0x370 && c <= 0x3FF);
        return latin >= 40 && greek <= 5;
    }

    public static string RecoverWin1253(string text)
    {
        try
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            var encoding = Encoding.GetEncoding(1253);
            // Preserve characters already represented as Unicode, rather than
            // replacing them with '?' when a page mixes font encodings.
            var result = new StringBuilder(text.Length);
            foreach (char c in text)
                result.Append(c <= 0xFF ? encoding.GetString(new[] { (byte)c }) : c.ToString());
            return result.ToString();
        }
        catch { return text; }
    }
}
