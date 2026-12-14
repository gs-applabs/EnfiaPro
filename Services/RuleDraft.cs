using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
namespace EnfiaPro.Services;

/// D4: από τις ειδοποιήσεις του ελέγχου νομοθεσίας φτιάχνει ΣΧΕΔΙΟ rules.json (αντίγραφο με αυξημένη έκδοση «-draft» και λίστα «pendingReview»
/// που δείχνει ποιες ενότητες κανόνων πρέπει να ελεγχθούν). ΔΕΝ αλλάζει τιμές και ΔΕΝ ενεργοποιείται αυτόματα: ο άνθρωπος συμπληρώνει τα νέα ποσά από το ΦΕΚ.
public static class RuleDraft
{
    static readonly (string Key, string Section)[] Map =
    {
        ("ενφια", "enfiaEras / baseTaxBuildings / ageCoefficients / supplementary"), ("φορολογίας περιουσίας", "enfiaEras / inheritanceTax / donation / transactionTax"),
        ("κληρονομ", "inheritanceTax"), ("δωρε", "donation"), ("γονικ", "donation"), ("μεταβίβασ", "transactionTax"), ("φμα", "transactionTax / inheritanceTax"),
        ("φπα", "vat"), ("πρόστιμ", "penalties"), ("τόκ", "penalties"), ("αντικειμενικ", "objectiveValues"), ("ζών", "objectiveValues / zoneTransition"),
        ("ε9", "e9Forms"), ("πυρόπληκτ", "enfiaEras (απαλλαγές)"), ("επικαρπ", "usufruct"), ("ασφάλισ", "insuranceDiscountPct")
    };
    public static List<string> SectionsFor(LawAlert a)
    {
        string t = (a.Title + " " + a.Detail).ToLowerInvariant();
        return Map.Where(m => t.Contains(m.Key)).Select(m => m.Section).Distinct().DefaultIfEmpty("(δεν αναγνωρίστηκε ενότητα – διαβάστε το κείμενο)").ToList();
    }

    /// Επιστρέφει το κείμενο του σχεδίου (JSON). rulesJson = το τρέχον rules.json.
    public static string Build(string rulesJson, IEnumerable<LawAlert> alerts, DateTime now)
    {
        var root = JsonNode.Parse(rulesJson)!.AsObject();
        string ver = root["version"]?.GetValue<string>() ?? "0";
        root["version"] = ver.Replace("-draft", "") + "-draft"; root["updatedAt"] = now.ToString("yyyy-MM-dd");
        var pending = new JsonArray();
        foreach (var a in alerts)
        {
            var o = new JsonObject { ["id"] = a.Id, ["source"] = a.Source, ["title"] = a.Title, ["detail"] = a.Detail, ["url"] = a.Url };
            var secs = new JsonArray(); foreach (var s in SectionsFor(a)) secs.Add(s); o["checkSections"] = secs; pending.Add(o);
        }
        root["pendingReview"] = pending;
        root["draftNote"] = "ΣΧΕΔΙΟ: οι τιμές είναι ίδιες με την έκδοση " + ver + ". Συμπληρώστε τις αλλαγές από τα ΦΕΚ της λίστας pendingReview, αφαιρέστε το «-draft» από την έκδοση και τα πεδία pendingReview/draftNote, και αντιγράψτε το αρχείο ως %APPDATA%/EnfiaPro/rules.json.";
        return root.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
    }

    public static string Save(IEnumerable<LawAlert> alerts, string? folder = null)
    {
        folder ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EnfiaPro", "drafts");
        var src = RulesRepository.ActivePath();
        return SaveSnapshot(File.ReadAllText(src, Encoding.UTF8), alerts, folder, DateTime.Now);
    }

    // An editorial draft is user work, not a disposable download. Publish each
    // completed snapshot atomically under a unique name and never replace a draft.
    internal static string SaveSnapshot(string rulesJson, IEnumerable<LawAlert> alerts, string folder, DateTime now)
    {
        var content = Build(rulesJson, alerts, now);
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, $"rules_draft_{now:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}.json");
        var temp = path + ".tmp";
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                using (var writer = new StreamWriter(stream, new UTF8Encoding(true), 1024, leaveOpen: true))
                    writer.Write(content);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temp, path, overwrite: false);
            return path;
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }
}
