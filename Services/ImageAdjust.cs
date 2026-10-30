namespace EnfiaPro.Services;

/// Ρυθμίσεις εικόνας για σκαναρισμένα ΦΕΚ (όπως η φωτεινότητα/αντίθεση/ασπρόμαυρο των παλιών φιλμ): κάνουν ευκρινή τα ξεθωριασμένα γράμματα.
/// Όλες οι πράξεις γίνονται στη φωτεινότητα του pixel (BGRA, 8 bit).
public record ImageAdjustSettings(int Brightness = 0, double Contrast = 1.0, double Gamma = 1.0, bool BlackWhite = false, int Threshold = -1, bool Invert = false)
{
    public static ImageAdjustSettings Default => new();
    public bool IsIdentity => Brightness == 0 && Math.Abs(Contrast - 1.0) < 1e-9 && Math.Abs(Gamma - 1.0) < 1e-9 && !BlackWhite && !Invert;
}

public static class ImageAdjust
{
    /// Επιστρέφει νέο πίνακα BGRA. Brightness −255..255 (προσθήκη), Contrast >0 (πολλαπλασιασμός γύρω από το 128), Gamma >0 (<1 φωτίζει τις σκιές),
    /// BlackWhite: κατώφλι Threshold 0–255 (−1 = αυτόματο Otsu)· Invert: αρνητικό.
    public static byte[] Apply(byte[] bgra, ImageAdjustSettings s)
    {
        var o = new byte[bgra.Length];
        int thr = s.BlackWhite ? (s.Threshold >= 0 ? Math.Clamp(s.Threshold, 0, 255) : OcrService.OtsuThreshold(bgra)) : -1;
        var lut = new byte[256];
        for (int v = 0; v < 256; v++)
        {
            double x = v / 255.0; if (Math.Abs(s.Gamma - 1.0) > 1e-9) x = Math.Pow(x, s.Gamma);
            double y = (x * 255.0 - 128.0) * s.Contrast + 128.0 + s.Brightness;
            int r = (int)Math.Round(Math.Clamp(y, 0, 255));
            if (s.BlackWhite) r = r < thr ? 0 : 255;
            if (s.Invert) r = 255 - r;
            lut[v] = (byte)r;
        }
        for (int i = 0; i + 3 < bgra.Length; i += 4)
        {
            int lum = (bgra[i] * 114 + bgra[i + 1] * 587 + bgra[i + 2] * 299) / 1000;
            byte g = lut[lum]; o[i] = o[i + 1] = o[i + 2] = g; o[i + 3] = 255;
        }
        return o;
    }
}
