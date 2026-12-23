using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Globalization;
using System.Text.RegularExpressions;
namespace EnfiaPro.Services;

// ---- Ρυθμίσεις ελέγχου στο rules.json ("lawWatch") ----
public class WatchedLaw
{
    public string Name { get; set; } = ""; public string Fek { get; set; } = "";
    public int FekNumber { get; set; } public int Year { get; set; }
    /// ΦΕΚ τροποποιήσεων που έχουν ήδη ελεγχθεί από άνθρωπο και ενσωματωθεί στους κανόνες (π.χ. "Α 198/2025")
    public List<string> ReviewedAmendments { get; set; } = new();
}
public class LawWatchRule
{
    public List<WatchedLaw> Laws { get; set; } = new();
    public List<string> Keywords { get; set; } = new();
    public int ScanYear { get; set; } public int ReviewedThroughFek { get; set; }
    public string DiavgeiaOrg { get; set; } = "";
    public List<string> DiavgeiaKeywords { get; set; } = new();
    public string DiavgeiaFromDate { get; set; } = "";
    /// ΦΕΚ Β΄ που δημοσιεύθηκαν έως αυτή την ημερομηνία (yyyy-MM-dd) έχουν ελεγχθεί από άνθρωπο· νεότερα που ταιριάζουν στις αναζητήσεις γίνονται «εκκρεμότητες».
    public string ReviewedThroughDate { get; set; } = "";
    /// Αποθετήρια legalize-gr (owner/repo) με σειρά προτεραιότητας. Το lighteternal/legalize-gr δεν ενημερώνεται από 04/2026· το ενεργό είναι το legalize-dev/legalize-gr.
    public List<string> Repos { get; set; } = new() { "legalize-dev/legalize-gr", "lighteternal/legalize-gr" };
    /// Φράσεις για πλήρες κείμενο στο search.et.gr (τεύχος Β΄)
    public List<string> SearchQueries { get; set; } = new();
    /// Αντιστοίχιση άρθρων κωδίκων → ενότητες κανόνων (για την αυτόματη ανάλυση νέων ΦΕΚ)
    public List<ArticleMapEntry> ArticleMap { get; set; } = new();
}

/// Μία πιθανή αλλαγή νομοθεσίας που χρειάζεται έλεγχο από άνθρωπο. ΔΕΝ αλλάζει ποτέ αυτόματα τους κανόνες.
public record LawAlert(string Id, string Source, string Title, string Detail, string Url);
public record LawWatchReport(List<LawAlert> Alerts, string RepoStatus, DateTime At);

/// Έλεγχος τροποποιήσεων νομοθεσίας. Πηγές:
///  1. legalize-gr (MIT): πεδίο amended_by + πλήρες κείμενο νεότερων ΦΕΚ Α΄ (αναζήτηση λέξεων-κλειδιών)
///  2. Διαύγεια (αποφάσεις/εγκύκλιοι ΑΑΔΕ, φιλτράρισμα θέματος τοπικά – η αναζήτηση λέξης του API δεν λειτουργεί)
/// ΠΡΟΣΟΧΗ: το amended_by του legalize-gr είναι ΕΛΛΙΠΕΣ (δεν περιείχε τα Α 47/2026, Α 57/2026 για το ν.5219/2025)
/// και το αποθετήριο μπορεί να καθυστερεί· γι' αυτό γίνεται και σάρωση κειμένου και εμφανίζεται η κατάσταση του αποθετηρίου.
public class LawWatchService
{
    static string RawOf(string repo) => $"https://raw.githubusercontent.com/{repo}/main/gr/";
    List<string> Repos => W.Repos.Count > 0 ? W.Repos : new() { "legalize-dev/legalize-gr", "lighteternal/legalize-gr" };
    string activeRepo = "";
    static readonly string DefaultStateFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EnfiaPro", "lawwatch.json");
    /// Μόνο για τεστ: εναλλακτική διαδρομή αρχείου κατάστασης (ώστε να μην αλλάζει η κατάσταση του χρήστη).
    public static string? StateFileOverride { get; set; }
    static string StateFile => StateFileOverride ?? DefaultStateFile;
    readonly LawWatchRule W; readonly HttpClient http;

    public class State { public List<string> Acknowledged { get; set; } = new(); public DateTime LastRun { get; set; } public int PendingCount { get; set; } /** ΦΕΚ Α΄ που έχουν ήδη σαρωθεί από PDF του ET.gr (δεν ξανακατεβαίνουν) */ public List<string> ScannedPdf { get; set; } = new();
        /// Ουρά ελέγχου: ειδοποιήσεις που δεν έχουν ακόμη ελεγχθεί από άνθρωπο (δεν χάνονται αν η πηγή δεν ξαναδιαβαστεί).
        public List<LawAlert> Queue { get; set; } = new(); public string QueueBaseline { get; set; } = "";
        /// Προέλευση κάθε PDF του Εθνικού Τυπογραφείου που κατέβηκε.
        public List<PdfSource> Sources { get; set; } = new(); public int ScanFormat { get; set; } }
    public record PdfSource(string Label, string Url, string Sha256, long Bytes, DateTime RetrievedUtc);
    const int CurrentScanFormat = 2;
    static readonly object StateLock = new();
    /// Εξαγωγή κειμένου από PDF (αντικαθίσταται στα τεστ)· προεπιλογή PDFium όπως το pipeline του legalize.
    public Func<byte[], string> PdfText { get; set; } = OcrService.ExtractTextOrOcr;
    /// Μέγιστος αριθμός PDF που κατεβαίνουν ανά έλεγχο (τα ΦΕΚ είναι 1–10 MB).
    public int MaxPdfPerRun { get; set; } = 40;

    public LawWatchService(Rules r, HttpClient? client = null)
    {
        W = r.LawWatch;
        http = client ?? new HttpClient { Timeout = TimeSpan.FromSeconds(40), MaxResponseContentBufferSize = 200_000_000 };
        if (!http.DefaultRequestHeaders.UserAgent.Any()) http.DefaultRequestHeaders.UserAgent.ParseAdd("EnfiaPro-LawWatch/1.0");
    }

    public static State LoadState()
    { try { return File.Exists(StateFile) ? JsonSerializer.Deserialize<State>(File.ReadAllText(StateFile)) ?? new() : new(); } catch { return new(); } }
    static void SaveState(State s)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(StateFile)!);
        var temp = StateFile + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(s));
        File.Move(temp, StateFile, overwrite: true);
    }
    /// Διαβάζει ξανά πριν γράψει, ώστε ένας έλεγχος σε εξέλιξη να μη σβήνει επιβεβαιώσεις που έγιναν στο μεταξύ.
    static void UpdateState(Action<State> change) { lock (StateLock) { var s = LoadState(); change(s); SaveState(s); } }
    public static void Acknowledge(string id) => UpdateState(s =>
    { if (!s.Acknowledged.Contains(id)) { s.Acknowledged.Add(id); s.PendingCount = Math.Max(0, s.PendingCount - 1); } });

    static void Enqueue(State s, LawAlert a) { s.Queue.RemoveAll(x => x.Id == a.Id); s.Queue.Add(a); }
    string ReviewBaseline => $"{W.ReviewedThroughFek}|{W.ReviewedThroughDate}|{W.DiavgeiaFromDate}";

    /// Αν μια παλιά ειδοποίηση της ουράς εξακολουθεί να περιμένει έλεγχο με βάση τους τρέχοντες κανόνες.
    bool StillOpen(LawAlert a, bool sameBaseline)
    {
        var parts = a.Id.Split(':');
        switch (parts[0])
        {
            case "scan" or "eta":
                var f = ParseFekLabel(a.Id.Substring(parts[0].Length + 1));
                return f != null && (f.Value.Year > W.ScanYear || (f.Value.Year == W.ScanYear && f.Value.Number > W.ReviewedThroughFek));
            case "amend" or "ettl" when parts.Length == 3:
                var law = W.Laws.FirstOrDefault(l => l.Fek == parts[1]);
                return law != null && !law.ReviewedAmendments.Contains(parts[2]);
            case "etb" or "diavgeia": return sameBaseline;
            default: return false;   // π.χ. «missing:» – προσωρινή κατάσταση πηγής
        }
    }

    // ---------- καθαρές συναρτήσεις (ελέγχονται με unit tests) ----------
    /// Σύνδεσμος PDF του Εθνικού Τυπογραφείου για ΦΕΚ της μορφής «Β 6492/2024» (Α=01, Β=02, Γ=03, Δ=04).
    public static string FekUrl(string label)
    {
        var m = Regex.Match(label.Trim(), @"^([ΑΒΓΔ])\s*(\d+)/(\d{4})$");
        if (!m.Success) return "";
        string issue = m.Groups[1].Value switch { "Α" => "01", "Β" => "02", "Γ" => "03", _ => "04" };
        return $"https://ia37rg02wpsa01.blob.core.windows.net/fek/{issue}/{m.Groups[3].Value}/{m.Groups[3].Value}{issue}{int.Parse(m.Groups[2].Value):00000}.pdf";
    }

    public static List<string> ParseAmendedBy(string md)
    {
        var m = Regex.Match(md, "^amended_by:\\s*\"([^\"]*)\"", RegexOptions.Multiline);
        return !m.Success ? new() : m.Groups[1].Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
    }
    /// Αριθμοί ΦΕΚ Α΄ ενός έτους από την απάντηση του GitHub «git/trees/main:gr» (αρχεία FEK-A-{n}-{έτος}.md).
    public static List<int> ParseTreeNumbers(string json, int year)
    {
        var res = new List<int>();
        try
        {
            using var d = JsonDocument.Parse(json);
            if (!d.RootElement.TryGetProperty("tree", out var t) || t.ValueKind != JsonValueKind.Array) return res;
            foreach (var x in t.EnumerateArray())
            {
                var m = Regex.Match(JStr(x, "path"), @"^FEK-A-(\d+)-(\d{4})\.md$");
                if (m.Success && int.Parse(m.Groups[2].Value) == year) res.Add(int.Parse(m.Groups[1].Value));
            }
        }
        catch { }
        res.Sort(); return res;
    }
    public static string? Field(string md, string name)
    { var m = Regex.Match(md, "^" + name + ":\\s*\"([^\"]*)\"", RegexOptions.Multiline); return m.Success ? m.Groups[1].Value : null; }
    /// Μόνο ΦΕΚ Α΄ και Β΄ μπορούν να αλλάξουν κανόνες φόρων· τα Γ΄ (προσωπικό), Δ΄ (πολεοδομικά/διορισμοί) κ.ά. αγνοούνται.
    public static bool IsRuleIssue(string label) => label.StartsWith("Α") || label.StartsWith("Β") || label.StartsWith("A") || label.StartsWith("B");

    public static string? Snippet(string md, IEnumerable<string> keywords)
    {
        foreach (var line in md.Split('\n'))
            foreach (var k in keywords)
            { int i = line.IndexOf(k, StringComparison.OrdinalIgnoreCase); if (i >= 0) return line.Substring(Math.Max(0, i - 120), Math.Min(line.Length - Math.Max(0, i - 120), 420)).Trim(); }
        return null;
    }


    // ---------- Εθνικό Τυπογραφείο (search.et.gr) – δημόσιο API, χωρίς κλειδί ----------
    // Το backend του React frontend: POST /simplesearch, GET /timeline/{id}/0 (επίσημος γράφος τροποποιήσεων), PDF από Azure Blob.
    // Περιγραφή: legalize-dev/legalize-pipeline (MIT), src/legalize/fetcher/gr/client.py. Δοκιμάστηκε 07/10/2026.
    const string EtApi = "https://searchetv99.azurewebsites.net/api";

    public static (int Issue, int Number, int Year)? ParseFekLabel(string label)
    {
        var m = Regex.Match(label.Trim(), @"^([ΑΒΓΔ])\s*(\d+)/(\d{4})$");
        if (!m.Success) return null;
        return (m.Groups[1].Value switch { "Α" => 1, "Β" => 2, "Γ" => 3, _ => 4 }, int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value));
    }

    /// Η απάντηση είναι {"status":"ok","data":"<json σε string>"}· επιστρέφει το εσωτερικό JSON.
    public static JsonDocument? UnwrapEt(string body)
    {
        using var w = JsonDocument.Parse(body);
        var root = w.RootElement;
        if (!root.TryGetProperty("status", out var st) || st.GetString() != "ok" || !root.TryGetProperty("data", out var d)) return null;
        if (d.ValueKind == JsonValueKind.String) { var t = d.GetString(); return string.IsNullOrEmpty(t) ? null : JsonDocument.Parse(t); }
        return JsonDocument.Parse(d.GetRawText());
    }
    public static string JStr(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) ? (v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : v.ToString()) : "";
    public static DateTime? EtDate(string s) =>
        DateTime.TryParseExact(s.Trim(), new[] { "MM/dd/yyyy HH:mm:ss", "MM/dd/yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

    async Task<JsonDocument?> EtPost(string path, object payload, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, EtApi + path) { Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json") };
        req.Headers.Add("Origin", "https://search.et.gr"); req.Headers.Add("Referer", "https://search.et.gr/");
        using var r = await http.SendAsync(req, ct); r.EnsureSuccessStatusCode();
        return UnwrapEt(await r.Content.ReadAsStringAsync(ct));
    }
    async Task<JsonDocument?> EtGet(string path, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, EtApi + path);
        req.Headers.Add("Origin", "https://search.et.gr"); req.Headers.Add("Referer", "https://search.et.gr/");
        using var r = await http.SendAsync(req, ct); r.EnsureSuccessStatusCode();
        return UnwrapEt(await r.Content.ReadAsStringAsync(ct));
    }
    static object SearchBody(int year, int issue, string number, string text) =>
        new { selectYear = new[] { year.ToString() }, selectIssue = new[] { issue.ToString() }, documentNumber = number, searchText = text, datePublished = "", dateReleased = "" };

    // ---------- έλεγχος ----------
    public async Task<LawWatchReport> CheckAsync(CancellationToken ct = default)
    {
        var alerts = new List<LawAlert>(); string repo;

        // 1) amended_by των παρακολουθούμενων νόμων
        foreach (var law in W.Laws)
        {
            var md = await GetFek(law.FekNumber, law.Year, ct);
            if (md == null) { alerts.Add(new($"missing:{law.Fek}", "legalize-gr", $"Δεν βρέθηκε το κείμενο του {law.Name}", "Το αποθετήριο δεν είναι προσβάσιμο ή άλλαξε η δομή του.", "")); continue; }
            foreach (var a in ParseAmendedBy(md).Where(a => !law.ReviewedAmendments.Contains(a)))
                alerts.Add(new($"amend:{law.Fek}:{a}", "legalize-gr", $"Τροποποίηση του {law.Name} από ΦΕΚ {a}", "Περιλαμβάνεται στο amended_by και δεν έχει σημειωθεί ως ελεγμένη. Ανοίξτε το ΦΕΚ (PDF Εθνικού Τυπογραφείου) και ελέγξτε αν αλλάζει τους κανόνες.", FekUrl(a)));
        }

        // 1β) Επίσημος γράφος τροποποιήσεων του Εθνικού Τυπογραφείου (timeline) – καλύπτει και ΦΕΚ Β΄
        string etStatus = "";
        foreach (var law in W.Laws)
        {
            var pf = ParseFekLabel(law.Fek); if (pf == null) continue;
            try
            {
                using var hits = await EtPost("/simplesearch", SearchBody(pf.Value.Year, pf.Value.Issue, pf.Value.Number.ToString(), ""), ct);
                if (hits == null || hits.RootElement.ValueKind != JsonValueKind.Array || hits.RootElement.GetArrayLength() == 0) { etStatus += $" ET.gr: δεν βρέθηκε το {law.Fek}."; continue; }
                var searchId = JStr(hits.RootElement[0], "search_ID");
                using var tl = await EtGet($"/timeline/{searchId}/0", ct);
                if (tl == null || tl.RootElement.ValueKind != JsonValueKind.Array) continue;
                foreach (var e in tl.RootElement.EnumerateArray())
                {
                    if (JStr(e, "timeline_Direction") != "-1") continue;              // εισερχόμενη σχέση: το άλλο έγγραφο τροποποιεί το δικό μας
                    var label = JStr(e, "timeline_PrimaryLabel"); var rel = JStr(e, "timeline_GreekLabel");
                    if (label == "" || law.ReviewedAmendments.Contains(label) || rel == "Αναφορά") continue;
                    if (!IsRuleIssue(label)) continue;                                  // ΦΕΚ Γ΄ (προσωπικό/διορισμοί), Δ΄ κ.λπ. δεν αλλάζουν κανόνες φόρων
                    alerts.Add(new($"ettl:{law.Fek}:{label}", "ET.gr (γράφος τροποποιήσεων)", $"Το ΦΕΚ {label} συνδέεται στο γράφο του ET.gr ({(rel == "" ? "σχέση" : rel)}) με τον {law.Name}", "Η σύνδεση μπορεί να είναι απλή παραπομπή ή εξουσιοδότηση. Ανοίξτε το PDF και ελέγξτε αν αλλάζει τα συγκεκριμένα άρθρα· δεν έχει σημειωθεί ως ελεγμένο.", FekUrl(label)));
                }
            }
            catch (Exception ex) { etStatus += $" ET.gr timeline {law.Fek}: {ex.Message}."; }
        }

        // 1γ) Νέα ΦΕΚ Β΄ (υπουργικές αποφάσεις, αποφάσεις ΑΑΔΕ) με πλήρες κείμενο στις φράσεις αναζήτησης
        if (DateTime.TryParseExact(W.ReviewedThroughDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var since) && W.SearchQueries.Count > 0)
        {
            var found = new Dictionary<string, (DateTime Date, List<string> Q)>();
            for (int yr = since.Year; yr <= DateTime.Now.Year; yr++)
                foreach (var q in W.SearchQueries)
                    try
                    {
                        using var res = await EtPost("/simplesearch", SearchBody(yr, 2, "", q), ct);
                        if (res == null || res.RootElement.ValueKind != JsonValueKind.Array) continue;
                        foreach (var h in res.RootElement.EnumerateArray())
                        {
                            var label = JStr(h, "search_PrimaryLabel"); var d = EtDate(JStr(h, "search_PublicationDate"));
                            if (label == "" || d == null || d.Value.Date <= since) continue;
                            if (!found.TryGetValue(label, out var v)) found[label] = (d.Value, new List<string> { q }); else v.Q.Add(q);
                        }
                    }
                    catch (Exception ex) { etStatus += $" ET.gr αναζήτηση «{q}» {yr}: {ex.Message}."; break; }
            int betaDone = 0;
            foreach (var (label, v) in found.OrderBy(x => x.Value.Date))
            {
                string detail = "Νέο ΦΕΚ Β΄ με σχετικούς όρους – ανοίξτε το PDF και ελέγξτε αν αλλάζει κανόνες/διαδικασίες/έντυπα.";
                if (betaDone < 12)   // κείμενο του PDF: θέμα + αποσπάσματα, αποθήκευση στη βιβλιοθήκη εγγράφων (offline)
                    try
                    {
                        using var r = await http.GetAsync(FekUrl(label), ct);
                        if (r.IsSuccessStatusCode)
                        {
                            var data = await r.Content.ReadAsByteArrayAsync(ct); RecordSource(label, data);
                            var txt = PdfText(data); betaDone++;
                            var subject = Regex.Match(txt, @"(?s)(?:Θέμα|ΘΕΜΑ|ΑΠΟΦΑΣΗ|Απόφαση)\s*[:\-]?\s*(.{20,300}?)(?:\r?\n\s*\r?\n|\. )");
                            var hitB = Snippet(txt, W.Keywords); var nl = Environment.NewLine + Environment.NewLine;
                            detail = (subject.Success ? "Θέμα: " + Regex.Replace(subject.Groups[1].Value, @"\s+", " ").Trim() + nl : "") + (hitB != null ? "Απόσπασμα: " + hitB + nl : "") + "Το κείμενο αποθηκεύτηκε στη βιβλιοθήκη εγγράφων (Νομικές πηγές) για χρήση εκτός σύνδεσης.";
                            SaveToLibrary($"ΦΕΚ {label} (αυτόματη λήψη)", txt, FekUrl(label));
                        }
                    }
                    catch (OperationCanceledException) { throw; }
                    catch { }
                alerts.Add(new($"etb:{label}", "ET.gr (νέο ΦΕΚ Β΄)", $"ΦΕΚ {label} ({v.Date:dd/MM/yyyy}) περιέχει: {string.Join("; ", v.Q.Distinct())}", detail, FekUrl(label)));
            }
        }

        // 2) σάρωση κειμένου νεότερων ΦΕΚ Α΄ (το amended_by δεν είναι αξιόπιστο)
        // Η αρίθμηση στο αποθετήριο έχει κενά (π.χ. 2026: 1, 10–13, 128…) → πρώτα λίστα αρχείων από το GitHub, αλλιώς σάρωση με ανοχή κενών.
        int lastSeen = 0, lastYear = W.ScanYear, scanned = 0; string lastDate = "";
        async Task ScanYear(int yr, int fromN, List<int>? known)
        {
            IEnumerable<int> nums;
            if (known != null) nums = known.Where(n => n > fromN);
            else { var l = new List<int>(); int misses = 0; for (int n = fromN + 1; misses < 40 && n < fromN + 600; n++) { var probe = await GetFek(n, yr, ct); if (probe == null) { misses++; continue; } misses = 0; l.Add(n); } nums = l; }
            foreach (var n in nums)
            {
                var md = await GetFek(n, yr, ct); if (md == null) continue;
                scanned++; if (n > lastSeen || yr != lastYear) { lastSeen = n; lastYear = yr; }
                lastDate = Field(md, "publication_date") ?? lastDate;
                var al = ScanAlert($"Α {n}/{yr}", md, "legalize-gr", Field(md, "source") ?? "", Field(md, "publication_date") ?? "");
                if (al != null) alerts.Add(al);
            }
        }
        // Συμπλήρωμα: ΦΕΚ Α΄ που ΛΕΙΠΟΥΝ από το αποθετήριο (κενά αρίθμησης ή καθυστέρηση) κατεβαίνουν από το ET.gr και διαβάζονται με PDFium
        // Παλιότερες εκδόσεις σημείωναν τα PDF ως σαρωμένα χωρίς να κρατούν την ειδοποίηση: σάρωση ξανά μία φορά.
        UpdateState(s => { if (s.ScanFormat < CurrentScanFormat) { s.ScannedPdf.Clear(); s.ScanFormat = CurrentScanFormat; } });
        var st0 = LoadState(); int pdfDone = 0; bool pdfCapped = false;
        async Task ScanGaps(int yr, int fromN, List<int>? known)
        {
            var have = known?.ToHashSet() ?? new HashSet<int>();
            int maxKnown = known is { Count: > 0 } ? known.Max() : fromN;
            async Task<bool> One(int n)
            {
                var label = $"Α {n}/{yr}";
                if (st0.ScannedPdf.Contains(label)) return true;
                if (pdfDone >= MaxPdfPerRun) { pdfCapped = true; return true; }
                byte[]? bytes;
                try { using var r = await http.GetAsync(FekUrl(label), ct); if (!r.IsSuccessStatusCode) return false; bytes = await r.Content.ReadAsByteArrayAsync(ct); }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex) { etStatus += $" PDF {label}: {ex.Message}."; return false; }
                pdfDone++; RecordSource(label, bytes);
                string text; try { text = PdfText(bytes); } catch (Exception ex) { etStatus += $" PDF {label}: δεν διαβάστηκε ({ex.Message})."; return true; }
                // Χωρίς κείμενο (π.χ. σαρωμένη εικόνα χωρίς OCR) δεν θεωρείται ελεγμένο – ξαναδοκιμάζεται.
                if (string.IsNullOrWhiteSpace(text)) { etStatus += $" PDF {label}: χωρίς αναγνώσιμο κείμενο."; return true; }
                st0.ScannedPdf.Add(label);
                var al = ScanAlert(label, text, "ET.gr PDF (συμπλήρωμα legalize)", FekUrl(label), "");
                if (al != null) { alerts.Add(al); UpdateState(s => Enqueue(s, al)); }
                UpdateState(s => { if (!s.ScannedPdf.Contains(label)) s.ScannedPdf.Add(label); });
                return true;
            }
            // κενά κάτω από το τελευταίο γνωστό (μόνο όταν η λίστα του αποθετηρίου είναι διαθέσιμη)
            if (known != null) for (int n = fromN + 1; n < maxKnown; n++) if (!have.Contains(n)) await One(n);
            // πέρα από το τελευταίο γνωστό: συνεχίζει μέχρι 3 συνεχόμενα ανύπαρκτα
            int miss = 0; for (int n = Math.Max(maxKnown, lastSeenOf(yr, fromN)) + 1; miss < 3 && n < maxKnown + 400; n++) { if (await One(n)) miss = 0; else miss++; }
        }
        int lastSeenOf(int yr, int fromN) => yr == lastYear ? Math.Max(lastSeen, fromN) : fromN;
        for (int yr = W.ScanYear; yr <= DateTime.Now.Year; yr++)
        {
            var known = await ListYear(yr, ct);
            await ScanYear(yr, yr == W.ScanYear ? W.ReviewedThroughFek : 0, known);
            await ScanGaps(yr, yr == W.ScanYear ? W.ReviewedThroughFek : 0, known);
        }
        if (pdfCapped) etStatus += $" Έγιναν {pdfDone} λήψεις PDF (όριο ανά έλεγχο {MaxPdfPerRun})· τρέξτε ξανά τον έλεγχο για τα υπόλοιπα.";
        else if (pdfDone > 0) etStatus += $" Συμπλήρωμα από PDF ET.gr: σαρώθηκαν {pdfDone} ΦΕΚ Α΄ που λείπουν από το αποθετήριο.";
        repo = lastSeen == 0 ? $"Το αποθετήριο legalize-gr ({(activeRepo == "" ? "μη προσβάσιμο" : activeRepo)}) δεν έχει ΦΕΚ Α΄ μετά το Α {W.ReviewedThroughFek}/{W.ScanYear}." : $"Αποθετήριο {activeRepo}: σαρώθηκαν {scanned} ΦΕΚ Α΄· τελευταίο Α {lastSeen}/{lastYear} ({lastDate}).";
        // 2β) Δεύτερη γραμμή άμυνας: πλήρες κείμενο ΦΕΚ Α΄ στο ET.gr (το αποθετήριο καθυστερεί ή έχει κενά, π.χ. λείπουν τα Α΄ 59–127/2026)
        var seenA = alerts.Where(x => x.Id.StartsWith("scan:")).Select(x => x.Id.Substring(5)).ToHashSet();
        var etA = new Dictionary<string, (DateTime Date, List<string> Q)>();
        if (W.SearchQueries.Count > 0)
            for (int yr = W.ScanYear; yr <= DateTime.Now.Year; yr++)
                foreach (var q in W.SearchQueries)
                    try
                    {
                        using var res = await EtPost("/simplesearch", SearchBody(yr, 1, "", q), ct);
                        if (res == null || res.RootElement.ValueKind != JsonValueKind.Array) continue;
                        foreach (var h in res.RootElement.EnumerateArray())
                        {
                            var label = JStr(h, "search_PrimaryLabel"); var pf = ParseFekLabel(label); var d = EtDate(JStr(h, "search_PublicationDate"));
                            if (pf == null || d == null) continue;
                            if (pf.Value.Year == W.ScanYear && pf.Value.Number <= W.ReviewedThroughFek) continue;   // ελέγχθηκε από άνθρωπο
                            if (seenA.Contains(label)) continue;
                            if (!etA.TryGetValue(label, out var v)) etA[label] = (d.Value, new List<string> { q }); else v.Q.Add(q);
                        }
                    }
                    catch (Exception ex) { etStatus += $" ET.gr ΦΕΚ Α΄ «{q}» {yr}: {ex.Message}."; break; }
        foreach (var (label, v) in etA.OrderBy(x => x.Value.Date))
            alerts.Add(new($"eta:{label}", "ET.gr (νέο ΦΕΚ Α΄)", $"ΦΕΚ {label} ({v.Date:dd/MM/yyyy}) περιέχει: {string.Join("; ", v.Q.Distinct())}", "Νέος νόμος/ΠΝΠ με σχετικούς όρους (το legalize-gr δεν τον είχε ή καθυστερεί) – ανοίξτε το PDF και ελέγξτε αν αλλάζει κανόνες.", FekUrl(label)));
        repo += etStatus + " Το αποθετήριο μπορεί να καθυστερεί· ελέγξτε και το search.et.gr για νεότερους νόμους και τα ΦΕΚ Β΄ (υπουργικές αποφάσεις) που ΔΕΝ καλύπτονται.";

        // 3) Διαύγεια: αποφάσεις/εγκύκλιοι ΑΑΔΕ
        if (!string.IsNullOrWhiteSpace(W.DiavgeiaOrg))
            foreach (var type in new[] { "Α.2", "Α.3" })
            {
                try
                {
                    var url = $"https://diavgeia.gov.gr/opendata/search.json?org={W.DiavgeiaOrg}&decision_type={Uri.EscapeDataString(type)}&from_issue_date={W.DiavgeiaFromDate}&size=500";
                    using var doc = JsonDocument.Parse(await http.GetStringAsync(url, ct));
                    foreach (var d in doc.RootElement.GetProperty("decisions").EnumerateArray())
                    {
                        var subj = d.GetProperty("subject").GetString() ?? "";
                        if (!W.DiavgeiaKeywords.Any(k => subj.Contains(k, StringComparison.OrdinalIgnoreCase))) continue;
                        var ada = d.GetProperty("ada").GetString() ?? "";
                        alerts.Add(new($"diavgeia:{ada}", "Διαύγεια", $"Απόφαση/εγκύκλιος ΑΑΔΕ {ada}", subj.Replace("\n", " "), $"https://diavgeia.gov.gr/doc/{ada}"));
                    }
                }
                catch (Exception ex) { repo += $" (Διαύγεια {type}: {ex.Message})"; }
            }

        var pending = new List<LawAlert>();
        UpdateState(st =>
        {
            var ack = st.Acknowledged.ToHashSet(); var found = alerts.Select(a => a.Id).ToHashSet();
            bool same = st.QueueBaseline == ReviewBaseline;
            pending = alerts.Concat(st.Queue.Where(a => !found.Contains(a.Id) && StillOpen(a, same))).Where(a => !ack.Contains(a.Id)).ToList();
            st.Queue = pending.Where(a => !a.Id.StartsWith("missing:")).ToList(); st.QueueBaseline = ReviewBaseline;
            st.LastRun = DateTime.Now; st.PendingCount = pending.Count;
        });
        return new LawWatchReport(pending, repo, DateTime.Now);
    }

    /// Λίστα αριθμών ΦΕΚ Α΄ του έτους από το πρώτο αποθετήριο που απαντά· null αν το API δεν είναι διαθέσιμο.
    async Task<List<int>?> ListYear(int year, CancellationToken ct)
    {
        foreach (var repo in Repos)
            try
            {
                using var r = await http.GetAsync($"https://api.github.com/repos/{repo}/git/trees/main:gr", ct);
                if (!r.IsSuccessStatusCode) continue;
                var l = ParseTreeNumbers(await r.Content.ReadAsStringAsync(ct), year);
                if (l.Count > 0) { activeRepo = repo; return l; }
            }
            catch (OperationCanceledException) { throw; }
            catch { }
        return null;
    }
    /// Κείμενο ΦΕΚ Α΄ από το ενεργό αποθετήριο (ή το πρώτο που το έχει).
    async Task<string?> GetFek(int n, int year, CancellationToken ct)
    {
        var order = activeRepo == "" ? Repos : Repos.OrderBy(x => x == activeRepo ? 0 : 1).ToList();
        foreach (var repo in order)
        {
            var md = await Get($"{RawOf(repo)}FEK-A-{n}-{year}.md", ct);
            if (md != null) { if (activeRepo == "") activeRepo = repo; return md; }
        }
        return null;
    }
    /// Αποθήκευση του κειμένου σχετικού ΦΕΚ στη βιβλιοθήκη εγγράφων (offline). Ποτέ δεν εμποδίζει τον έλεγχο αν αποτύχει.
    static void RecordSource(string label, byte[] data)
    {
        var rec = new PdfSource(label, FekUrl(label), Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(data)).ToLowerInvariant(), data.Length, DateTime.UtcNow);
        UpdateState(s => { s.Sources.RemoveAll(x => x.Label == label && x.Sha256 == rec.Sha256); s.Sources.Add(rec); if (s.Sources.Count > 2000) s.Sources.RemoveAt(0); });
    }

    static void SaveToLibrary(string title, string text, string source)
    { try { new DocLibrary().ImportText(title, text, source, "auto", "Αυτόματη λήψη από τον έλεγχο νόμων"); } catch { } }

    /// Αυτόματη ανάλυση ενός ΦΕΚ Α΄: «ΤΡΟΠΟΠΟΙΕΙ» (ευρήματα με άρθρο κώδικα, ενέργεια, ποσά, ισχύ, ενότητα κανόνων) ή απλή αναφορά λέξεων-κλειδιών.
    LawAlert? ScanAlert(string label, string text, string source, string url, string pubDate)
    {
        var findings = LawAnalyzer.Analyze(text, W.ArticleMap).Where(f => f.Mapped || f.Code is "ΚΦΠ" or "ν.4223/2013" or "ν.2961/2001").ToList();
        var hit = Snippet(text, W.Keywords);
        if (findings.Count == 0 && hit == null) return null;
        var when = pubDate == "" ? "" : $" ({pubDate})";
        SaveToLibrary($"ΦΕΚ {label} (αυτόματη λήψη)", text, url);
        if (findings.Count == 0) return new($"scan:{label}", source, $"ΦΕΚ {label}{when}: απλή αναφορά λέξεων-κλειδιά ΕΝΦΙΑ/ΚΦΠ (καμία τροποποίηση κώδικα)", hit!, url);
        var what = string.Join(", ", findings.Select(f => $"{f.Code} άρθρο {f.TargetArticle}").Distinct());
        bool mapped = findings.Any(f => f.Mapped);
        return new($"scan:{label}", source, $"ΦΕΚ {label}{when} ΤΡΟΠΟΠΟΙΕΙ {what}" + (mapped ? " – επηρεάζει κανόνες" : ""),
            LawAnalyzer.Summarize(findings) + Environment.NewLine + Environment.NewLine + "Απόσπασμα: " + findings.OrderByDescending(f => f.Mapped).First().Excerpt, url);
    }

    async Task<string?> Get(string url, CancellationToken ct)
    {
        try { using var r = await http.GetAsync(url, ct); return r.IsSuccessStatusCode ? await r.Content.ReadAsStringAsync(ct) : null; }
        catch (OperationCanceledException) { throw; }
        catch { return null; }
    }
}
