using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace EnfiaPro.Services;

/// Τιμή ζώνης ΑΠΑΑ από την ΥΠΗΡΕΣΙΑ ΧΑΡΤΗ της ΑΑΔΕ/ΓΓΠΣ (maps.gsis.gr/valuemaps – «Προσδιορισμός Αντικειμενικών Αξιών Ακινήτων σε χάρτη»).
public record OnlineZone(double Price, string ZoneName, string Kind, string Municipality, string Unit, string Settlement, string FekYear, int LastFekYear,
    DateTime? ValidFrom, string SaoType, double Sao, string PinakesUrl, string CommercialUrl, string Alternative);

/// Ο χάρτης είναι εφαρμογή Esri με δύο επίπεδα: 0 = ΓΡΑΜΜΙΚΕΣ ΖΩΝΕΣ (οδοί), 1 = ΚΥΚΛΙΚΕΣ ΖΩΝΕΣ (πολύγωνα). Η εφαρμογή τα ρωτά ένα–ένα (σημείο → ζώνη) μέσω του proxy
/// που χρησιμοποιεί ο ίδιος ο χάρτης, με αναμονή μεταξύ αιτημάτων και τοπική προσωρινή αποθήκευση· δεν κατεβάζει μαζικά δεδομένα.
/// Η γραμμική ζώνη (οδός) υπερισχύει της κυκλικής όταν το σημείο βρίσκεται σε απόσταση ≤ 30 m από αυτήν.
public class OnlineZoneService
{
    public const string Proxy = "https://maps.gsis.gr/valuemaps2/PHP/proxy.php?";
    public const string Service = "https://maps.gsis.gr/arcgis/rest/services/APAA_PUBLIC/PUBLIC_ZONES_APAA_2021_INFO/MapServer";
    const string Fields = "ZONEREGISTRYID,ZONENAME,CURRENTZONEVALUE,DIMOS,DIMOTIKI_ENOTITA,OIKISMOS,FEK_YEAR,LAST_FEK_YEAR,VALID_FROM,URL_PINAKES,URL_SE,SO_JSON";

    public static string? CacheFolderOverride;   // για δοκιμές
    static string CacheFile => Path.Combine(CacheFolderOverride ?? ZoneService.UserFolder, "online_zones_cache.json");
    static readonly SemaphoreSlim Gate = new(1, 1); static DateTime last = DateTime.MinValue;
    readonly HttpClient http; readonly TimeSpan minGap;
    public OnlineZoneService(HttpClient? client = null, TimeSpan? minGap = null)
    {
        http = client ?? new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        this.minGap = minGap ?? TimeSpan.FromMilliseconds(400);
    }

    /// Ερώτημα σημείου (WGS84) στο επίπεδο layer, με ακτίνα distance μέτρων.
    public static string QueryUrl(int layer, double lon, double lat, double distance = 30) =>
        Proxy + $"{Service}/{layer}/query?f=json&geometry={lon.ToString("F6", CultureInfo.InvariantCulture)},{lat.ToString("F6", CultureInfo.InvariantCulture)}&geometryType=esriGeometryPoint&inSR=4326" +
        $"&spatialRel=esriSpatialRelIntersects&distance={distance.ToString("F0", CultureInfo.InvariantCulture)}&units=esriSRUnit_Meter&outFields={Fields}&returnGeometry=false";

    /// Ανάλυση απάντησης ArcGIS (features[].attributes). Καθαρή συνάρτηση.
    public static List<OnlineZone> Parse(string json, string kind)
    {
        var list = new List<OnlineZone>();
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.TryGetProperty("error", out var err)) throw new InvalidOperationException("Ο χάρτης επέστρεψε σφάλμα: " + err.ToString());
        if (!doc.RootElement.TryGetProperty("features", out var fs)) return list;
        foreach (var f in fs.EnumerateArray())
        {
            if (!f.TryGetProperty("attributes", out var a)) continue;
            string S(string n) => a.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
            double N(string n) => a.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : 0;
            DateTime? vf = a.TryGetProperty("VALID_FROM", out var d) && d.ValueKind == JsonValueKind.Number ? DateTimeOffset.FromUnixTimeMilliseconds(d.GetInt64()).UtcDateTime.Date : null;
            var (st, sv) = ParseSao(S("SO_JSON"));
            double price = N("CURRENTZONEVALUE"); if (price <= 0) continue;
            list.Add(new OnlineZone(price, S("ZONENAME"), kind, S("DIMOS"), S("DIMOTIKI_ENOTITA"), S("OIKISMOS"), S("FEK_YEAR"), (int)N("LAST_FEK_YEAR"), vf, st, sv, S("URL_PINAKES"), S("URL_SE"), ""));
        }
        return list;
    }

    /// SO_JSON = {"TYPE":"FIXED","VALUE":"0,75"} → συντελεστής οικοπέδου Σ.Ο. (ανά ζώνη). Άλλοι τύποι (π.χ. πίνακας ανά ζώνη) → (τύπος, 0).
    public static (string Type, double Value) ParseSao(string so)
    {
        if (string.IsNullOrWhiteSpace(so)) return ("", 0);
        try
        {
            using var d = JsonDocument.Parse(so);
            string t = d.RootElement.TryGetProperty("TYPE", out var tt) ? tt.GetString() ?? "" : "";
            string v = d.RootElement.TryGetProperty("VALUE", out var vv) ? vv.ToString() : "";
            return (t, double.TryParse(v.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var x) ? x : 0);
        }
        catch { return ("", 0); }
    }

    /// Επιλογή: γραμμική ζώνη (οδός) αν υπάρχει· διαφορετικά κυκλική. Αν υπάρχουν πολλές γραμμικές, η υψηλότερη τιμή (με σημείωση).
    public static OnlineZone? Choose(IReadOnlyList<OnlineZone> linear, IReadOnlyList<OnlineZone> circular)
    {
        OnlineZone? pick = linear.Count > 0 ? linear.OrderByDescending(z => z.Price).First() : circular.OrderByDescending(z => z.Price).FirstOrDefault();
        if (pick == null) return null;
        var notes = new List<string>();
        if (linear.Count > 1) notes.Add($"βρέθηκαν {linear.Count} γραμμικές ζώνες σε απόσταση ≤30 m (επιλέχθηκε η υψηλότερη)· ελέγξτε σε ποια οδό έχει πρόσωπο το ακίνητο");
        if (pick.Kind == "γραμμική" && circular.Count > 0) notes.Add($"η κυκλική ζώνη στο ίδιο σημείο είναι {circular[0].ZoneName} {circular[0].Price:N0} €/τ.μ.");
        return pick with { Alternative = string.Join("· ", notes) };
    }

    static string Key(double lon, double lat) => $"{lon.ToString("F4", CultureInfo.InvariantCulture)},{lat.ToString("F4", CultureInfo.InvariantCulture)}";
    static Dictionary<string, OnlineZone?> LoadCache()
    {
        try { if (File.Exists(CacheFile)) return JsonSerializer.Deserialize<Dictionary<string, OnlineZone?>>(File.ReadAllText(CacheFile)) ?? new(); } catch { }
        return new();
    }
    static void SaveCache(Dictionary<string, OnlineZone?> c)
    { try { Directory.CreateDirectory(Path.GetDirectoryName(CacheFile)!); File.WriteAllText(CacheFile, JsonSerializer.Serialize(c)); } catch { } }

    async Task<string> Get(string url, CancellationToken ct)
    {
        await Gate.WaitAsync(ct);
        try
        {
            var wait = last + minGap - DateTime.UtcNow; if (wait > TimeSpan.Zero) await Task.Delay(wait, ct);
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            req.Headers.TryAddWithoutValidation("Referer", "https://maps.gsis.gr/valuemaps/"); req.Headers.TryAddWithoutValidation("User-Agent", "EnfiaPro/2.9 (personal use)");
            using var r = await http.SendAsync(req, ct); last = DateTime.UtcNow;
            r.EnsureSuccessStatusCode(); return await r.Content.ReadAsStringAsync(ct);
        }
        finally { Gate.Release(); }
    }

    /// Τιμή ζώνης για σημείο WGS84. Επιστρέφει null αν το σημείο δεν ανήκει σε περιοχή με ΑΠΑΑ. Τα αποτελέσματα αποθηκεύονται τοπικά (λειτουργεί και χωρίς σύνδεση για γνωστά σημεία).
    public async Task<OnlineZone?> LookupAsync(double lon, double lat, CancellationToken ct = default)
    {
        var cache = LoadCache(); var k = Key(lon, lat);
        if (cache.TryGetValue(k, out var hit)) return hit;
        var lin = Parse(await Get(QueryUrl(0, lon, lat), ct), "γραμμική");
        var cir = Parse(await Get(QueryUrl(1, lon, lat, 1), ct), "κυκλική");
        var z = Choose(lin, cir); cache[k] = z; SaveCache(cache); return z;
    }
    public Task<OnlineZone?> LookupEgsa87Async(double x, double y, CancellationToken ct = default)
    { var (lon, lat) = Geo.Egsa87ToWgs84(x, y); return LookupAsync(lon, lat, ct); }

    /// Σύντομη περιγραφή για μηνύματα/σημειώσεις.
    public static string Describe(OnlineZone z) =>
        $"{z.Kind} ζώνη {z.ZoneName}: {z.Price:N0} €/τ.μ. – {z.Municipality}{(z.Settlement != "" ? " / " + z.Settlement : "")}, ισχύς από {(z.ValidFrom?.ToString("dd/MM/yyyy") ?? "—")}" +
        (z.Sao > 0 ? $", συντελεστής οικοπέδου Σ.Ο. {z.Sao:0.00}" : "") + (z.Alternative != "" ? " (" + z.Alternative + ")" : "");
}
