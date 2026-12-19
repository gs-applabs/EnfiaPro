using System.Collections.ObjectModel;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using EnfiaPro.Models;
using EnfiaPro.Services;
using Microsoft.Win32;
namespace EnfiaPro;

public partial class MainWindow : Window
{
    readonly ObservableCollection<PropertyItem> props = new();
    AppSettings cfg = AppSettings.Load();
    Rules rules = RulesRepository.Load();
    CommercialValueService cv = null!; ZoneService zones = null!; AdminService admin = null!;
    int Year => int.TryParse(YearBox.Text, out var y) ? y : cfg.DefaultYear;

    public MainWindow()
    {
        InitializeComponent(); Grid.ItemsSource = props; BuildServices(); InitProject();
        if (cfg.WinW > 300 && cfg.WinH > 300 && cfg.WinL.HasValue && cfg.WinT.HasValue
            && cfg.WinL!.Value < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 100 && cfg.WinT!.Value < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 100 && cfg.WinL.Value > SystemParameters.VirtualScreenLeft - cfg.WinW + 100 && cfg.WinT.Value >= SystemParameters.VirtualScreenTop - 10)
        { WindowStartupLocation = WindowStartupLocation.Manual; Left = cfg.WinL.Value; Top = cfg.WinT.Value; Width = cfg.WinW; Height = cfg.WinH; }
        if (cfg.WinMax) WindowState = WindowState.Maximized;
        TxtVersion.Text = "v" + AppSettings.Version; UpdateTitle();
        YearBox.Text = cfg.DefaultYear.ToString(); RefreshRules(); UpdateThemeButton();
        Loaded += async (_, _) =>
        {
            Ui.NameControls(this); object? named = null; LayoutUpdated += (_, _) => { if (!ReferenceEquals(named, Host.Content)) { named = Host.Content; Dispatcher.BeginInvoke(() => Ui.NameControls(Host), System.Windows.Threading.DispatcherPriority.Loaded); } };
            InitShell(); InitForm(); ApplyColumnPreset(); StartTotals(); MainMenu.Visibility = cfg.MenuVisible ? Visibility.Visible : Visibility.Collapsed; Navigate(cfg.StartPage); UpdateTitle(); OfferRecovery();
            if (!cfg.MenuVisible) Status.Text = "Συμβουλή: Ctrl+M εμφανίζει τη γραμμή μενού · Ctrl+K ανοίγει την αναζήτηση εντολών.";
            var cmd = Environment.GetCommandLineArgs(); int ai = Array.IndexOf(cmd, "--ai-import");
            if (ai >= 0 && ai + 1 < cmd.Length) OpenAiUpdate(cmd[ai + 1]);
            UpdateUi.ReportLastOutcome(); ShowDeadlineReminder();
            _ = StartupAppUpdateAsync();   // ενημέρωση της ίδιας της εφαρμογής: ασύγχρονα, μετά από λίγα δευτερόλεπτα, χωρίς να καθυστερεί την εκκίνηση
            if (cfg.AutoCheckUpdates && !string.IsNullOrWhiteSpace(cfg.ManifestUrl)) await CheckUpdate();
            if (cfg.AutoCheckLaws && (DateTime.Now - LawWatchService.LoadState().LastRun).TotalHours >= 24) await RunLawCheck(silent: true);
        };
    }

    async Task StartupAppUpdateAsync()
    {
        try { if (!cfg.AppUpdateAuto || string.IsNullOrWhiteSpace(cfg.AppUpdateSource)) return; await Task.Delay(5000); await AppUpdate(false); } catch { }
    }
    Task AppUpdate(bool manual) => UpdateUi.CheckAsync(this, cfg, manual, PrepareForUpdateExit, () => Application.Current.Shutdown(), null, t => Status.Text = t);
    internal bool PrepareForUpdateExit() { if (!ConfirmDiscard()) return false; dirty = false; return true; }
    void Deadlines_Click(object s, RoutedEventArgs e) => new DeadlinesWindow(rules) { Owner = this }.ShowDialog();
    void ShowDeadlineReminder()
    {   // τοπική υπενθύμιση στην εκκίνηση: το πολύ μία φορά ανά ημέρα, μόνο αν υπάρχει προθεσμία έως 14 ημέρες
        try { var m = DeadlineService.StartupMessage(rules, DateTime.Today); if (m != null) Dlg.Show("Προθεσμίες που πλησιάζουν:" + Environment.NewLine + Environment.NewLine + m + Environment.NewLine + Environment.NewLine + "(Μενού Βοήθεια → Προθεσμίες και υπενθυμίσεις)", "Υπενθύμιση προθεσμιών", MessageBoxButton.OK, MessageBoxImage.Information); } catch { }
    }
    async void AppUpdate_Click(object s, RoutedEventArgs e) => await AppUpdate(true);

    /// Το Items.Refresh() ρίχνει εξαίρεση όσο κάποιο κελί του πίνακα είναι σε επεξεργασία· πρώτα κλείνει η επεξεργασία.
    void RefreshGrid() { Grid.CommitEdit(DataGridEditingUnit.Row, true); Grid.Items.Refresh(); }
    void BuildServices() { cv = new(cfg.Commercial); zones = new(cfg.Zones); admin = new(cfg.Admin); }

    // ---------- Πλοήγηση ----------
    void Nav_Checked(object s, RoutedEventArgs e) { if (IsLoaded && s is RadioButton r) Show((string)r.Tag); }

    /// Πλοήγηση από την αρχική σελίδα («props:new» προσθέτει και νέο ακίνητο).
    void GoTo(string page)
    {
        if (page.StartsWith("cmd:"))
        {
            switch (page[4..])
            {
                case "e9excel": E9_Click(this, new RoutedEventArgs()); break;
                case "e9print": E9Print_Click(this, new RoutedEventArgs()); break;
                case "palette": Palette_Click(this, null); break;
                case "report": Report_Click(this, null); break;
            }
            return;
        }
        bool add = page == "props:new"; if (add) page = "props";
        Navigate(page); if (add) Add_Click(this, null!);
    }
    async Task RunLawCheckThenRefresh() { await RunLawCheck(silent: false); UpdateBadge(); Navigate("dash"); Show("dash"); }

    void Navigate(string page)
    {
        // τα κουμπιά του πλευρικού μενού είναι ήδη καταγεγραμμένα (navFull)· η διάσχιση ολόκληρου του δέντρου σε κάθε πλοήγηση ήταν περιττή
        var rb = navFull.Keys.FirstOrDefault(x => (x.Tag as string) == page)
                 ?? (navFull.Count == 0 ? LogicalTreeHelperAll<RadioButton>(this).FirstOrDefault(x => (x.Tag as string) == page) : null);
        if (rb != null) { rb.IsChecked = true; return; }
        Show(page);
    }
    static IEnumerable<T> LogicalTreeHelperAll<T>(DependencyObject o) where T : DependencyObject
    {
        foreach (var c in LogicalTreeHelper.GetChildren(o).OfType<DependencyObject>())
        { if (c is T t) yield return t; foreach (var d in LogicalTreeHelperAll<T>(c)) yield return d; }
    }

    void Show(string page)
    {
        try { ShowCore(page); }
        catch (Exception ex)
        {   // σφάλμα στη δημιουργία σελίδας: εμφανίζεται μήνυμα αντί για κενή σελίδα
            Host.Content = new TextBlock { Text = "Δεν ήταν δυνατή η εμφάνιση της σελίδας: " + ex.Message + Environment.NewLine + Environment.NewLine + "Παρακαλώ αναφέρετε το σφάλμα (Πληροφορίες → έκδοση " + AppSettings.Version + ").", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(16) };
            Host.Visibility = Visibility.Visible; Status.Text = "Σφάλμα σελίδας: " + ex.Message;
        }
    }
    void ShowCore(string page)
    {
        PageProps.Visibility = PageEnfia.Visibility = Host.Visibility = PageRules.Visibility = Visibility.Collapsed;
        switch (page)
        {
            case "dash": PageTitle.Text = "Αρχική";
                Host.Content = new DashboardView(props, rules, Year, ReadHousehold(), e9Years, currentPath, GoTo, () => E9Check_Click(this, null!), () => _ = RunLawCheckThenRefresh(),
                    cfg.RecentFiles.Where(System.IO.File.Exists).ToList(), path => { if (ConfirmDiscard()) OpenFile(path); });
                Host.Visibility = Visibility.Visible; break;
            case "e9y": PageTitle.Text = "Δηλώσεις Ε9 ανά έτος";
                Host.Content = new E9YearsView(e9Years, () => props, SetWorking, ReadE9Header, () => OwnerBox.Text.Trim(), () => AfmBox.Text.Trim(), MarkDirty, t => Status.Text = t, rules);
                Host.Visibility = Visibility.Visible; break;
            case "enfia": PageTitle.Text = "Υπολογισμός ΕΝΦΙΑ"; PageEnfia.Visibility = Visibility.Visible; if (props.Count > 0) Calc_Click(this, new RoutedEventArgs());
                else Output.Text = "Δεν υπάρχουν ακίνητα.\n\n• Πατήστε «＋ Ακίνητο» στη σελίδα Ακίνητα (Ε9) για χειροκίνητη καταχώριση,\n• ή σύρετε εδώ ένα αρχείο .enfia / τοπογραφικό (.csv/.txt),\n• ή εισαγάγετε δήλωση Ε9 από Excel (σελίδα «Ε9 ανά έτος»).\n\nΟ ΕΝΦΙΑ υπολογίζεται αυτόματα μόλις υπάρχουν ακίνητα. Ctrl+K: αναζήτηση οποιασδήποτε εντολής."; break;
            case "inh": PageTitle.Text = "Φόρος αποδοχής κληρονομιάς"; Host.Content = new InheritanceView(rules, props) { AddToFolder = items => { PushUndo(); foreach (var it in items) props.Add(it); MarkDirty(); Status.Text = $"Προστέθηκαν {items.Count()} ακίνητα κληρονόμου."; } }; Host.Visibility = Visibility.Visible; break;
            case "don": PageTitle.Text = "Φόρος δωρεάς / γονικής παροχής"; Host.Content = new DonationView(rules); Host.Visibility = Visibility.Visible; break;
            case "tx": PageTitle.Text = "Φόρος μεταβίβασης / πλειστηριασμός";
                Host.Content = new TransactionView(rules, (Grid.SelectedItem as PropertyItem)?.ObjectiveValue ?? 0); Host.Visibility = Visibility.Visible; break;
            case "rules": PageTitle.Text = "Βάση κανόνων"; RefreshRules(); PageRules.Visibility = Visibility.Visible; break;
            default: PageTitle.Text = "Ακίνητα (Ε9)"; PageProps.Visibility = Visibility.Visible; break;
        }
    }

    void UpdateThemeButton()
    {
        BtnTheme.Content = ThemeService.IsDark(cfg.Theme) ? "☀   Φωτεινό θέμα" : "🌙   Σκούρο θέμα";
        BtnTheme.ToolTip = "Εναλλαγή φωτεινού / σκούρου θέματος (δεξί κλικ: όλα τα θέματα· χρώμα έμφασης: Ρυθμίσεις → Εμφάνιση)";
        BtnTheme.Tag = null;      // το ApplyCollapse ξαναδιαβάζει το κείμενο
        if (collapsed) ApplyCollapse();
    }

    /// Κλικ: εναλλαγή φωτεινό ↔ σκούρο (ένα φωτεινό θέμα γίνεται Σκούρο, ένα σκούρο γίνεται Φωτεινό).
    void Theme_Click(object s, RoutedEventArgs e)
    {
        cfg.Theme = ThemeService.IsDark(cfg.Theme) ? "Light" : "Dark";
        cfg.Save(); ThemeService.Apply(cfg); UpdateThemeButton();
        Status.Text = cfg.Theme == "Dark" ? "Σκούρο θέμα." : "Φωτεινό θέμα.";
    }

    /// Δεξί κλικ: λίστα με όλα τα θέματα (εφαρμόζεται και αποθηκεύεται αμέσως).
    void Theme_RightClick(object s, System.Windows.Input.MouseButtonEventArgs e)
    {
        var m = new ContextMenu { PlacementTarget = BtnTheme, Placement = System.Windows.Controls.Primitives.PlacementMode.Right };
        foreach (var kv in ThemeService.ThemeNames)
        {
            var key = kv.Key; var mi = new MenuItem { Header = kv.Value, IsCheckable = true, IsChecked = key == cfg.Theme };
            mi.Click += (_, _) => { cfg.Theme = key; cfg.Save(); ThemeService.Apply(cfg); UpdateThemeButton(); Status.Text = "Θέμα: " + kv.Value + "."; };
            m.Items.Add(mi);
        }
        m.IsOpen = true; e.Handled = true;
    }

    void Settings_Click(object s, RoutedEventArgs e)
    {
        var w = new SettingsWindow(cfg) { Owner = this };
        if (w.ShowDialog() == true)
        { cfg = AppSettings.Load(); ThemeService.Apply(cfg); UpdateThemeButton(); BuildServices(); MainMenu.Visibility = cfg.MenuVisible ? Visibility.Visible : Visibility.Collapsed; YearBox.Text = cfg.DefaultYear.ToString(); Status.Text = "Οι ρυθμίσεις αποθηκεύτηκαν."; }
    }
    void About_Click(object s, RoutedEventArgs e) => new AboutWindow(rules) { Owner = this }.ShowDialog();

    // ---------- Ακίνητα ----------
    /// Φόρμα καταχώρισης δεξιά από το πλέγμα· δένεται στο επιλεγμένο ακίνητο.
    void InitForm()
    {
        var f = new PropertyForm(Choices, rules); FormHost.Content = f;
        f.SetBinding(DataContextProperty, new System.Windows.Data.Binding("SelectedItem") { Source = Grid });
    }
    void ToggleForm_Click(object s, RoutedEventArgs e)
    {
        bool show = FormBorder.Visibility != Visibility.Visible;
        FormBorder.Visibility = show ? Visibility.Visible : Visibility.Collapsed; FormCol.Width = show ? new GridLength(340) : new GridLength(0);
    }

    void Add_Click(object s, RoutedEventArgs e)
    {
        if (SearchBox != null && SearchBox.Text != "") SearchBox.Text = "";
        PushUndo(); var p = new PropertyItem { Description = "Νέο ακίνητο" }; props.Add(p); Grid.SelectedItem = p;
        // γρήγορη καταχώριση: η νέα γραμμή φαίνεται, επιλέγεται και ανοίγει σε επεξεργασία το πρώτο κελί (πληκτρολόγηση αμέσως)
        Dispatcher.BeginInvoke(new Action(() => { Grid.ScrollIntoView(p); Grid.Focus(); Grid.CurrentCell = new DataGridCellInfo(p, Grid.Columns[0]); Grid.BeginEdit(); }), System.Windows.Threading.DispatcherPriority.Loaded);
    }

    void Remove_Click(object s, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is not PropertyItem p) { Status.Text = "Επιλέξτε ακίνητο."; return; }
        if (cfg.ConfirmDelete && Dlg.Show($"Διαγραφή «{p.Description}»;", "Επιβεβαίωση", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        PushUndo(); props.Remove(p);
    }

    /// Επιστρέφει το επιλεγμένο ακίνητο· αν δεν υπάρχει καμία επιλογή, επιλέγει το μοναδικό/πρώτο ή (αν η λίστα είναι κενή) δημιουργεί νέο.
    PropertyItem EnsureSelected(string newName)
    {
        if (Grid.SelectedItem is PropertyItem p) return p;
        if (props.Count > 0) { Grid.SelectedItem = props[0]; return props[0]; }
        var n = new PropertyItem { Description = newName, Kind = PropKind.Land, OwnershipPct = 100 };
        props.Add(n); Grid.SelectedItem = n; return n;
    }
    bool NeedProp(out PropertyItem p)
    {
        p = (Grid.SelectedItem as PropertyItem)!;
        if (p != null) return true;
        if (props.Count == 1) { p = props[0]; Grid.SelectedItem = p; return true; }
        Dlg.Show("Επιλέξτε πρώτα ένα ακίνητο από τον πίνακα (κλικ σε μια γραμμή) και ξαναδοκιμάστε.", "ΕΝΦΙΑ Pro", MessageBoxButton.OK, MessageBoxImage.Information);
        return false;
    }

    void Topo_Click(object s, RoutedEventArgs e)
    {
        Navigate("props");
        var d = new OpenFileDialog { Filter = "Τοπογραφικό (*.csv;*.txt;*.dxf;*.geojson;*.kml)|*.csv;*.txt;*.dxf;*.geojson;*.json;*.kml|Όλα τα αρχεία (*.*)|*.*" }; if (d.ShowDialog() != true) return;
        var p = EnsureSelected(System.IO.Path.GetFileNameWithoutExtension(d.FileName));
        PushUndo(); LoadTopo(p, d.FileName);
    }

    /// Μετά την εισαγωγή τοπογραφικού: συντεταγμένες κέντρου → τιμή ζώνης → διοικητική υπαγωγή → εκτίμηση αξίας → ενδεικτικός ΕΝΦΙΑ. Ό,τι λείπει από τις βάσεις αναφέρεται καθαρά.
    /// Δεν βρέθηκε ζώνη: ζητά από τον χρήστη την τιμή ζώνης (από το valuemaps.gov.gr ή το πιστοποιητικό ΑΑΔΕ) και την αποθηκεύει τοπικά για την επόμενη φορά (offline).
    void AskZoneAndCache(PropertyItem p, List<string> lines, List<string> missing)
    {
        var txt = PromptWindow.Ask(this, "Τιμή ζώνης", "Δεν υπάρχει αποθηκευμένη ζώνη για αυτό το σημείο. Δώστε την τιμή ζώνης (€/τ.μ.) από το valuemaps.gov.gr ή το πιστοποιητικό αντικειμενικής αξίας· θα αποθηκευτεί τοπικά μόνο αν υπάρχει πραγματικό περίγραμμα τοπογραφικού (όχι επίσημο όριο ζώνης).", "");
        if (txt != null && GreekNumber.TryParse(txt, out var typed) && typed > 0)
        {
            var price = (double)typed;
            p.ZonePrice = price; if (p.Kind == PropKind.Land && p.UnitValue <= 0) p.UnitValue = price;
            try
            {
                if (p.TopoVertices.Count >= 3)
                {
                    ZoneService.SaveLocalZone(p.TopoVertices, price, p.Unit ?? "");
                    lines.Add($"Τιμή ζώνης {price:N0} €/τ.μ. (από εσάς) – αποθηκεύτηκε το περίγραμμα ακινήτου, όχι επίσημο όριο ζώνης.");
                }
                else lines.Add($"Τιμή ζώνης {price:N0} €/τ.μ. (από εσάς) – δεν δημιουργήθηκε τεχνητό όριο για την cache.");
            }
            catch (Exception ex) { lines.Add($"Τιμή ζώνης {price:N0} €/τ.μ. (από εσάς) – δεν αποθηκεύτηκε τοπικά: {ex.Message}"); }
        }
        else missing.Add("Δεν δόθηκε τιμή ζώνης· η εκτίμηση αξίας δεν ολοκληρώθηκε.");
    }

    void AutoEstimate(PropertyItem p, int vertices, double area, double perimeter)
    {
        var lines = new List<string> { $"Τοπογραφικό: {vertices} κορυφές, εμβαδόν {area:N2} τ.μ., περίμετρος {perimeter:N2} μ." };
        var missing = new List<string>();
        p.CoordX = p.TopoVertices.Average(v => v.X); p.CoordY = p.TopoVertices.Average(v => v.Y);
        lines.Add($"Κέντρο (ΕΓΣΑ87): Χ {p.CoordX:N1}, Υ {p.CoordY:N1}");
        if (admin.Loaded)
        {
            try { var (c, w) = admin.ResolvePolygon(p.TopoVertices); p.Region = c.GetValueOrDefault("REGION", p.Region); p.Unit = c.GetValueOrDefault("COUNTY", p.Unit); p.Municipality = c.GetValueOrDefault("MUNICIPALITY", p.Municipality); p.Community = c.GetValueOrDefault("COMMUNITY", p.Community);
                lines.Add($"Περιοχή: {p.Region} / {p.Unit} / {p.Municipality} / {p.Community}" + (w.Count > 0 ? " ⚠ " + string.Join("; ", w) : "")); }
            catch (Exception ex) { missing.Add("Διοικητική υπαγωγή: " + ex.Message); }
        }
        else missing.Add("Δεν υπάρχουν όρια διοικητικών υποδιαιρέσεων (φάκελος Data\\admin) – η περιοχή δεν συμπληρώθηκε.");
        if (zones.Files.Any())
        {
            try
            {
                var h = zones.LookupEgsa87(p.CoordX, p.CoordY, string.IsNullOrWhiteSpace(ZoneHint.Text) ? p.Unit : ZoneHint.Text);
                if (h != null && !ConfirmLocalZone(h)) h = null;
                if (h != null) { p.ZonePrice = h.Price; if (p.Kind == PropKind.Land && p.UnitValue <= 0) p.UnitValue = h.Price; lines.Add($"Τιμή ζώνης: {h.Price:N0} €/τ.μ. ({h.Unit}) {h.Note}" + (h.OutOfZoneFallback ? " ⚠ εκτός ζώνης" : "")); }
                else if (!TryOnlineZone(p, lines)) AskZoneAndCache(p, lines, missing);
            }
            catch (Exception ex) { missing.Add("Τιμή ζώνης: " + ex.Message); }
        }
        else if (!TryOnlineZone(p, lines)) AskZoneAndCache(p, lines, missing);
        if (p.Kind == PropKind.Land) { try { cv.Estimate(p, Year); } catch { } }
        if (p.ObjectiveValue <= 0 && p.ZonePrice > 0 && area > 0)
        { p.ObjectiveValue = Math.Round(area * p.ZonePrice, 2); lines.Add($"Εκτιμώμενη αντικειμενική αξία: {p.ObjectiveValue:N2} € (εμβαδόν × τιμή ζώνης – προσεγγιστικά, χωρίς συντελεστές· για ακριβή αξία χρησιμοποιήστε «Αξία κατοικίας» ή το πιστοποιητικό ΑΑΔΕ)"); }
        else if (p.ObjectiveValue > 0) lines.Add($"Αντικειμενική αξία: {p.ObjectiveValue:N2} €");
        try
        {
            var r = new EnfiaCalculator(rules).Calculate(props, Year, ReadHousehold());
            lines.Add($"ΕΝΦΙΑ {Year} για όλα τα ακίνητα (ενδεικτικά): {r.Final:N2} €  (κύριος {r.MainTax:N2} €, πρόσθετος/συμπλ. {r.AdditionalTax:N2} €)");
        }
        catch (Exception ex) { missing.Add("ΕΝΦΙΑ: " + ex.Message); }
        lines.Add("ΚΑΕΚ: δεν υπάρχει δημόσιο API ακινήτου από ΚΑΕΚ· η εκτίμηση βασίζεται στις συντεταγμένες του τοπογραφικού" + (string.IsNullOrWhiteSpace(p.Kaek) ? "." : $" (ΚΑΕΚ {p.Kaek} καταχωρισμένος για την τεκμηρίωση)."));
        RefreshGrid(); MarkDirty();
        Dlg.Show(string.Join(Environment.NewLine, lines) + (missing.Count > 0 ? Environment.NewLine + Environment.NewLine + "Δεν ολοκληρώθηκαν:" + Environment.NewLine + string.Join(Environment.NewLine, missing.Select(m => "• " + m)) : ""),
                 "Αυτόματη εκτίμηση από τοπογραφικό", MessageBoxButton.OK, missing.Count > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
        Status.Text = lines[0];
    }

    void LoadTopo(PropertyItem p, string file)
    {
        try
        {
            Work("Φόρτωση τοπογραφικού…", () =>
            {
                var (pts, area, per) = TopoService.Load(file);
                if (pts.Count < 3) { Status.Text = "Το αρχείο περιέχει λιγότερες από 3 κορυφές (μορφή: X;Y ανά γραμμή)."; return; }
                p.TopoVertices = pts; p.Area = Math.Round(area, 2);
                var closed = pts[0] == pts[^1] ? " ⚠ η πρώτη και η τελευταία κορυφή ταυτίζονται (το πολύγωνο κλείνει αυτόματα, αφαιρέστε την επανάληψη)" : "";
                Status.Text = $"{pts.Count} κορυφές, εμβαδόν {area:N2} τ.μ., περίμετρος {per:N2} μ.{closed}";
                AutoEstimate(p, pts.Count, area, per);
            });
        }
        catch (Exception ex) { Status.Text = "Σφάλμα τοπογραφικού: " + ex.Message; }
    }

    bool ConfirmOnlineZones() => cfg.OnlineZones == "Never" ? false : cfg.OnlineZones == "Always" ? true : Dlg.Show("Δεν υπάρχουν αρχεία ζωνών στον υπολογιστή.\n\nΝα ζητηθεί η τιμή ζώνης από τον χάρτη αντικειμενικών αξιών της ΑΑΔΕ (maps.gsis.gr/valuemaps); Θα σταλούν οι συντεταγμένες του σημείου του ακινήτου και το αποτέλεσμα θα αποθηκευτεί τοπικά για επόμενες φορές.", "Τιμή ζώνης από το διαδίκτυο", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    /// Τιμή ζώνης από τον χάρτη ΑΑΔΕ (σύγχρονη εκδοχή για την αυτόματη εκτίμηση)· true αν βρέθηκε και συμπληρώθηκε.
    OnlineZone? lastZone;
    /// Εκτελεί δικτυακή εργασία χωρίς να παγώνει το παράθυρο: το UI συνεχίζει να ζωγραφίζεται (ρολόι αναμονής) ενώ η εφαρμογή περιμένει,
    /// και απενεργοποιείται για να μην ξεκινήσει άλλη ενέργεια στο μεταξύ. (Πριν γινόταν σύγχρονη αναμονή στο νήμα του UI, έως 30–60 s.)
    T RunPumped<T>(Func<Task<T>> work)
    {
        var task = Task.Run(work); var frame = new System.Windows.Threading.DispatcherFrame();
        task.ContinueWith(_ => frame.Continue = false, TaskScheduler.Default);
        bool was = IsEnabled; IsEnabled = false;
        try { System.Windows.Threading.Dispatcher.PushFrame(frame); } finally { IsEnabled = was; }
        return task.GetAwaiter().GetResult();
    }

    bool ConfirmLocalZone(ZoneHit h) => (Year == DateTime.Now.Year && !h.RequiresReview && !h.OutOfZoneFallback && !h.File.Equals("local_zones.geojson", StringComparison.OrdinalIgnoreCase)) ||
        Dlg.Show($"Προτεινόμενη τιμή {h.Price:N0} €/τ.μ. ({h.Unit}).\n{h.Note}\nΕπιβεβαιώστε την τιμή από επίσημη πηγή για το έτος {Year} πριν τη χρησιμοποιήσετε.", "Έλεγχος τιμής ζώνης", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;

    bool ConfirmOnlineZoneValue(OnlineZone z) => !OnlineZoneService.RequiresManualReview(z, Year, DateTime.Now.Year) ||
        Dlg.Show(OnlineZoneService.Describe(z) + $"\nΟ χάρτης δεν αποτελεί ιστορική βάση. Επιβεβαιώστε την τιμή, την πρόσοψη και την ισχύ για το έτος {Year}.", "Έλεγχος τιμής ζώνης", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;

    bool TryOnlineZone(PropertyItem p, List<string> lines)
    {
        if (p.CoordX == 0 || p.CoordY == 0 || !ConfirmOnlineZones()) return false;
        try
        {
            double x = p.CoordX, y = p.CoordY; System.Windows.Input.Mouse.OverrideCursor = System.Windows.Input.Cursors.Wait;
            var z = RunPumped(() => new OnlineZoneService().LookupEgsa87Async(x, y));
            if (z == null) { lines.Add("Το σημείο δεν ανήκει σε περιοχή με αντικειμενικές αξίες (ΑΠΑΑ) στον χάρτη της ΑΑΔΕ."); return false; }
            if (!ConfirmOnlineZoneValue(z)) return false;
            lastZone = z; p.ZonePrice = z.Price; if (p.Kind == PropKind.Land && p.UnitValue <= 0) p.UnitValue = z.Price;
            lines.Add("Τιμή ζώνης (χάρτης ΑΑΔΕ): " + OnlineZoneService.Describe(z)); return true;
        }
        catch (Exception ex) { lines.Add("Δεν ήταν δυνατή η ανάκτηση ζώνης από τον χάρτη ΑΑΔΕ: " + ex.Message); return false; }
        finally { System.Windows.Input.Mouse.OverrideCursor = null; }
    }

    async Task OnlineZoneClick(PropertyItem p, double x, double y)
    {
        if (!ConfirmOnlineZones()) return;
        int requestedYear = Year;
        try
        {
            System.Windows.Input.Mouse.OverrideCursor = System.Windows.Input.Cursors.Wait; Status.Text = "Αναζήτηση τιμής ζώνης στον χάρτη της ΑΑΔΕ…";
            var z = await Task.Run(() => new OnlineZoneService().LookupEgsa87Async(x, y));
            if (Year != requestedYear || !props.Contains(p) || p.CoordX != x || p.CoordY != y)
            { Status.Text = "Η αναζήτηση δεν εφαρμόστηκε: άλλαξε το ακίνητο, το σημείο ή το έτος."; return; }
            if (z == null) { Status.Text = "Το σημείο δεν ανήκει σε περιοχή με αντικειμενικές αξίες (ΑΠΑΑ)."; return; }
            if (!ConfirmOnlineZoneValue(z)) { Status.Text = "Η τιμή ζώνης δεν εφαρμόστηκε."; return; }
            lastZone = z; PushUndo(); p.ZonePrice = z.Price; if (string.IsNullOrEmpty(p.Unit) && z.Unit != "") p.Unit = z.Unit; RefreshGrid(); MarkDirty();
            Status.Text = OnlineZoneService.Describe(z);
        }
        catch (Exception ex) { Status.Text = "Σφάλμα ανάκτησης ζώνης από τον χάρτη ΑΑΔΕ: " + ex.Message; }
        finally { System.Windows.Input.Mouse.OverrideCursor = null; }
    }

    void Zone_Click(object s, RoutedEventArgs e)
    {
        if (!NeedProp(out var p)) return;
        double x = p.CoordX, y = p.CoordY;
        if ((x == 0 || y == 0) && p.TopoVertices.Count > 0) { x = p.TopoVertices.Average(v => v.X); y = p.TopoVertices.Average(v => v.Y); p.CoordX = x; p.CoordY = y; }
        if (x == 0 || y == 0) { Status.Text = "Δώστε CoordX/CoordY (ΕΓΣΑ87) ή φορτώστε τοπογραφικό."; return; }
        if (!zones.Files.Any()) { _ = OnlineZoneClick(p, x, y); return; }
        try
        {
            ZoneHit? h = null;
            Work("Αναζήτηση τιμής ζώνης…", () => h = zones.LookupEgsa87(x, y, string.IsNullOrWhiteSpace(ZoneHint.Text) ? p.Unit : ZoneHint.Text));
            if (h == null) { _ = OnlineZoneClick(p, x, y); return; }
            if (!ConfirmLocalZone(h)) { Status.Text = "Η τιμή ζώνης δεν εφαρμόστηκε."; return; }
            PushUndo(); p.ZonePrice = h.Price; if (string.IsNullOrEmpty(p.Unit)) p.Unit = h.Unit;
            RefreshGrid(); MarkDirty();
            Status.Text = $"{h.Kind}: {h.Price:N0} €/τ.μ. ({h.Unit}, {h.File}) {h.Note}" + (h.OutOfZoneFallback ? " ⚠ εκτός ζώνης" : "");
        }
        catch (Exception ex) { Status.Text = "Σφάλμα ζωνών: " + ex.Message; }
    }

    void Admin_Click(object s, RoutedEventArgs e)
    {
        if (!NeedProp(out var p)) return;
        if (!admin.Loaded) { Dlg.Show("Δεν υπάρχουν όρια διοικητικών υποδιαιρέσεων. Τοποθετήστε τα αρχεία στον φάκελο Data\\admin ή ορίστε φάκελο στις Ρυθμίσεις → Δεδομένα.", "ΕΝΦΙΑ Pro", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
        List<(double X, double Y)> pts = p.TopoVertices.Count > 0 ? p.TopoVertices : new() { (p.CoordX, p.CoordY) };
        if (pts[0].X == 0) { Status.Text = "Δώστε συντεταγμένες ΕΓΣΑ87 ή τοπογραφικό."; return; }
        PushUndo(); var (c, w) = admin.ResolvePolygon(pts);
        p.Region = c.GetValueOrDefault("REGION", p.Region); p.Unit = c.GetValueOrDefault("COUNTY", p.Unit);
        p.Municipality = c.GetValueOrDefault("MUNICIPALITY", p.Municipality); p.Community = c.GetValueOrDefault("COMMUNITY", p.Community);
        if (c.Count > 0) { RefreshGrid(); MarkDirty(); }
        Status.Text = $"{p.Region} / {p.Unit} / {p.Municipality} / {p.Community} " + string.Join(" ", w.Select(x => "⚠ " + x));
    }

    void Comm_Click(object s, RoutedEventArgs e)
    { PushUndo(); foreach (var p in props.Where(x => x.Kind == PropKind.Land)) cv.Estimate(p, Year); Status.Text = "Εκτίμηση αξιών οικοπέδων από τη βάση."; }

    void Residence_Click(object s, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is not PropertyItem it || it.Kind != PropKind.Building) { Status.Text = "Επιλέξτε πρώτα μια γραμμή τύπου «Κτίσμα»."; return; }
        PushUndo(); var w = new ResidenceValueWindow(rules, it, Year) { Owner = this };
        if (w.ShowDialog() == true) { RefreshGrid(); MarkDirty(); Status.Text = "Η αντικειμενική αξία ενημερώθηκε από τον τύπο του άρθρου 6 παρ.8.1."; }
    }

    /// Έλεγχος εκδοχής εντύπου Ε9 ανά έτος: για έτη πριν το 2023 η διάταξη του εντύπου ήταν διαφορετική από αυτή που εξάγει η εφαρμογή.
    bool ConfirmE9FormYear(string yearText)
    {
        if (!E9YearsView.TryDeclarationYear(yearText, out var y))
        {
            Dlg.Show("Μη έγκυρο έτος δήλωσης Ε9. Δεν έγινε εξαγωγή.", "ΕΝΦΙΑ Pro", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
        var notice = E9ExportPolicy.Warning(rules, props, y);
        return notice is null || Dlg.Show(notice, "ΕΝΦΙΑ Pro", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;
    }

    void E9_Click(object s, RoutedEventArgs e)
    {
        Grid.CommitEdit(DataGridEditingUnit.Row, true);
        if (!ConfirmE9FormYear(string.IsNullOrWhiteSpace(E9Year.Text) ? (Year - 1).ToString() : E9Year.Text.Trim())) return;
        var d = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = $"E9_{(string.IsNullOrWhiteSpace(AfmBox.Text) ? "draft" : AfmBox.Text.Trim())}_{(string.IsNullOrWhiteSpace(E9Year.Text) ? (Year - 1).ToString() : E9Year.Text.Trim())}.xlsx" };
        if (d.ShowDialog() != true) return;
        try
        {
            var h = ReadE9Header(); if (string.IsNullOrWhiteSpace(h.Year)) h.Year = (Year - 1).ToString();
            E9Excel.Export(d.FileName, props, OwnerBox.Text.Trim(), AfmBox.Text.Trim(), h);
            Status.Text = $"Αποθηκεύτηκε το Ε9 σε Excel με τη μορφή του εντύπου ΑΑΔΕ: {d.FileName} (δεν είναι αρχείο υποβολής).";
            if (Dlg.Show("Το Ε9 αποθηκεύτηκε." + Environment.NewLine + Environment.NewLine + "Να ανοίξει τώρα το αρχείο;", "ΕΝΦΙΑ Pro", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(d.FileName) { UseShellExecute = true });
        }
        catch (Exception ex) { Dlg.Show("Αδυναμία εξαγωγής: " + ex.Message, "ΕΝΦΙΑ Pro", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    /// Εκτύπωση Ε9: παράγεται το ίδιο αρχείο Excel με τη μορφή του εντύπου (ίδιοι αριθμοί στηλών) και στέλνεται στον εκτυπωτή· αν αποτύχει, ανοίγει για χειροκίνητη εκτύπωση.
    void E9Print_Click(object s, RoutedEventArgs e)
    {
        Grid.CommitEdit(DataGridEditingUnit.Row, true);
        if (!ConfirmE9FormYear(string.IsNullOrWhiteSpace(E9Year.Text) ? (Year - 1).ToString() : E9Year.Text.Trim())) return;
        try
        {
            var h = ReadE9Header(); if (string.IsNullOrWhiteSpace(h.Year)) h.Year = (Year - 1).ToString();
            var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"E9_{(string.IsNullOrWhiteSpace(AfmBox.Text) ? "draft" : AfmBox.Text.Trim())}_{h.Year}_print.xlsx");
            E9Excel.Export(path, props, OwnerBox.Text.Trim(), AfmBox.Text.Trim(), h);
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { Verb = "print", UseShellExecute = true, CreateNoWindow = true, WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden }); Status.Text = "Το Ε9 στάλθηκε στον εκτυπωτή (διάταξη εντύπου ΑΑΔΕ)."; }
            catch { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true }); Status.Text = "Άνοιξε το αρχείο Ε9· εκτυπώστε το από το Excel (Αρχείο → Εκτύπωση)."; }
        }
        catch (Exception ex) { Dlg.Show("Αδυναμία εκτύπωσης: " + ex.Message, "ΕΝΦΙΑ Pro", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    void CopyResult_Click(object s, RoutedEventArgs e)
    { if (string.IsNullOrWhiteSpace(Output.Text)) Calc_Click(s, e); Clipboard.SetText(Output.Text); Status.Text = "Το αποτέλεσμα αντιγράφηκε στο πρόχειρο."; }

    void SaveResult_Click(object s, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(Output.Text)) Calc_Click(s, e);
        var d = new SaveFileDialog { Filter = "Κείμενο (*.txt)|*.txt", FileName = $"ENFIA_{Year}.txt" };
        if (d.ShowDialog() != true) return;
        System.IO.File.WriteAllText(d.FileName, Output.Text, new UTF8Encoding(true)); Status.Text = "Αποθηκεύτηκε: " + d.FileName;
    }

    void E9Check_Click(object s, RoutedEventArgs e)
    {
        Grid.CommitEdit(DataGridEditingUnit.Row, true); PushUndo();
        new E9CheckWindow(rules, props, zones, admin, cv, ReadHousehold(), Year, AfmBox.Text.Trim(), E9RepAfm.Text.Trim()) { Owner = this }.ShowDialog();
        RefreshGrid();
    }

    // ---------- ΕΝΦΙΑ ----------
    void Calc_Click(object s, RoutedEventArgs e)
    {
        try
        {
            string f = "N" + cfg.Decimals; var r = new EnfiaCalculator(rules).Calculate(props, Year, ReadHousehold()); var sb = new StringBuilder();
            var pend = LawWatchService.LoadState().PendingCount;
            if (pend > 0) sb.AppendLine($"⚠ ΕΚΚΡΕΜΟΥΝ {pend} μη ελεγμένες αλλαγές νομοθεσίας (Βάση κανόνων → Έλεγχος τροποποιήσεων). Το αποτέλεσμα μπορεί να είναι ανακριβές.\n");
            if ((DateTime.Now - LawWatchService.LoadState().LastRun).TotalDays > 30) sb.AppendLine("⚠ Δεν έχει γίνει έλεγχος τροποποιήσεων νομοθεσίας τις τελευταίες 30 ημέρες.\n");
            foreach (var i in r.Items) sb.AppendLine($"{i.Description}: αξία {i.Value.ToString("N0")}€  κύριος {i.MainTax.ToString(f)}€  πρόσθετος {i.AdditionalTax.ToString(f)}€\n   {string.Join("; ", i.Notes)}");
            sb.AppendLine($"\nΣυνολική αξία {r.TotalValue:N0}€ | κύριος {r.MainTax.ToString(f)} | πρόσθετος {r.AdditionalTax.ToString(f)}");
            sb.AppendLine($"Έκπτωση {r.DiscountPct}% | Προσαύξηση {r.SurchargePct}% | Έκπτωση ασφάλισης {r.Insurance.ToString(f)}€");
            sb.AppendLine($"ΕΝΦΙΑ ΤΕΛΙΚΟΣ ≈ {r.Final.ToString(f)}€");
            if (r.Steps != null) { sb.AppendLine("\nΓΙΑΤΙ ΒΓΗΚΕ ΑΥΤΟ ΤΟ ΠΟΣΟ (ανάλυση βημάτων):"); foreach (var st in r.Steps) sb.AppendLine("  " + st); }
            if (cfg.ShowWarnings) foreach (var w in r.Warnings) sb.AppendLine("⚠ " + w);
            Output.Text = sb.ToString(); Status.Text = "Ο υπολογισμός ολοκληρώθηκε.";
        }
        catch (Exception ex) { Output.Text = "Σφάλμα: " + ex.Message; }
    }

    /// Πίνακας ΕΝΦΙΑ ανά έτος 2014–2026: κάθε έτος υπολογίζεται με τον νόμο του (rules.json → enfiaEras).
    void YearTable_Click(object s, RoutedEventArgs e)
    {
        try
        {
            string f = "N" + cfg.Decimals; var hh = ReadHousehold(); var sb = new StringBuilder();
            sb.AppendLine("ΕΝΦΙΑ ΑΝΑ ΕΤΟΣ (με τον νόμο του κάθε έτους· ίδια στοιχεία ακινήτων σε όλα τα έτη)");
            sb.AppendLine($"{"Έτος",-6}{"Συνολ. αξία",14}{"Κύριος",12}{"Συμπλ./πρόσθ.",15}{"Έκπτωση %",11}{"Προσαύξ. %",11}{"Ασφάλιση",11}{"ΤΕΛΙΚΟΣ",12}");
            for (int y = 2014; y <= Math.Max(2026, Year); y++)
            {
                var r = new EnfiaCalculator(rules).Calculate(props, y, hh);
                sb.AppendLine($"{y,-6}{r.TotalValue.ToString("N0"),14}{r.MainTax.ToString(f),12}{r.AdditionalTax.ToString(f),15}{r.DiscountPct,11}{r.SurchargePct,11}{r.Insurance.ToString(f),11}{r.Final.ToString(f),12}");
            }
            sb.AppendLine(); sb.AppendLine("Σημείωση: οι τιμές ζώνης/αντικειμενικές αξίες αλλάζουν στην πράξη από έτος σε έτος· εδώ χρησιμοποιούνται οι τρέχουσες. Ο πίνακας δείχνει την επίδραση των ΝΟΜΩΝ (κλίμακες, συντελεστές, μειώσεις).");
            Output.Text = sb.ToString(); Status.Text = "Ο πίνακας ετών ολοκληρώθηκε.";
        }
        catch (Exception ex) { Output.Text = "Σφάλμα: " + ex.Message; }
    }

    // ---------- Έλεγχος τροποποιήσεων νομοθεσίας ----------
    async void LawCheck_Click(object s, RoutedEventArgs e) => await RunLawCheck(silent: false);

    bool lawCheckRunning;
    async Task RunLawCheck(bool silent)
    {
        if (lawCheckRunning) { if (!silent) Status.Text = "Ο έλεγχος νόμων εκτελείται ήδη…"; return; }
        if (!System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable())
        {   // εκτός σύνδεσης: η εφαρμογή λειτουργεί κανονικά με τις τοπικές πηγές (Data\sources) και τη βάση κανόνων
            TxtLawStatus.Text = "Εκτός σύνδεσης: ο έλεγχος νέων νόμων θα γίνει όταν υπάρξει σύνδεση. Η εφαρμογή λειτουργεί κανονικά με την ενσωματωμένη βάση κανόνων και τις τοπικές νομικές πηγές.";
            if (!silent) Status.Text = TxtLawStatus.Text;
            return;
        }
        try
        {
            lawCheckRunning = true; TxtLawStatus.Text = "Έλεγχος νέων νόμων και εγκυκλίων…"; Busy.Visibility = Visibility.Visible;
            var svc = new LawWatchService(rules); using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(3));
            var rep = await Task.Run(() => svc.CheckAsync(cts.Token), cts.Token); // εκτός νήματος UI: το τρέξιμο/ανάλυση κειμένων δεν παγώνει την εφαρμογή
            ListAlerts.ItemsSource = rep.Alerts; ListAlerts.Visibility = rep.Alerts.Count > 0 ? Visibility.Visible : Visibility.Collapsed; UpdateBadge();
            TxtLawStatus.Text = (rep.Alerts.Count == 0 ? "✔ Δεν βρέθηκαν νέες μη ελεγμένες τροποποιήσεις. " : $"⚠ {rep.Alerts.Count} πιθανές τροποποιήσεις/εγκύκλιοι προς έλεγχο — μέχρι να ελεγχθούν, τα αποτελέσματα μπορεί να είναι ανακριβή. ") + rep.RepoStatus;
            if (rep.Alerts.Count > 0)
            {
                Status.Text = $"⚠ {rep.Alerts.Count} μη ελεγμένες αλλαγές νομοθεσίας (Βάση κανόνων → Έλεγχος τροποποιήσεων).";
                try { var dp = RuleDraft.Save(rep.Alerts); Status.Text += " Δημιουργήθηκε σχέδιο κανόνων: " + dp; } catch { }
            }
            else if (!silent) Status.Text = "Δεν βρέθηκαν νέες τροποποιήσεις.";
            if (Host.Content is DashboardView && Host.Visibility == Visibility.Visible) Show("dash"); // η κάρτα «Νομοθεσία» έδειχνε την παλιά κατάσταση
        }
        catch (Exception ex) { TxtLawStatus.Text = "Αδυναμία ελέγχου τροποποιήσεων: " + ex.Message; if (!silent) Status.Text = TxtLawStatus.Text; }
        finally { lawCheckRunning = false; Busy.Visibility = Visibility.Collapsed; }
    }
    /// Ανάλυση της επιλεγμένης εκκρεμότητας (άρθρο κώδικα, ενέργεια, ποσά, ισχύς, ενότητες κανόνων, προτάσεις αλλαγής).
    void ListAlerts_SelectionChanged(object s, SelectionChangedEventArgs e)
    {
        if (TxtAlertDetail == null) return;
        TxtAlertDetail.Text = ListAlerts.SelectedItem is LawAlert a ? $"{a.Source}{Environment.NewLine}{Environment.NewLine}{a.Detail}" + (string.IsNullOrWhiteSpace(a.Url) ? "" : $"{Environment.NewLine}{Environment.NewLine}Πηγή: {a.Url}") : "";
    }
    void LawAck_Click(object s, RoutedEventArgs e)
    {
        if (ListAlerts.SelectedItem is not LawAlert a) { Status.Text = "Επιλέξτε μια εγγραφή."; return; }
        if (Dlg.Show($"Επιβεβαιώνετε ότι ελέγξατε «{a.Title}» και ότι οι κανόνες είναι ενημερωμένοι;", "ΕΝΦΙΑ Pro", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        int nd = AiUpdate.AcknowledgeAlert(a); UpdateBadge(); Status.Text = "Σημειώθηκε ως ελεγμένο" + (nd > 0 ? " (και το έγγραφο στη βιβλιοθήκη)" : "") + "."; ListAlerts.ItemsSource = ((IEnumerable<LawAlert>)ListAlerts.ItemsSource).Where(x => x.Id != a.Id).ToList();
    }
    void LawOpen_Click(object s, RoutedEventArgs e)
    {
        if (ListAlerts.SelectedItem is not LawAlert a || string.IsNullOrWhiteSpace(a.Url)) { Status.Text = "Η εγγραφή δεν έχει σύνδεσμο."; return; }
        if (!Uri.TryCreate(a.Url, UriKind.Absolute, out var link) || (link.Scheme != Uri.UriSchemeHttps && link.Scheme != Uri.UriSchemeHttp)) { Status.Text = "Ο σύνδεσμος της εγγραφής δεν είναι διεύθυνση ιστού."; return; }
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(link.AbsoluteUri) { UseShellExecute = true }); }
        catch (Exception ex) { Status.Text = "Δεν άνοιξε ο σύνδεσμος: " + ex.Message; }
    }

    // ---------- Βάση κανόνων ----------
    public record CovRow(string Kind, string Icon, string Period, string Text, string Tone);
    public record ChangeRow(string Date, string Text);
    List<CovRow> covAll = new(); List<ChangeRow> chgAll = new();

    static string Dm(string d) => d.StartsWith("0001") ? "…" : d.StartsWith("9999") ? "σήμερα" : DateTime.TryParse(d, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var t) ? t.ToString("dd/MM/yyyy") : d;
    static string Per(string from, string to) => Dm(from) + " → " + Dm(to);
    static string Short(string t, int n = 150) { t = (t ?? "").Replace("\r", " ").Replace("\n", " ").Trim(); return t.Length <= n ? t : t[..n].TrimEnd() + "…"; }

    void RefreshRules()
    {
        TxtRules.Text = $"Έκδοση κανόνων {rules.Version}  •  ενημερώθηκε {rules.UpdatedAt}";
        var rows = new List<CovRow>();
        void H(string t) => rows.Add(new("header", "", "", t, ""));
        H("ΚΛΗΡΟΝΟΜΙΑ – νόμος ανά ημερομηνία θανάτου");
        foreach (var r in rules.InheritanceTax.Regimes)
            rows.Add(new("item", r.Type == "missing" ? "✗" : r.Verify ? "◐" : "✔", Per(r.From, r.To), r.Type == "missing" ? "Δεν υποστηρίζεται: " + Short(r.Note) : (r.Law != "" ? r.Law : r.Id), r.Type == "missing" ? "bad" : r.Verify ? "warn" : "ok"));
        H("ΔΩΡΕΕΣ / ΓΟΝΙΚΕΣ ΠΑΡΟΧΕΣ");
        foreach (var r in rules.Donation.Eras)
            rows.Add(new("item", r.Kind == "missing" ? "✗" : r.Verify ? "◐" : "✔", Per(r.From, r.To), r.Kind == "missing" ? "Δεν υποστηρίζεται: " + Short(r.Note) : Short(string.IsNullOrWhiteSpace(r.Note) ? r.Id : r.Note, 170), r.Kind == "missing" ? "bad" : r.Verify ? "warn" : "ok"));
        H("ΓΕΩΡΓΙΚΑ ΑΦΟΡΟΛΟΓΗΤΑ (κληρονομιά και δωρεά)");
        foreach (var r in rules.AgriInheritance.Eras) rows.Add(new("item", "✔", Per(r.From, r.To), Short(r.Note, 190), "ok"));
        rows.Add(new("note", "", "", "Από 23.4.2010 καταργήθηκαν (ν.3842/2010 άρθρο 25 παρ.13)· πριν 1.6.1979 δεν υποστηρίζονται.", ""));
        H("ΦΜΑ – συντελεστές");
        foreach (var r in rules.TransactionTax.RateEras) rows.Add(new("item", "✔", Per(r.From, r.To), Short(r.Note, 170), "ok"));
        H("ΦΜΑ – απαλλαγή πρώτης κατοικίας");
        foreach (var r in rules.TransactionTax.FirstHome.Eras) rows.Add(new("item", "✔", Per(r.From, r.To), Short(r.Note, 170), "ok"));
        rows.Add(new("note", "", "", "Πριν από 14.7.1980 δεν υποστηρίζεται (εμφανίζεται μήνυμα).", ""));
        H("ΕΝΦΙΑ ανά έτος");
        foreach (var e in rules.EnfiaEras) rows.Add(new("item", "✔", e.FromYear + (e.ToYear > e.FromYear ? "–" + e.ToYear : ""), e.Law, "ok"));
        rows.Add(new("item", "✔", "2022 → σήμερα", "ν.4916/2022 (άρθρα 42–46) και, από 2026, ΚΦΠ ν.5219/2025", "ok"));
        H($"ΠΗΓΕΣ ({rules.Sources.Count})");
        foreach (var src in rules.Sources) rows.Add(new("item", "•", "", src, ""));
        covAll = rows;
        chgAll = rules.Changelog.Select(c => new ChangeRow(c.Date, c.Text)).ToList();
        ApplyRuleFilters();
    }

    static string Fold(string s) => new string((s ?? "").Normalize(System.Text.NormalizationForm.FormD).Where(ch => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray()).ToLowerInvariant();

    void FilterRules_Changed(object s, TextChangedEventArgs e) => ApplyRuleFilters();
    void ApplyRuleFilters()
    {
        if (FilterSources == null || ListSources == null) return;
        var fs = Fold(FilterSources.Text.Trim()); var fc = Fold(FilterChanges.Text.Trim());
        List<CovRow> cov;
        if (fs == "") cov = covAll;
        else
        {   // κρατά τις γραμμές που ταιριάζουν και τις επικεφαλίδες τους
            cov = new(); CovRow? head = null; bool headAdded = false;
            foreach (var r in covAll)
            {
                if (r.Kind == "header") { head = r; headAdded = false; if (Fold(r.Text).Contains(fs)) { cov.Add(r); headAdded = true; } continue; }
                if (r.Kind == "note") continue;
                if (Fold(r.Period + " " + r.Text).Contains(fs)) { if (head != null && !headAdded) { cov.Add(head); headAdded = true; } cov.Add(r); }
            }
        }
        var chg = fc == "" ? chgAll : chgAll.Where(c => Fold(c.Date + " " + c.Text).Contains(fc)).ToList();
        ListSources.ItemsSource = cov; ListChanges.ItemsSource = chg;
        TxtChangesHead.Text = $"Ιστορικό αλλαγών κανόνων ({chg.Count}{(fc != "" ? " από " + chgAll.Count : "")})";
        TxtSourcesHead.Text = "Κάλυψη νομοθεσίας και πηγές";
    }

    async void Update_Click(object s, RoutedEventArgs e)
    { if (string.IsNullOrWhiteSpace(cfg.ManifestUrl)) { Status.Text = "Ορίστε URL manifest στις Ρυθμίσεις → Ενημέρωση."; return; } await CheckUpdate(); }

    async Task CheckUpdate()
    {
        try { Status.Text = "Έλεγχος ενημέρωσης…"; Status.Text = await RulesRepository.TryUpdateAsync(cfg.ManifestUrl, rules); rules = RulesRepository.Load(); RefreshRules(); }
        catch (Exception ex) { Status.Text = "Σφάλμα ενημέρωσης: " + ex.Message; }
    }
}
