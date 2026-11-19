using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

/// Υπενθυμίσεις προθεσμιών (3.0.2): τοπικά αρχεία σε προσωρινό φάκελο — ποτέ το πραγματικό %APPDATA%.
public class DeadlinesTests : IDisposable
{
    readonly string dir = Path.Combine(Path.GetTempPath(), "EnfiaProTests-dl-" + Guid.NewGuid().ToString("N"));
    public DeadlinesTests() { Directory.CreateDirectory(dir); DeadlineService.FileOverride = Path.Combine(dir, "reminders.json"); }
    public void Dispose() { DeadlineService.FileOverride = null; try { Directory.Delete(dir, true); } catch { } }
    static readonly DateTime Today = new(2027, 1, 20);

    [Fact] public void BuiltIn_E9Deadline_IsJan31OfNextYear_FromRules()
    {
        var b = DeadlineService.BuiltIn(T.Rules(), Today);
        Assert.Contains(b, r => r.Id == "e9-2026" && r.Date == new DateTime(2027, 1, 31));
        Assert.Contains(b, r => r.Id == "e9-2027" && r.Date == new DateTime(2028, 1, 31));
    }
    [Fact] public void Upcoming_WindowAndDone()
    {
        var all = DeadlineService.All(T.Rules(), Today);
        Assert.Single(DeadlineService.Upcoming(all, Today, 14), r => r.Id == "e9-2026");                 // 11 ημέρες πριν
        Assert.Empty(DeadlineService.Upcoming(all, new DateTime(2027, 3, 15), 14));                       // έληξε >30 ημέρες πριν
        DeadlineService.SetDone("e9-2026", true);
        Assert.Empty(DeadlineService.Upcoming(DeadlineService.All(T.Rules(), Today), Today, 14));
        DeadlineService.SetDone("e9-2026", false);
        Assert.NotEmpty(DeadlineService.Upcoming(DeadlineService.All(T.Rules(), Today), Today, 14));
    }
    [Fact] public void Custom_AddRemove_Persists_BuiltInCannotBeRemoved()
    {
        var r = DeadlineService.Add("Δήλωση ΦΜΑ", new DateTime(2027, 2, 10), "σημείωση");
        Assert.Contains(DeadlineService.All(T.Rules(), Today), x => x.Id == r.Id && x.Title == "Δήλωση ΦΜΑ" && x.Date == new DateTime(2027, 2, 10));
        DeadlineService.Remove("e9-2026"); Assert.Contains(DeadlineService.All(T.Rules(), Today), x => x.Id == "e9-2026");
        DeadlineService.Remove(r.Id); Assert.DoesNotContain(DeadlineService.All(T.Rules(), Today), x => x.Id == r.Id);
    }
    [Fact] public void StartupMessage_OncePerDay_NoneWhenNothingNear()
    {
        var m = DeadlineService.StartupMessage(T.Rules(), Today); Assert.NotNull(m); Assert.Contains("31/01/2027", m); Assert.Contains("11 ημ.", m);
        Assert.Null(DeadlineService.StartupMessage(T.Rules(), Today));                                    // μία φορά την ημέρα
        Assert.NotNull(DeadlineService.StartupMessage(T.Rules(), Today.AddDays(1)));                       // την επόμενη ξανά
        Assert.Null(DeadlineService.StartupMessage(T.Rules(), new DateTime(2027, 6, 1)));                 // τίποτα κοντά
    }
    [Fact] public void Instalments_Example_1200Euro_IssuedApril2027()
    {   // άρθρο 15 ΚΦΠ: έκδοση έως 15 του μήνα → 1η δόση τέλος του ίδιου μήνα· 12 δόσεις των 100 € έως τη λήξη (τελευταία εργάσιμη Φεβρουαρίου 2028)
        var a = DeadlineService.AddInstalments(1200m, new DateTime(2027, 4, 10), 2027);
        Assert.Equal(11, a.Count);                                                                          // Απρ 2027 … Φεβ 2028 = 11 μήνες
        Assert.Equal(new DateTime(2027, 4, 30), a[0].Date); Assert.Equal(new DateTime(2028, 2, 29), a[^1].Date);
        Assert.Empty(DeadlineService.AddInstalments(1m, new DateTime(2027, 4, 10), 2027));                 // ≤1 € δεν είναι απαιτητός
    }
    [Fact] public void Ics_IsValid_EscapesAndFolds_SkipsDone()
    {
        var items = new[] { new Reminder("u-1", "Τίτλος, με ; και \\ χαρακτήρες και πολύ μεγάλο όνομα ώστε να ξεπεράσει τα εβδομήντα πέντε byte της γραμμής", new DateTime(2027, 1, 31), "α\nβ", false), new Reminder("u-2", "Ολοκληρώθηκε", new DateTime(2027, 2, 1), "", false, true) };
        var ics = DeadlineService.ToIcs(items, new DateTime(2027, 1, 1, 10, 0, 0));
        Assert.StartsWith("BEGIN:VCALENDAR\r\n", ics); Assert.EndsWith("END:VCALENDAR\r\n", ics);
        Assert.Contains("DTSTART;VALUE=DATE:20270131", ics); Assert.Contains("DTEND;VALUE=DATE:20270201", ics); Assert.Contains("TRIGGER:-P7D", ics);
        Assert.DoesNotContain("Ολοκληρώθηκε", ics); Assert.Contains("\\n", ics); Assert.Contains("\\,", ics); Assert.Contains("\\;", ics);
        foreach (var line in ics.Split("\r\n")) Assert.True(System.Text.Encoding.UTF8.GetByteCount(line) <= 75, line);
        Assert.Equal(1, System.Text.RegularExpressions.Regex.Matches(ics, "BEGIN:VEVENT").Count);
    }
    [Fact] public void Window_Constructs_InThread()
    {
        Exception? ex = null; var t = new Thread(() => { try { new EnfiaPro.DeadlinesWindow(T.Rules()); } catch (Exception e) { ex = e; } }); t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join();
        Assert.True(ex == null, ex?.ToString());
    }
}
