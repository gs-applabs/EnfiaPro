using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
namespace EnfiaPro.Services;

public class AppSettings
{
    public int DefaultYear { get; set; } = 2026;
    public string Theme { get; set; } = "Light";          // System | Light | Dark | Sepia | Midnight | Forest
    public double FontSize { get; set; } = 13;
    public string StartPage { get; set; } = "dash";       // props|enfia|inh|tx|rules
    public bool ConfirmDelete { get; set; } = true;
    public bool ShowWarnings { get; set; } = true;
    public int Decimals { get; set; } = 2;
    public bool AutoCheckUpdates { get; set; }
    public string ManifestUrl { get; set; } = "";
    public string AppUpdateSource { get; set; } = AppUpdateService.OfficialSource;         // manifest ενημέρωσης της ΙΔΙΑΣ της εφαρμογής: https://… ή κοινόχρηστος φάκελος/τοπικό αρχείο (κενό = ανενεργό)
    public bool AppUpdateAuto { get; set; } = true;                   // έλεγχος στην εκκίνηση (το πολύ μία φορά ανά 24 ώρες)· ισχύει μόνο αν έχει οριστεί πηγή
    public string AppUpdateSkipped { get; set; } = "";        // έκδοση που ο χρήστης επέλεξε «Παράλειψη»
    public DateTime AppUpdateLastCheckUtc { get; set; }       // τελευταίος ΕΠΙΤΥΧΗΣ έλεγχος
    public DateTime AppUpdateLastAttemptUtc { get; set; }     // τελευταία προσπάθεια (και αποτυχημένη)
    public string ZonesFolder { get; set; } = "";
    public string AdminFolder { get; set; } = "";
    public string CommercialCsv { get; set; } = "";
    public string OnlineZones { get; set; } = "Ask";          // τιμή ζώνης από τον χάρτη ΑΑΔΕ: Ask (ρώτα) | Always | Never
    public bool AutoCheckLaws { get; set; } = true;        // έλεγχος τροποποιήσεων νομοθεσίας κατά την εκκίνηση (το πολύ μία φορά ανά 24 ώρες)
    public string Accent { get; set; } = "Auto";         // Auto (από το θέμα) | Aegean | Emerald | Violet | Amber | Crimson
    public string Density { get; set; } = "Normal";      // Compact | Normal | Comfortable
    public bool SidebarCollapsed { get; set; }
    public bool ShowAllColumns { get; set; }                 // πίνακας ακινήτων: όλες οι στήλες Ε9 ή μόνο οι βασικές
    public bool MenuVisible { get; set; }                    // γραμμή μενού: κρυφή από προεπιλογή, εναλλαγή με Ctrl+M
    public double WinW { get; set; } public double WinH { get; set; } public double? WinL { get; set; } public double? WinT { get; set; } public bool WinMax { get; set; }
    public string CadastreFile { get; set; } = "";         // αρχείο γεωτεμαχίων Περιφέρειας του Κτηματολογίου (.zip/.shp) για αναζήτηση ανά ΚΑΕΚ
    public bool AutoSaveToFile { get; set; }               // αυτόματη αποθήκευση απευθείας στο αρχείο .enfia (αν έχει ήδη αποθηκευτεί)
    public bool AutoSave { get; set; } = true;             // αυτόματη αποθήκευση αντιγράφου ασφαλείας
    public List<string> RecentFiles { get; set; } = new();
    public void AddRecent(string path) { RecentFiles.RemoveAll(x => x.Equals(path, StringComparison.OrdinalIgnoreCase)); RecentFiles.Insert(0, path); if (RecentFiles.Count > 8) RecentFiles.RemoveRange(8, RecentFiles.Count - 8); }

    static readonly string File_ = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EnfiaPro", "settings.json");
    public static AppSettings Load()
    { try { return File.Exists(File_) ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(File_)) ?? new() : new(); } catch { return new(); } }
    public void Save()
    { Directory.CreateDirectory(Path.GetDirectoryName(File_)!); File.WriteAllText(File_, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true })); }

    public static string Version => Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";
    public static string Data(string sub) => Path.Combine(AppContext.BaseDirectory, "Data", sub);
    public string Zones => string.IsNullOrWhiteSpace(ZonesFolder) ? Data("zones") : ZonesFolder;
    public string Admin => string.IsNullOrWhiteSpace(AdminFolder) ? Data("admin") : AdminFolder;
    public string Commercial => string.IsNullOrWhiteSpace(CommercialCsv) ? Data("commercial_values.csv") : CommercialCsv;
}

public static class ThemeService
{
    /// Παλέτες έμφασης: [φωτεινό accent, σκούρο accent, πλαϊνό φωτεινό, πλαϊνό σκούρο, hover φωτεινό, hover σκούρο]
    public static readonly Dictionary<string, string[]> Accents = new()
    {
        ["Aegean"] = new[] { "#1F6F8B", "#2E8FB0", "#16324A", "#0B1A28", "#2A5170", "#16324A" },
        ["Emerald"] = new[] { "#1E7B5B", "#34A47C", "#14392E", "#0A1F19", "#24574A", "#14392E" },
        ["Violet"] = new[] { "#6B4FBB", "#8C72DB", "#2A2150", "#150F2E", "#3F3478", "#2A2150" },
        ["Amber"] = new[] { "#B36B00", "#E0902A", "#3D2A12", "#1F1509", "#5B4020", "#3D2A12" },
        ["Crimson"] = new[] { "#B3363F", "#E0575F", "#3A1A20", "#1F0D11", "#572A32", "#3A1A20" },
        ["Teal"] = new[] { "#0F7F7F", "#1F9A9A", "#12363A", "#0A1F22", "#1E5559", "#12363A" },
        ["Rose"] = new[] { "#C2185B", "#D6457F", "#3E1530", "#200B19", "#5C2547", "#3E1530" },
        ["Indigo"] = new[] { "#3F51B5", "#6577D6", "#1B2250", "#0E1229", "#2E3A78", "#1B2250" },
        ["Slate"] = new[] { "#546E7A", "#6F8793", "#26323A", "#12191D", "#3A4A54", "#26323A" },
        ["Olive"] = new[] { "#6B7F1F", "#7C9630", "#2B3312", "#161A09", "#434F1E", "#2B3312" },
        // παλέτες των θεμάτων Sepia / Midnight / Forest (δεν εμφανίζονται στη λίστα χρωμάτων έμφασης)
        ["Sepia"] = new[] { "#A0522D", "#A0522D", "#3B2A1A", "#3B2A1A", "#5A4128", "#5A4128" },
        ["Midnight"] = new[] { "#5B8CFF", "#5B8CFF", "#060912", "#060912", "#121A33", "#121A33" },
        ["Forest"] = new[] { "#2E9560", "#2E9560", "#0A100C", "#0A100C", "#17261D", "#17261D" }
    };
    /// Θέματα: [σκούρο;, φόντο, κάρτα, κείμενο, γραμμή, εναλλασσόμενη γραμμή, δευτερεύον κείμενο (περιγραφές)]
    public static readonly Dictionary<string, string[]> Themes = new()
    {
        ["Light"] = new[] { "0", "#F3F5F7", "#FFFFFF", "#1B2430", "#D5DCE3", "#F5F7F9", "#4A5666" },
        ["Dark"] = new[] { "1", "#14181D", "#1F262E", "#E8EDF2", "#34404D", "#222A33", "#B4BFCB" },
        ["Sepia"] = new[] { "0", "#F4ECD8", "#FBF6E9", "#3B2F1E", "#DCCFB0", "#F0E7CE", "#5C4D36" },
        ["Midnight"] = new[] { "1", "#0B0F1A", "#141B2D", "#DDE6FF", "#26304A", "#18203A", "#AEBBDD" },
        ["Forest"] = new[] { "1", "#101713", "#18231C", "#E3EFE6", "#2B3D31", "#1C2A21", "#B0C6B7" }
    };
    public static readonly Dictionary<string, string> ThemeNames = new() { ["System"] = "Σύστημα (ακολουθεί τα Windows)", ["Light"] = "Φωτεινό", ["Dark"] = "Σκούρο", ["Sepia"] = "Ζεστό χαρτί (sepia)", ["Midnight"] = "Μεσάνυχτα (βαθύ μπλε)", ["Forest"] = "Δάσος (σκούρο πράσινο)" };
    public static readonly Dictionary<string, string> AccentNames = new() { ["Aegean"] = "Αιγαίο (μπλε)", ["Emerald"] = "Σμαράγδι (πράσινο)", ["Violet"] = "Βιολετί", ["Amber"] = "Κεχριμπάρι (πορτοκαλί)", ["Crimson"] = "Κόκκινο" , ["Teal"] = "Τιρκουάζ", ["Rose"] = "Ρουμπίνι (ροζ)", ["Indigo"] = "Ίντιγκο (βαθύ μπλε)", ["Slate"] = "Σχιστόλιθος (γκριζομπλε)", ["Olive"] = "Ελιά (πράσινο λαδί)" };

    /// "Light" | "Dark" | "System" (ακολουθεί τα Windows)
    public static bool IsDark(string theme) => Themes.TryGetValue(theme ?? "", out var t) ? t[0] == "1" : SystemUsesDark();

    static bool SystemUsesDark()
    {
        try
        {
            using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return k?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch { return false; }
    }

    public static void Apply(AppSettings s)
    {
        bool d = IsDark(s.Theme); var r = Application.Current.Resources;
        var th = Themes.TryGetValue(s.Theme ?? "", out var tt) ? tt : Themes[d ? "Dark" : "Light"];
        void B(string k, string light, string dark) => r[k] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(d ? dark : light));
        B("BgBrush", th[1], th[1]); B("CardBrush", th[2], th[2]); B("FgBrush", th[3], th[3]);
        var key = (s.Accent == null || s.Accent == "Auto") ? (Accents.ContainsKey(s.Theme ?? "") ? s.Theme! : "Aegean") : s.Accent;
        var ac = Accents.TryGetValue(key, out var pal) ? pal : Accents["Aegean"];
        B("AccentBrush", ac[0], ac[1]); B("SideBrush", ac[2], ac[3]); B("SideFgBrush", "#E8F0F6", "#E8F0F6");
        B("LineBrush", th[4], th[4]); B("HoverBrush", ac[4], ac[5]); B("AltRowBrush", th[5], th[5]); B("MutedBrush", th[6], th[6]);
        var (rowH, pad) = (s.Density ?? "Normal") switch { "Compact" => (26.0, new Thickness(10, 3, 10, 3)), "Comfortable" => (40.0, new Thickness(16, 9, 16, 9)), _ => (32.0, new Thickness(12, 6, 12, 6)) };
        r["RowHeightValue"] = rowH; r["ButtonPad"] = pad;
        r["AppFontSize"] = s.FontSize;

        // Fluent θέμα .NET 10+: χρώματα/templates ΟΛΩΝ των controls + σκούρα γραμμή τίτλου
        var mode = s.Theme == "System" ? ThemeMode.System : d ? ThemeMode.Dark : ThemeMode.Light;
        Application.Current.ThemeMode = mode;
        foreach (Window w in Application.Current.Windows) w.ThemeMode = mode;
    }
}
