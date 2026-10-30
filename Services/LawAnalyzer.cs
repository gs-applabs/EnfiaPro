using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
namespace EnfiaPro.Services;

/// Αντιστοίχιση άρθρων κωδίκων → ενότητα κανόνων της εφαρμογής (rules.json → lawWatch.articleMap).
public class ArticleMapEntry
{
    public string Code { get; set; } = "";        // π.χ. "ΚΦΠ", "ΚΦΔ"
    public string Articles { get; set; } = "";    // "11" ή "40-45" ή "15Β"
    public string Section { get; set; } = "";     // ποιες ενότητες του rules.json / υπολογισμού επηρεάζονται
    public bool Matches(string code, int number) =>
        Code == code && Articles.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Any(a =>
        {
            var p = a.Split('-'); return p.Length == 2 && int.TryParse(p[0], out var lo) && int.TryParse(p[1], out var hi) ? number >= lo && number <= hi : int.TryParse(Regex.Match(a, @"^\d+").Value, out var one) && one == number;
        });
}

/// Ένα εύρημα: ο νόμος τροποποιεί συγκεκριμένο άρθρο φορολογικού κώδικα.
/// Πρόταση αλλαγής ποσού/ποσοστού: ο νόμος αντικαθιστά «Old» με «New» και η παλιά τιμή βρέθηκε στα εν λόγω σημεία του rules.json.
public record RuleChange(string OldText, string NewText, decimal OldValue, decimal NewValue, IReadOnlyList<string> Paths);

public record LawFinding(string Code, string TargetArticle, string Action, string Section, string LawArticle, string Title, string Excerpt, string Effective, IReadOnlyList<string> Amounts, IReadOnlyList<RuleChange>? Changes = null)
{
    public bool Mapped => Section != "";
}

/// Αυτόματη ανάλυση του κειμένου νέου ΦΕΚ (Markdown από legalize-gr ή κείμενο PDF): βρίσκει ποια άρθρα ποιων κωδίκων τροποποιούνται, με ποια ενέργεια,
/// ποια ποσά/ποσοστά αναφέρονται, από πότε ισχύουν και ποια ενότητα των κανόνων της εφαρμογής αφορούν. ΔΕΝ αλλάζει κανόνες – προετοιμάζει τον έλεγχο.
public static class LawAnalyzer
{
    static readonly (string Code, Regex Re)[] Codes =
    {
        ("ΚΦΠ", new(@"Κώδικ(?:α|ας)\s+Φορολογίας\s+Περιουσίας|ν\.\s?5219/2025", RegexOptions.Compiled)),
        ("ΚΦΔ", new(@"Κώδικ(?:α|ας)\s+Φορολογικής\s+Διαδικασίας|ν\.\s?5104/2024", RegexOptions.Compiled)),
        ("ν.4223/2013", new(@"ν\.\s?4223/2013", RegexOptions.Compiled)),
        ("ν.2961/2001", new(@"ν\.\s?2961/2001", RegexOptions.Compiled)),
        ("ΚΦΕ", new(@"Κώδικ(?:α|ας)\s+Φορολογίας\s+Εισοδήματος|ν\.\s?4172/2013", RegexOptions.Compiled)),
        ("ΚΦΠΑ", new(@"Κώδικ(?:α|ας)\s+Φόρου\s+Προστιθέμενης\s+Αξίας|ν\.\s?5144/2024", RegexOptions.Compiled)),
    };
    static readonly Regex Verb = new(@"(τροποποιε[ίι]ται|τροποποιούνται|αντικαθίσταται|αντικαθίστανται|προστίθεται|προστίθενται|καταργε[ίι]ται|καταργούνται|διαμορφώνεται|επέρχονται|συμπληρώνεται|παρατείνεται|παρατείνονται)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    static readonly Regex ArticleHead = new(@"(?m)^[ \t#*]*Άρθρο\s+(\d+[Α-ΩA-Z]?)\s*[.:]?\s*$", RegexOptions.Compiled);
    static readonly Regex TargetArt = new(@"άρθρ(?:ο|ου|α|ων)\s+(\d+[Α-ΩA-Z]?)(?:[^.;]{0,140}?)$", RegexOptions.Compiled);
    static readonly Regex Amount = new(@"\d{1,3}(?:\.\d{3})+(?:,\d+)?\s*(?:€|ευρώ)|\d+(?:,\d+)?\s*(?:€|ευρώ)|\d+(?:,\d+)?\s*%|\(\d+(?:,\d+)?%\)", RegexOptions.Compiled);

    static string Act(string verb)
    {
        var v = verb.ToLowerInvariant();
        return v.StartsWith("αντικαθ") ? "Αντικατάσταση" : v.StartsWith("προστ") ? "Προσθήκη" : v.StartsWith("καταργ") ? "Κατάργηση" : v.StartsWith("παρατ") ? "Παράταση" : v.StartsWith("συμπλ") ? "Συμπλήρωση" : "Τροποποίηση";
    }

    /// Έναρξη ισχύος ενός άρθρου νόμου: (1) ρητή διάταξη «η ισχύς του άρθρου N … αρχίζει από …», (2) δική του διάταξη εφαρμογής («… έτους 2027 και εφεξής» ή «… από την 1η …»),
    /// (3) γενικός κανόνας «ο νόμος ισχύει από τη δημοσίευση». Δεν χρησιμοποιείται τυχαία φράση άλλου άρθρου (θα έδινε παραπλανητική ημερομηνία).
    public static string Effective(string text, string lawArticle, string body = "")
    {
        var m = Regex.Match(text, @"ισχύς\s+του\s+άρθρου\s+" + Regex.Escape(lawArticle) + @"\b[^.]{0,300}?(?:αρχίζει|ισχύει)\s+από\s+([^.;]{3,70})", RegexOptions.IgnoreCase);
        if (m.Success) return Regex.Replace(m.Groups[1].Value.Trim(), @"^(?:την|τη|το)\s+", "");
        if (body != "")
        {
            m = Regex.Match(body, @"(?:εφαρμόζονται?|ισχύουν?|ισχύει)[^.]{0,220}?(έτους\s+\d{4}\s+και\s+εφεξής|από\s+(?:την\s+)?\d{1,2}η\s+[Α-Ωα-ωάέήίόύώ.]+\s+\d{4}|από\s+την\s+έναρξη[^.;]{3,60})", RegexOptions.IgnoreCase);
            if (m.Success) return m.Groups[1].Value.Trim();
        }
        return Regex.IsMatch(text, @"ισχύει\s+από\s+τη\s+δημοσίευσή\s+του", RegexOptions.IgnoreCase) ? "από τη δημοσίευση του νόμου (εκτός αν ορίζεται διαφορετικά στο άρθρο έναρξης ισχύος)" : "";
    }

    public static List<LawFinding> Analyze(string text, IReadOnlyList<ArticleMapEntry>? map = null, JsonNode? rulesRoot = null)
    {
        rulesRoot ??= RulesRoot;
        map ??= Array.Empty<ArticleMapEntry>();
        var res = new List<LawFinding>(); if (string.IsNullOrWhiteSpace(text)) return res;
        var heads = ArticleHead.Matches(text).Cast<Match>().ToList();
        var blocks = new List<(string Art, string Title, string Body)>();
        if (heads.Count == 0) blocks.Add(("", "", text));
        else for (int i = 0; i < heads.Count; i++)
        {
            int s = heads[i].Index + heads[i].Length, e = i + 1 < heads.Count ? heads[i + 1].Index : text.Length;
            var body = text[s..e]; var title = body.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Length > 3) ?? "";
            blocks.Add((heads[i].Groups[1].Value, title, body));
        }
        foreach (var (art, title, body) in blocks)
        {
            if (body.Length > 60000) continue;   // πολύ μεγάλο τμήμα (π.χ. πίνακες) – δεν είναι διάταξη τροποποίησης
            foreach (var (code, re) in Codes)
            {
                foreach (Match cm in re.Matches(body))
                {
                    var before = body[Math.Max(0, cm.Index - 220)..cm.Index].Replace('\n', ' ');
                    var tm = TargetArt.Match(before); if (!tm.Success) continue;
                    var win = body[Math.Max(0, cm.Index - 400)..Math.Min(body.Length, cm.Index + 700)];
                    var vm = Verb.Match(win); if (!vm.Success) continue;
                    var target = tm.Groups[1].Value;
                    if (res.Any(r => r.Code == code && r.TargetArticle == target && r.LawArticle == art)) continue;
                    int num = int.TryParse(Regex.Match(target, @"^\d+").Value, out var n) ? n : 0;
                    var section = string.Join("; ", map.Where(x => x.Matches(code, num) || (!char.IsDigit(target[^1]) && x.Code == code && x.Articles.Equals(target, StringComparison.OrdinalIgnoreCase))).Select(x => x.Section).Distinct());
                    var excerpt = Regex.Replace(win, @"\s+", " ").Trim();
                    var amounts = Amount.Matches(body[Math.Max(0, cm.Index - 400)..Math.Min(body.Length, cm.Index + 1800)]).Select(a => a.Value.Trim()).Distinct().Take(8).ToList();
                    var changes = Substitutions(body[Math.Max(0, cm.Index - 400)..Math.Min(body.Length, cm.Index + 2500)], rulesRoot);
                    res.Add(new LawFinding(code, target, Act(vm.Value), section, art, title, excerpt.Length > 520 ? excerpt[..520] + "…" : excerpt, art == "" ? "" : Effective(text, art, body), amounts, changes));
                }
            }
        }
        return res;
    }


    // ---------- προτάσεις αλλαγής τιμών (ΔΕΝ εφαρμόζονται αυτόματα) ----------
    static JsonNode? _root; static bool _rootLoaded;
    /// rules.json (αρχείο χρήστη ή ενσωματωμένο) – για την αναζήτηση της παλιάς τιμής. Αντικαθίσταται στα τεστ.
    public static JsonNode? RulesRoot
    {
        get
        {
            if (_rootLoaded) return _root; _rootLoaded = true;
            try { var f = RulesRepository.ActivePath(); _root = JsonNode.Parse(File.ReadAllText(f, Encoding.UTF8)); } catch { _root = null; }
            return _root;
        }
        set { _root = value; _rootLoaded = true; }
    }

    static readonly Regex Subst = new(@"(?:οι\s+λέξεις|η\s+λέξη|η\s+φράση|οι\s+φράσεις|το\s+ποσό|τα\s+ποσά|οι\s+αριθμοί|το\s+ποσοστό)\s*[«""]([^»""]{1,240})[»""]\s*,?\s*αντικαθίστα(?:ν)?ται\s+(?:από|με|ως)\s+(?:τις\s+λέξεις|τη\s+λέξη|τη\s+φράση|τις\s+φράσεις|το\s+ποσό|τα\s+ποσά|το\s+ποσοστό)?\s*[«""]([^»""]{1,240})[»""]", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    static readonly Regex Num = new(@"\((\d{1,3}(?:\.\d{3})*(?:,\d+)?)\s*%?\)|(\d{1,3}(?:\.\d{3})+(?:,\d+)?|\d+(?:,\d+)?)\s*(?:€|ευρώ|%)", RegexOptions.Compiled);
    static decimal? FirstNumber(string t)
    {
        var m = Num.Match(t); if (!m.Success) return null;
        var g = (m.Groups[1].Success ? m.Groups[1] : m.Groups[2]).Value.Replace(".", "").Replace(',', '.');
        return decimal.TryParse(g, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;
    }

    /// Διατάξεις «οι λέξεις «Α» αντικαθίστανται από τις λέξεις «Β»» με αριθμητική τιμή: βρίσκει πού υπάρχει η παλιά τιμή στο rules.json.
    public static List<RuleChange> Substitutions(string block, JsonNode? root)
    {
        var res = new List<RuleChange>();
        foreach (Match m in Subst.Matches(block))
        {
            var o = FirstNumber(m.Groups[1].Value); var n = FirstNumber(m.Groups[2].Value); if (o == null || n == null || o == n) continue;
            var paths = root == null ? new List<string>() : FindNumber(root, (double)o.Value, 12);
            if (res.Any(r => r.OldValue == o && r.NewValue == n)) continue;
            res.Add(new RuleChange(m.Groups[1].Value.Trim(), m.Groups[2].Value.Trim(), o.Value, n.Value, paths));
        }
        return res;
    }

    static readonly HashSet<string> SkipKeys = new() { "changelog", "lawWatch", "sources", "version", "updatedAt" };
    /// Διαδρομές (π.χ. transactionTax.firstHome.eras[from=2010-04-23].homeSingle) των αριθμητικών τιμών που ισούνται με την τιμή. Οι περίοδοι (eras) φαίνονται με from/id.
    public static List<string> FindNumber(JsonNode root, double value, int limit)
    {
        var found = new List<string>();
        void Walk(JsonNode? n, string path)
        {
            if (found.Count >= limit || n == null) return;
            if (n is JsonObject o)
            {
                foreach (var (k, v) in o) { if (path == "" && SkipKeys.Contains(k)) continue; Walk(v, path == "" ? k : path + "." + k); if (found.Count >= limit) return; }
            }
            else if (n is JsonArray a)
            {
                for (int i = 0; i < a.Count; i++)
                {
                    var tag = a[i] is JsonObject eo ? (eo["id"]?.ToString() is { } id ? "id=" + id : eo["from"]?.ToString() is { } fr ? "from=" + fr : i.ToString()) : i.ToString();
                    Walk(a[i], path + "[" + tag + "]");
                }
            }
            else if (n is JsonValue jv && jv.TryGetValue<double>(out var d) && Math.Abs(d - value) < 1e-9) found.Add(path);
        }
        Walk(root, ""); return found;
    }

    /// Σύνοψη για την ειδοποίηση: ένα ΦΕΚ είναι «ΤΡΟΠΟΠΟΙΕΙ» όταν υπάρχουν ευρήματα, αλλιώς «απλή αναφορά».
    public static string Summarize(IReadOnlyList<LawFinding> f)
    {
        if (f.Count == 0) return "";
        return string.Join("\n", f.OrderByDescending(x => x.Mapped).Select(x => $"• {x.Action} άρθρου {x.TargetArticle} {x.Code}" + (x.LawArticle != "" ? $" (άρθρο {x.LawArticle}{(x.Title != "" ? ": " + (x.Title.Length > 90 ? x.Title[..90] + "…" : x.Title) : "")})" : "")
            + (x.Section != "" ? $" → επηρεάζει: {x.Section}" : " → χωρίς αντιστοίχιση σε κανόνες (ελέγξτε αν αφορά υπολογισμό)")
            + (x.Amounts.Count > 0 ? $" · ποσά/ποσοστά: {string.Join(", ", x.Amounts)}" : "") + (x.Effective != "" ? $" · ισχύς: {x.Effective}" : "")
            + (x.Changes is { Count: > 0 } ? Environment.NewLine + string.Join(Environment.NewLine, x.Changes.Select(ChangeText)) : "")));
    }

    static string ChangeText(RuleChange c) =>
        $"   ➜ ΠΡΟΤΑΣΗ ΑΛΛΑΓΗΣ: «{c.OldText}» → «{c.NewText}» ({c.OldValue:0.##} → {c.NewValue:0.##})" +
        (c.Paths.Count > 0 ? $" · η παλιά τιμή υπάρχει στο rules.json: {string.Join("; ", c.Paths.Take(4))}{(c.Paths.Count > 4 ? $" (+{c.Paths.Count - 4})" : "")} – ΠΡΟΣΟΧΗ: μην αλλάξετε την παλιά περίοδο, προσθέστε νέα περίοδο από την ημερομηνία ισχύος" : " · η τιμή δεν βρέθηκε στο rules.json");
}
