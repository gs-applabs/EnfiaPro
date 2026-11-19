using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
namespace EnfiaPro.Services;

/// Υπενθύμιση προθεσμίας. Builtin = προκύπτει από το rules.json (δεν αποθηκεύεται)· αλλιώς ορίζεται από τον χρήστη.
public record Reminder(string Id, string Title, DateTime Date, string Note, bool Builtin, bool Done = false);

/// Υπενθυμίσεις προθεσμιών: τοπικά, χωρίς δίκτυο ή λογαριασμούς. Οι ενσωματωμένες προθεσμίες (Ε9) διαβάζονται από τους κανόνες·
/// ό,τι άλλο (ΦΜΑ, κληρονομιά, δόσεις ΕΝΦΙΑ) το προσθέτει ο χρήστης — η εφαρμογή ΔΕΝ μαντεύει προθεσμίες που δεν υπάρχουν στα επαληθευμένα δεδομένα.
public static class DeadlineService
{
    public static string? FileOverride;   // τεστ: ποτέ το πραγματικό %APPDATA%
    static string FilePath => FileOverride ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EnfiaPro", "reminders.json");
    public sealed class Store { public List<StoredReminder> Items { get; set; } = new(); public string LastShown { get; set; } = ""; }
    public sealed class StoredReminder { public string Id { get; set; } = ""; public string Title { get; set; } = ""; public string Date { get; set; } = ""; public string Note { get; set; } = ""; public bool Done { get; set; } }

    public static Store Load()
    { try { return File.Exists(FilePath) ? JsonSerializer.Deserialize<Store>(File.ReadAllText(FilePath)) ?? new() : new(); } catch { return new(); } }
    public static void Save(Store s)
    {   // ατομική εγγραφή (.tmp + αντικατάσταση)
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        var tmp = FilePath + ".tmp"; File.WriteAllText(tmp, JsonSerializer.Serialize(s, new JsonSerializerOptions { WriteIndented = true })); File.Move(tmp, FilePath, true);
    }

    /// Ε9: προθεσμία (ημέρα/μήνας από τους κανόνες) του επόμενου έτους από τη μεταβολή· για μεταβολές των ετών today.Year-1 και today.Year.
    public static List<Reminder> BuiltIn(Rules r, DateTime today)
    {
        var res = new List<Reminder>();
        for (int y = today.Year - 1; y <= today.Year; y++)
        {
            var d = new DateTime(y + 1, r.Penalties.E9DeadlineMonth, r.Penalties.E9DeadlineDay);
            res.Add(new Reminder($"e9-{y}", $"Προθεσμία δήλωσης Ε9 για μεταβολές του {y}", d,
                "Εκπρόθεσμη υποβολή: πρόστιμο 100 € (ΚΦΔ ν.5104/2024 άρθρο 53) — βλ. Βάση κανόνων → ποινές Ε9. Η προθεσμία διαβάζεται από τους κανόνες· επαληθεύστε στο myAADE.", true));
        }
        return res;
    }

    public static List<Reminder> All(Rules r, DateTime today)
    {
        var st = Load();
        var l = BuiltIn(r, today);
        foreach (var c in st.Items)
            if (DateTime.TryParseExact(c.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) l.Add(new Reminder(c.Id, c.Title, d, c.Note, false, c.Done));
        // οι ενσωματωμένες που έχουν σημειωθεί ως ολοκληρωμένες (Id στη λίστα Items με Done)
        return l.Select(x => x.Builtin && st.Items.Any(i => i.Id == x.Id && i.Done) ? x with { Done = true } : x).OrderBy(x => x.Date).ToList();
    }

    public static Reminder Add(string title, DateTime date, string note = "")
    {
        var st = Load(); var id = "u-" + Guid.NewGuid().ToString("N")[..10];
        st.Items.Add(new StoredReminder { Id = id, Title = title.Trim(), Date = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Note = note.Trim() }); Save(st);
        return new Reminder(id, title.Trim(), date.Date, note.Trim(), false);
    }
    public static void Remove(string id) { var st = Load(); st.Items.RemoveAll(i => i.Id == id && !id.StartsWith("e9-")); Save(st); }
    public static void SetDone(string id, bool done)
    {
        var st = Load(); var i = st.Items.FirstOrDefault(x => x.Id == id);
        if (i == null) { if (!id.StartsWith("e9-")) return; i = new StoredReminder { Id = id, Title = "", Date = "" }; st.Items.Add(i); }
        i.Done = done; Save(st);
    }

    /// Δόσεις ΕΝΦΙΑ (άρθρο 15 ΚΦΠ, EnfiaInstalments) ως υπενθυμίσεις, με ημερομηνία έκδοσης και φόρο που δίνει ο χρήστης.
    public static List<Reminder> AddInstalments(decimal tax, DateTime issue, int year)
        => EnfiaInstalments.Schedule(tax, issue).Select(i => Add($"ΕΝΦΙΑ {year}: δόση {i.No} — {i.Amount:N2} €", i.Due, "Ημερομηνία από τον κανόνα του άρθρου 15 ΚΦΠ (τελευταία εργάσιμη του μήνα, χωρίς αργίες)· επαληθεύστε στην πράξη προσδιορισμού.")).ToList();

    /// Ό,τι λήγει από σήμερα έως σήμερα+days (και ό,τι έληξε χωρίς να σημειωθεί, έως 30 ημέρες πίσω).
    public static List<Reminder> Upcoming(IEnumerable<Reminder> all, DateTime today, int days = 14)
        => all.Where(x => !x.Done && x.Date.Date >= today.Date.AddDays(-30) && x.Date.Date <= today.Date.AddDays(days)).OrderBy(x => x.Date).ToList();

    /// Μήνυμα στην εκκίνηση — το πολύ μία φορά ανά ημέρα· null αν δεν υπάρχει τίποτα ή έχει ήδη εμφανιστεί σήμερα.
    public static string? StartupMessage(Rules r, DateTime today, int days = 14)
    {
        var st = Load(); var key = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (st.LastShown == key) return null;
        var up = Upcoming(All(r, today), today, days); if (up.Count == 0) return null;
        st.LastShown = key; Save(st);
        return string.Join(Environment.NewLine, up.Select(x => $"• {x.Date:dd/MM/yyyy} — {x.Title}{(x.Date.Date < today.Date ? " (έχει λήξει)" : (x.Date.Date - today.Date).Days == 0 ? " (ΣΗΜΕΡΑ)" : $" (σε {(x.Date.Date - today.Date).Days} ημ.)")}"));
    }

    // ---------------- .ics (προαιρετική εξαγωγή) ----------------
    static string Esc(string s) => s.Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,").Replace("\r\n", "\\n").Replace("\n", "\\n");
    static string Fold(string line)
    {   // RFC 5545: γραμμές ≤75 octets, συνέχεια με CRLF + κενό (κόψιμο σε όρια χαρακτήρων)
        var bytes = Encoding.UTF8; if (bytes.GetByteCount(line) <= 75) return line;
        var sb = new StringBuilder(); var cur = new StringBuilder(); int n = 0;
        foreach (var ch in line.EnumerateRunes())
        {
            var s = ch.ToString(); int b = bytes.GetByteCount(s);
            if (n + b > (sb.Length == 0 ? 75 : 74)) { sb.Append(cur).Append("\r\n "); cur.Clear(); n = 0; }
            cur.Append(s); n += b;
        }
        return sb.Append(cur).ToString();
    }
    public static string ToIcs(IEnumerable<Reminder> items, DateTime now)
    {
        var sb = new StringBuilder(); void L(string s) => sb.Append(Fold(s)).Append("\r\n");
        L("BEGIN:VCALENDAR"); L("VERSION:2.0"); L("PRODID:-//EnfiaPro//Deadlines//EL"); L("CALSCALE:GREGORIAN");
        foreach (var r in items.Where(x => !x.Done))
        {
            L("BEGIN:VEVENT"); L($"UID:{r.Id}-{r.Date:yyyyMMdd}@enfiapro.local"); L($"DTSTAMP:{now.ToUniversalTime():yyyyMMdd'T'HHmmss'Z'}");
            L($"DTSTART;VALUE=DATE:{r.Date:yyyyMMdd}"); L($"DTEND;VALUE=DATE:{r.Date.AddDays(1):yyyyMMdd}");
            L("SUMMARY:" + Esc(r.Title)); if (r.Note != "") L("DESCRIPTION:" + Esc(r.Note));
            L("BEGIN:VALARM"); L("ACTION:DISPLAY"); L("DESCRIPTION:" + Esc(r.Title)); L("TRIGGER:-P7D"); L("END:VALARM");
            L("END:VEVENT");
        }
        L("END:VCALENDAR"); return sb.ToString();
    }
}
