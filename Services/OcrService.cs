using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
namespace EnfiaPro.Services;

/// OCR σκαναρισμένων ΦΕΚ με τη μηχανή αναγνώρισης κειμένου των Windows (ελληνικά, offline – δεν χρειάζεται εγκατάσταση τρίτου προγράμματος).
/// Τα ΦΕΚ έχουν δύο στήλες: κάθε σελίδα χωρίζεται στο κενό μεταξύ τους και οι στήλες διαβάζονται η μία μετά την άλλη.
/// Το αποτέλεσμα είναι ΠΡΟΣΧΕΔΙΟ: τα ψηφία και οι πίνακες πρέπει να ελέγχονται με το PDF (SourcesWindow → Προβολή PDF / Επεξεργασία).
public static class OcrService
{
    static OcrEngine? Engine()
    {
        try
        {
            return OcrEngine.TryCreateFromLanguage(new Language("el"))
                   ?? OcrEngine.TryCreateFromLanguage(new Language("el-GR"));
        }
        catch { return null; }
    }

    /// Υπάρχει διαθέσιμη μηχανή OCR για ελληνικά (Windows 10/11 με το πακέτο γλώσσας «Ελληνικά»).
    public static bool IsAvailable() => Engine() != null;

    /// Θέση του κενού μεταξύ δύο στηλών (x σε pixel) ή -1 αν η σελίδα έχει μία στήλη. Καθαρή συνάρτηση (ελέγχεται με unit tests).
    public static int FindGutter(byte[] bgra, int w, int h)
    {
        if (w < 200 || h < 200) return -1;
        int top = (int)(h * 0.08), bottom = (int)(h * 0.96); var dark = new int[w];
        for (int y = top; y < bottom; y++)
        {
            int row = y * w * 4;
            for (int x = 0; x < w; x++)
            {
                int i = row + x * 4; int lum = (bgra[i] + bgra[i + 1] + bgra[i + 2]) / 3;
                if (lum < 140) dark[x]++;
            }
        }
        int lo = (int)(w * 0.40), hi = (int)(w * 0.60), best = -1; double bestScore = double.MaxValue; int win = Math.Max(3, w / 250);
        for (int x = lo; x < hi - win; x++)
        {
            int s = 0; for (int k = 0; k < win; k++) s += dark[x + k];
            if (s < bestScore) { bestScore = s; best = x + win / 2; }
        }
        double body = (double)(bottom - top);
        // κενό = σχεδόν καθόλου σκούρα pixel σε πλάτος win· και κείμενο υπάρχει και από τις δύο πλευρές
        if (best < 0 || bestScore > body * win * 0.006) return -1;
        long left = 0, right = 0; for (int x = 0; x < best; x++) left += dark[x]; for (int x = best; x < w; x++) right += dark[x];
        long total = left + right; if (total == 0 || left < total * 0.25 || right < total * 0.25) return -1;
        return best;
    }

    /// Κατώφλι Otsu στη φωτεινότητα (0–255) – διαχωρίζει μελάνι από χαρτί στα σκαναρισμένα ΦΕΚ.
    public static int OtsuThreshold(byte[] bgra)
    {
        var hist = new long[256]; long total = 0;
        for (int i = 0; i + 3 < bgra.Length; i += 4) { hist[(bgra[i] * 114 + bgra[i + 1] * 587 + bgra[i + 2] * 299) / 1000]++; total++; }
        double sum = 0; for (int t = 0; t < 256; t++) sum += t * (double)hist[t];
        double sumB = 0, wB = 0, best = -1; int first = 128, last = 128;
        for (int t = 0; t < 256; t++)
        {
            wB += hist[t]; if (wB == 0) continue; double wF = total - wB; if (wF == 0) break;
            sumB += t * (double)hist[t]; double mB = sumB / wB, mF = (sum - sumB) / wF, v = wB * wF * (mB - mF) * (mB - mF);
            if (v > best) { best = v; first = last = t; } else if (v == best) last = t;
        }
        return (first + last) / 2;   // σε ισοβαθμία (πλατό) το μέσο του διαστήματος
    }

    public static bool Binarize { get; set; } = false;   // δοκιμές: χωρίς δυαδοποίηση το OCR διαβάζει καλύτερα τα ψηφία

    static async Task<string> Recognize(OcrEngine eng, byte[] bgra, int w, int h, int x0, int x1, int thr)
    {
        int cw = x1 - x0; var buf = new byte[cw * h * 4];
        for (int y = 0; y < h; y++) Buffer.BlockCopy(bgra, (y * w + x0) * 4, buf, y * cw * 4, cw * 4);
        for (int i = 0; i + 3 < buf.Length; i += 4)
        {
            if (Binarize) { byte v = (byte)((buf[i] * 114 + buf[i + 1] * 587 + buf[i + 2] * 299) / 1000 < thr ? 0 : 255); buf[i] = buf[i + 1] = buf[i + 2] = v; }
            buf[i + 3] = 255;   // οι εικόνες από PDFium είναι BGRA με άλφα· το OCR θέλει αδιαφανές
        }
        using var bmp = SoftwareBitmap.CreateCopyFromBuffer(buf.AsBuffer(), BitmapPixelFormat.Bgra8, cw, h, BitmapAlphaMode.Ignore);
        var res = await eng.RecognizeAsync(bmp).AsTask();
        return string.Join("\n", res.Lines.Select(l => l.Text));
    }

    /// OCR μιας εικόνας σελίδας (BGRA) – π.χ. αφού ο χρήστης ρύθμισε φωτεινότητα/αντίθεση. Χωρίζει στήλες αυτόματα.
    public static string OcrImage(byte[] bgra, int w, int h)
    {
        var eng = Engine() ?? throw new InvalidOperationException("Δεν υπάρχει OCR ελληνικών στα Windows (Ρυθμίσεις → Ώρα & γλώσσα → Γλώσσα → Ελληνικά → Προαιρετικές λειτουργίες → Αναγνώριση κειμένου).");
        int g = FindGutter(bgra, w, h), thr = OtsuThreshold(bgra);
        return (g < 0 ? Recognize(eng, bgra, w, h, 0, w, thr).GetAwaiter().GetResult()
                      : Recognize(eng, bgra, w, h, 0, g, thr).GetAwaiter().GetResult() + "\n" + Recognize(eng, bgra, w, h, g, w, thr).GetAwaiter().GetResult()).Trim();
    }

    /// OCR σελίδων PDF. scale 4 (~2400 px πλάτος) διάβασε σωστά όλα τα ποσά του ΦΕΚ Α΄50/1986 στις δοκιμές (2,4 και 3 έχασαν ψηφία). progress: «σελίδα i από n».
    public static string OcrPdf(byte[] pdf, IProgress<string>? progress = null, double scale = 4.0, CancellationToken ct = default)
    {
        var eng = Engine() ?? throw new InvalidOperationException("Δεν υπάρχει OCR ελληνικών στα Windows (Ρυθμίσεις → Ώρα & γλώσσα → Γλώσσα → Ελληνικά → Προαιρετικές λειτουργίες → Αναγνώριση κειμένου).");
        int n = FekPdf.PageCount(pdf); var sb = new StringBuilder();
        for (int p = 0; p < n; p++)
        {
            ct.ThrowIfCancellationRequested(); progress?.Report($"OCR σελίδα {p + 1} από {n}…");
            var (w, h, bgra) = FekPdf.RenderPage(pdf, p, scale);
            int g = FindGutter(bgra, w, h), thr = OtsuThreshold(bgra);
            // η μηχανή των Windows δεν αντέχει εικόνες >10000 px· στις 2,4× οι σελίδες ΦΕΚ είναι ~2000×2900
            string text = g < 0 ? Recognize(eng, bgra, w, h, 0, w, thr).GetAwaiter().GetResult()
                                : Recognize(eng, bgra, w, h, 0, g, thr).GetAwaiter().GetResult() + "\n" + Recognize(eng, bgra, w, h, g, w, thr).GetAwaiter().GetResult();
            sb.AppendLine($"[σελ. {p + 1}]").AppendLine(text.Trim()).AppendLine();
        }
        return sb.ToString().Trim();
    }

    /// Κείμενο PDF: πρώτα το ενσωματωμένο κείμενο (PDFium)· αν λείπει ή δεν είναι ελληνικό (σκαναρισμένο ΦΕΚ) → OCR.
    /// Προαιρετική αναφορά προόδου για τις κλήσεις χωρίς ρητό progress (π.χ. από το ImportPdf).
    public static IProgress<string>? Progress { get; set; }
    public static string ExtractTextOrOcr(byte[] pdf) => ExtractTextOrOcr(pdf, Progress);
    public static string ExtractTextOrOcr(byte[] pdf, IProgress<string>? progress)
    {
        string text = ""; try { text = FekPdf.ExtractText(pdf); } catch { }
        if (text.Length >= 300 && FekPdf.GreekRatio(text) >= 0.35) return text;
        if (!IsAvailable()) return text;
        try { var o = OcrPdf(pdf, progress); return "[OCR – προσχέδιο· ελέγξτε ψηφία και πίνακες με το PDF]\n\n" + o; }
        catch { return text; }
    }
}
