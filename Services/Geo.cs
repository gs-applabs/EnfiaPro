namespace EnfiaPro.Services;

/// ΕΓΣΑ87 (EPSG:2100, GGRS87 / Greek Grid) → WGS84 (lon, lat). Αντίστροφη Transverse Mercator + μετατόπιση datum.
public static class Geo
{
    const double A = 6378137.0, F = 1 / 298.257222101, K0 = 0.9996, FE = 500000, LON0 = 24.0 * Math.PI / 180;
    static readonly double E2 = F * (2 - F), EP2 = E2 / (1 - E2);
    const double DX = -199.87, DY = 74.79, DZ = 246.62; // GGRS87 → WGS84

    public static (double Lon, double Lat) Egsa87ToWgs84(double x, double y)
    {
        double M = y / K0, e1 = (1 - Math.Sqrt(1 - E2)) / (1 + Math.Sqrt(1 - E2));
        double mu = M / (A * (1 - E2 / 4 - 3 * E2 * E2 / 64 - 5 * Math.Pow(E2, 3) / 256));
        double p1 = mu + (3 * e1 / 2 - 27 * Math.Pow(e1, 3) / 32) * Math.Sin(2 * mu)
            + (21 * e1 * e1 / 16 - 55 * Math.Pow(e1, 4) / 32) * Math.Sin(4 * mu)
            + 151 * Math.Pow(e1, 3) / 96 * Math.Sin(6 * mu) + 1097 * Math.Pow(e1, 4) / 512 * Math.Sin(8 * mu);
        double s = Math.Sin(p1), c = Math.Cos(p1), t = Math.Tan(p1);
        double C1 = EP2 * c * c, T1 = t * t, N1 = A / Math.Sqrt(1 - E2 * s * s), R1 = A * (1 - E2) / Math.Pow(1 - E2 * s * s, 1.5);
        double D = (x - FE) / (N1 * K0);
        double lat = p1 - N1 * t / R1 * (D * D / 2 - (5 + 3 * T1 + 10 * C1 - 4 * C1 * C1 - 9 * EP2) * Math.Pow(D, 4) / 24
            + (61 + 90 * T1 + 298 * C1 + 45 * T1 * T1 - 252 * EP2 - 3 * C1 * C1) * Math.Pow(D, 6) / 720);
        double lon = LON0 + (D - (1 + 2 * T1 + C1) * Math.Pow(D, 3) / 6
            + (5 - 2 * C1 + 28 * T1 - 3 * C1 * C1 + 8 * EP2 + 24 * T1 * T1) * Math.Pow(D, 5) / 120) / c;
        // geodetic → geocentric → +shift → geodetic
        double sl = Math.Sin(lat), cl = Math.Cos(lat), N = A / Math.Sqrt(1 - E2 * sl * sl);
        double X = N * cl * Math.Cos(lon) + DX, Y = N * cl * Math.Sin(lon) + DY, Z = N * (1 - E2) * sl + DZ;
        double lonW = Math.Atan2(Y, X), pp = Math.Sqrt(X * X + Y * Y), latW = Math.Atan2(Z, pp * (1 - E2));
        for (int i = 0; i < 6; i++) { double n = A / Math.Sqrt(1 - E2 * Math.Sin(latW) * Math.Sin(latW)); latW = Math.Atan2(Z + E2 * n * Math.Sin(latW), pp); }
        return (lonW * 180 / Math.PI, latW * 180 / Math.PI);
    }

    /// WGS84 (lon, lat σε μοίρες) → ΕΓΣΑ87 (x, y): αντιστροφή της παραπάνω μετατροπής με επαναληπτική μέθοδο Newton (ακρίβεια < 1 mm).
    public static (double X, double Y) Wgs84ToEgsa87(double lon, double lat)
    {
        double x = FE + (lon - 24.0) * 111320 * Math.Cos(lat * Math.PI / 180), y = lat * 110574;
        for (int i = 0; i < 12; i++)
        {
            var (l0, f0) = Egsa87ToWgs84(x, y); double dl = lon - l0, df = lat - f0;
            if (Math.Abs(dl) < 1e-12 && Math.Abs(df) < 1e-12) break;
            const double h = 1.0; var (lx, fx) = Egsa87ToWgs84(x + h, y); var (ly, fy) = Egsa87ToWgs84(x, y + h);
            double a = (lx - l0) / h, b = (ly - l0) / h, c = (fx - f0) / h, d = (fy - f0) / h, det = a * d - b * c;
            if (Math.Abs(det) < 1e-30) break;
            x += (dl * d - b * df) / det; y += (a * df - c * dl) / det;
        }
        return (x, y);
    }

    /// Προσεγγιστική απόσταση σε μέτρα από σημείο έως τμήμα (σε μοίρες, τοπική επίπεδη προβολή).
    public static double DistMeters(double lon, double lat, (double X, double Y) a, (double X, double Y) b)
    {
        double kx = 111320 * Math.Cos(lat * Math.PI / 180), ky = 110540;
        double px = lon * kx, py = lat * ky, ax = a.X * kx, ay = a.Y * ky, bx = b.X * kx, by = b.Y * ky;
        double dx = bx - ax, dy = by - ay, l2 = dx * dx + dy * dy;
        double t = l2 == 0 ? 0 : Math.Clamp(((px - ax) * dx + (py - ay) * dy) / l2, 0, 1);
        return Math.Sqrt(Math.Pow(px - (ax + t * dx), 2) + Math.Pow(py - (ay + t * dy), 2));
    }
}
