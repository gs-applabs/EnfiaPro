using System.Net.Http;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace EnfiaPro.Services;

/// Έγγραφο της βιβλιοθήκης: ενσωματωμένο (Data/sources, μόνο ανάγνωση) ή του χρήστη (%APPDATA%\EnfiaPro\sources, με δυνατότητα διόρθωσης).
public record LibDoc(string File, string Title, string Use, string Kind, string Source, DateTime Imported, bool Edited, bool Verified, bool BuiltIn, bool HasPdf, string PdfFile = "")
{
    public bool IsResearchReference => string.Equals(Kind, "reference", StringComparison.OrdinalIgnoreCase);
    public bool CanDraftRules => !IsResearchReference;
    public bool CanMarkVerified => !BuiltIn && !IsResearchReference;
}

/// Βιβλιοθήκη εγγράφων εκτός σύνδεσης: εισαγωγή PDF (ΦΕΚ, εγκύκλιοι, αποφάσεις) → κείμενο με PDFium, οπτικός έλεγχος σελίδων, διόρθωση κειμένου
/// (το πρωτότυπο της εξαγωγής φυλάσσεται πάντα), σήμανση «ελεγμένο», αναζήτηση και αυτόματη ανάλυση άρθρων/ποσών – όλα τοπικά.
public class DocLibrary
{
    public static string? FolderOverride { get; set; }
    public static string UserFolder => FolderOverride ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EnfiaPro", "sources");
    static string IndexPath => Path.Combine(UserFolder, "index.json");
    static readonly JsonSerializerOptions Opt = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    class Entry { public string File { get; set; } = ""; public string Title { get; set; } = ""; public string Use { get; set; } = ""; public string Kind { get; set; } = "pdf"; public string Source { get; set; } = ""; public DateTime Imported { get; set; } public bool Edited { get; set; } public bool Verified { get; set; } }

    static List<Entry> LoadIndex()
    { try { return File.Exists(IndexPath) ? JsonSerializer.Deserialize<List<Entry>>(File.ReadAllText(IndexPath)) ?? new() : new(); } catch { return new(); } }
    static void SaveIndex(List<Entry> l) { Directory.CreateDirectory(UserFolder); AtomicLocalFile.WriteText(IndexPath, JsonSerializer.Serialize(l, Opt)); }
    static LibDoc ToDoc(Entry e) => new(e.File, e.Title, e.Use, e.Kind, e.Source, e.Imported, e.Edited, e.Verified && !string.Equals(e.Kind, "reference", StringComparison.OrdinalIgnoreCase), false, File.Exists(PdfPath(e.File)));
    static string PdfPath(string file) => Path.Combine(UserFolder, Path.ChangeExtension(file, ".pdf"));
    static string OrigPath(string file) => Path.Combine(UserFolder, Path.ChangeExtension(file, ".orig.md"));

    public static string Slug(string s)
    {
        var t = Regex.Replace(s.Normalize(NormalizationForm.FormKD).ToLowerInvariant(), @"[^a-z0-9α-ωάέήίόύώϊϋΐΰ]+", "-").Trim('-');
        return t.Length == 0 ? "eggrafo" : t.Length > 60 ? t[..60].TrimEnd('-') : t;
    }

    /// Ενσωματωμένα + του χρήστη (ο χρήστης με το ίδιο όνομα αρχείου υπερισχύει).
    public List<LibDoc> List()
    {
        var user = LoadIndex().Where(e => File.Exists(Path.Combine(UserFolder, e.File))).Select(ToDoc).ToList();
        var built = OfflineSources.List().Where(b => user.All(u => u.File != b.File)).Select(b => new LibDoc(b.File, b.Title, b.Use, b.Kind, string.IsNullOrWhiteSpace(b.Source) ? "Data/sources" : b.Source, DateTime.MinValue, false, !string.Equals(b.Kind, "reference", StringComparison.OrdinalIgnoreCase), true, b.Pdf != "" && File.Exists(Path.Combine(OfflineSources.Folder, b.Pdf)), b.Pdf));
        return user.OrderByDescending(u => u.Imported).Concat(built).ToList();
    }

    public string Read(LibDoc d) => d.BuiltIn ? File.ReadAllText(Path.Combine(OfflineSources.Folder, d.File)) : File.ReadAllText(Path.Combine(UserFolder, d.File));
    public string? ReadOriginal(LibDoc d) => !d.BuiltIn && File.Exists(OrigPath(d.File)) ? File.ReadAllText(OrigPath(d.File)) : null;
    public byte[]? ReadPdf(LibDoc d) => d.BuiltIn ? (d.PdfFile != "" && File.Exists(Path.Combine(OfflineSources.Folder, d.PdfFile)) ? File.ReadAllBytes(Path.Combine(OfflineSources.Folder, d.PdfFile)) : null) : File.Exists(PdfPath(d.File)) ? File.ReadAllBytes(PdfPath(d.File)) : null;

    static string Header(string title, string source, string kind) =>
        $"---\ntitle: \"{title.Replace("\"", "'")}\"\nsource: \"{source.Replace("\"", "'")}\"\nkind: \"{kind}\"\nimported: \"{DateTime.Now:yyyy-MM-dd}\"\ntext_state: \"extracted_from_pdf\"\n---\n";

    string UniqueFile(string title, List<Entry> idx)
    {
        var baseName = Slug(title); var f = baseName + ".md"; int i = 2;
        while (idx.Any(e => e.File == f) || OfflineSources.List().Any(b => b.File == f) || File.Exists(Path.Combine(UserFolder, f))) f = $"{baseName}-{i++}.md";
        return f;
    }

    /// Εισαγωγή PDF: εξαγωγή κειμένου (PDFium), αποθήκευση .md + πρωτότυπο εξαγωγής (.orig.md) + αντίγραφο του PDF για οπτικό έλεγχο.
    public LibDoc ImportPdf(byte[] pdf, string title, string use = "", string source = "", string kind = "pdf", Func<byte[], string>? extractor = null, bool keepPdf = true)
    {
        var text = (extractor ?? OcrService.ExtractTextOrOcr)(pdf);
        if (text.StartsWith("[OCR")) { kind = "ocr"; use = (use + " · κείμενο από OCR (προσχέδιο – ελέγξτε με το PDF)").Trim(" ·".ToCharArray()); }
        var idx = LoadIndex(); Directory.CreateDirectory(UserFolder);
        var file = UniqueFile(title, idx);
        var full = Header(title, source, kind) + "\n" + text;
        AtomicLocalFile.WriteText(Path.Combine(UserFolder, file), full); AtomicLocalFile.WriteText(OrigPath(file), full);
        if (keepPdf) AtomicLocalFile.Write(PdfPath(file), s => s.Write(pdf));
        var e = new Entry { File = file, Title = title, Use = use, Kind = kind, Source = source, Imported = DateTime.Now };
        idx.Add(e); SaveIndex(idx); return ToDoc(e);
    }

    /// «Α΄ 50/1986», «Α 50/1986», «A50/1986», «Β΄6492/2024» → «Α 50/1986» (μορφή που δέχεται το LawWatch.FekUrl)· αλλιώς null.
    public static string? NormalizeFekLabel(string s)
    {
        var m = Regex.Match(s ?? "", @"^\s*(?:ΦΕΚ\s*)?([ΑΒΓΔABGD])\s*[΄'’`]?\s*(\d{1,5})\s*/\s*(\d{4})\s*$", RegexOptions.IgnoreCase);
        if (!m.Success) return null;
        string l = m.Groups[1].Value.ToUpperInvariant() switch { "A" => "Α", "B" => "Β", "G" => "Γ", "D" => "Δ", var x => x };
        return $"{l} {int.Parse(m.Groups[2].Value)}/{m.Groups[3].Value}";
    }

    /// Αυτόματη λήψη ΦΕΚ από το Εθνικό Τυπογραφείο (ΦΕΚ οποιουδήποτε έτους· τα παλιά είναι σκαναρισμένα – το κείμενο μπορεί να είναι κενό, χρησιμοποιήστε «Προβολή PDF»).
    public async Task<LibDoc> DownloadFekAsync(string label, HttpClient? http = null, Func<byte[], string>? extractor = null, CancellationToken ct = default)
    {
        var norm = NormalizeFekLabel(label) ?? throw new ArgumentException("Μη έγκυρη μορφή ΦΕΚ – π.χ. «Α΄ 50/1986» ή «Β΄ 6492/2024».");
        var url = LawWatchService.FekUrl(norm);
        var ex = LoadIndex().FirstOrDefault(e => e.Source == url && File.Exists(Path.Combine(UserFolder, e.File)));
        if (ex != null) return ToDoc(ex);
        using var own = http == null ? new HttpClient { Timeout = TimeSpan.FromSeconds(90), MaxResponseContentBufferSize = 200_000_000 } : null;
        using var r = await (http ?? own!).GetAsync(url, ct);
        if (!r.IsSuccessStatusCode) throw new InvalidOperationException($"Το ΦΕΚ {norm} δεν βρέθηκε στο Εθνικό Τυπογραφείο (HTTP {(int)r.StatusCode}).");
        var bytes = await r.Content.ReadAsByteArrayAsync(ct);
        if (bytes.Length < 1000 || bytes[0] != '%' || bytes[1] != 'P') throw new InvalidOperationException($"Η απάντηση για το ΦΕΚ {norm} δεν είναι PDF.");
        var m = Regex.Match(norm, @"^(.)\s(\d+)/(\d{4})$");
        return ImportPdf(bytes, $"ΦΕΚ {m.Groups[1].Value}΄{m.Groups[2].Value}/{m.Groups[3].Value} (Εθνικό Τυπογραφείο)", "Αυτόματη λήψη από το Εθνικό Τυπογραφείο", url, "et", extractor);
    }

    /// Κείμενο που έχει ήδη εξαχθεί (π.χ. αυτόματη λήψη από τον έλεγχο νόμων) – αν υπάρχει ήδη έγγραφο με την ίδια πηγή δεν διπλογράφεται.
    public LibDoc ImportText(string title, string text, string source, string kind = "auto", string use = "")
    {
        var idx = LoadIndex(); var ex = idx.FirstOrDefault(e => e.Source == source && source != "");
        if (ex != null) return ToDoc(ex);
        Directory.CreateDirectory(UserFolder); var file = UniqueFile(title, idx);
        var full = Header(title, source, kind) + "\n" + text;
        AtomicLocalFile.WriteText(Path.Combine(UserFolder, file), full); AtomicLocalFile.WriteText(OrigPath(file), full);
        var e = new Entry { File = file, Title = title, Use = use, Kind = kind, Source = source, Imported = DateTime.Now };
        idx.Add(e); SaveIndex(idx); return ToDoc(e);
    }

    /// Αντιγραφή ενσωματωμένου εγγράφου στον χρήστη, ώστε να διορθωθεί/σχολιαστεί (το ενσωματωμένο δεν αλλάζει).
    public LibDoc CopyBuiltIn(LibDoc d)
    {
        if (!d.BuiltIn) return d;
        var idx = LoadIndex(); Directory.CreateDirectory(UserFolder); var file = UniqueFile(d.Title + " (αντίγραφο)", idx); var text = Read(d);
        AtomicLocalFile.WriteText(Path.Combine(UserFolder, file), text); AtomicLocalFile.WriteText(OrigPath(file), text);
        var e = new Entry { File = file, Title = d.Title + " (αντίγραφο)", Use = d.Use,
            Kind = d.IsResearchReference ? "reference" : "copy",
            Source = d.IsResearchReference ? d.Source : d.File, Imported = DateTime.Now };
        idx.Add(e); SaveIndex(idx); return ToDoc(e);
    }

    /// Αποθήκευση διορθωμένου κειμένου. Επιστρέφει false αν δεν άλλαξε τίποτα. Η σήμανση «ελεγμένο» αφαιρείται (νέο κείμενο = νέος έλεγχος).
    public bool SaveText(LibDoc d, string text)
    {
        if (d.BuiltIn) throw new InvalidOperationException("Τα ενσωματωμένα έγγραφα δεν επεξεργάζονται· κάντε πρώτα αντιγραφή.");
        var path = Path.Combine(UserFolder, d.File); if (File.Exists(path) && File.ReadAllText(path) == text) return false;
        AtomicLocalFile.WriteText(path, text);
        var idx = LoadIndex(); var e = idx.FirstOrDefault(x => x.File == d.File); if (e != null) { e.Edited = ReadOriginalText(d.File) != text; e.Verified = false; SaveIndex(idx); }
        return true;
    }
    static string? ReadOriginalText(string file) => File.Exists(OrigPath(file)) ? File.ReadAllText(OrigPath(file)) : null;

    public void Revert(LibDoc d)
    {
        var o = ReadOriginalText(d.File); if (o == null) return;
        AtomicLocalFile.WriteText(Path.Combine(UserFolder, d.File), o);
        var idx = LoadIndex(); var e = idx.FirstOrDefault(x => x.File == d.File); if (e != null) { e.Edited = false; e.Verified = false; SaveIndex(idx); }
    }

    public void SetVerified(LibDoc d, bool v)
    {
        if (d.BuiltIn) throw new InvalidOperationException("Το ενσωματωμένο έγγραφο δεν αλλάζει κατάσταση.");
        var idx = LoadIndex(); var e = idx.FirstOrDefault(x => x.File == d.File);
        if (e == null) return;
        // Check the persisted kind, not only the caller's possibly stale document.
        if (v && (!d.CanMarkVerified || string.Equals(e.Kind, "reference", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Η ερευνητική παραπομπή δεν πιστοποιείται ως πρωτότυπο. Εισαγάγετε το επίσημο έγγραφο χωριστά.");
        e.Verified = v; SaveIndex(idx);
    }

    public void Delete(LibDoc d)
    {
        if (d.BuiltIn) throw new InvalidOperationException("Τα ενσωματωμένα έγγραφα δεν διαγράφονται.");
        foreach (var p in new[] { Path.Combine(UserFolder, d.File), OrigPath(d.File), PdfPath(d.File) }) try { if (File.Exists(p)) File.Delete(p); } catch { }
        var idx = LoadIndex(); idx.RemoveAll(x => x.File == d.File); SaveIndex(idx);
    }

    /// Εισαγωγή πολλών αρχείων PDF (π.χ. με σύρσιμο)· επιστρέφει το αρχείο του τελευταίου που εισήχθη.
    public static List<string> ImportPdfFiles(IEnumerable<string> paths, out string? last)
    {
        var lib = new DocLibrary(); var errors = new List<string>(); last = null;
        foreach (var f in paths)
            try { var d = lib.ImportPdf(File.ReadAllBytes(f), Path.GetFileNameWithoutExtension(f), "Εισαγωγή χρήστη", f, "pdf"); last = d.File; }
            catch (Exception ex) { errors.Add($"{Path.GetFileName(f)}: {ex.Message}"); }
        return errors;
    }

    /// Αυτόματη ανάλυση εγγράφου: ευρήματα (άρθρα κωδίκων που τροποποιούνται, ποσά, ισχύς, ενότητες κανόνων).
    public static string Analyze(string text, IReadOnlyList<ArticleMapEntry> map)
    {
        var f = LawAnalyzer.Analyze(text, map);
        if (f.Count == 0) return "Δεν βρέθηκαν διατάξεις που τροποποιούν άρθρα φορολογικών κωδίκων (π.χ. ΚΦΠ, ΚΦΔ). Το έγγραφο είναι είτε πρωτογενές κείμενο κώδικα είτε δεν αφορά τροποποιήσεις.";
        return $"Βρέθηκαν {f.Count} διατάξεις που τροποποιούν άρθρα κωδίκων:\n\n" + LawAnalyzer.Summarize(f) + "\n\nΑποσπάσματα:\n" + string.Join("\n\n", f.Select(x => $"[{x.Code} άρθρο {x.TargetArticle}] {x.Excerpt}"));
    }

    /// Αριθμητικά δεδομένα του κειμένου (ποσά σε €, ποσοστά) με τη γραμμή τους – βοηθά στον έλεγχο πινάκων που δεν διαβάστηκαν σωστά από το PDF.
    public static List<(int Line, string Text)> NumericLines(string text, int max = 400) =>
        text.Split('\n').Select((l, i) => (Line: i + 1, Text: l.Trim())).Where(x => Regex.IsMatch(x.Text, @"\d[\d.]*,\d+|\d{1,3}(?:\.\d{3})+|\d+\s*%")).Take(max).ToList();
}
