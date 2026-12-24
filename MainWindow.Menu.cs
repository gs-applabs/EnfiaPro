using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using EnfiaPro.Services;
namespace EnfiaPro;

// Γραμμή μενού, παλέτα εντολών (Ctrl+K) και συντομεύσεις – όπως σε αντίστοιχες εφαρμογές (λογιστικά/φορολογικά προγράμματα, επεξεργαστές)
public partial class MainWindow
{
    void MenuNav_Click(object s, RoutedEventArgs e) { if (s is MenuItem mi && mi.Tag is string page) Navigate(page); }
    void Exit_Click(object s, RoutedEventArgs e) => Close();
    /// Αναφορά πελάτη (HTML): αποθήκευση και άνοιγμα στον προεπιλεγμένο browser (εκτύπωση/PDF από εκεί).
    void Report_Click(object? s, RoutedEventArgs? e)
    {
        try
        {
            Grid.CommitEdit(DataGridEditingUnit.Row, true);
            var html = ReportService.Build(rules, props.ToList(), OwnerBox.Text.Trim(), AfmBox.Text.Trim(), Year, ReadHousehold());
            var name = string.IsNullOrWhiteSpace(OwnerBox.Text) ? "Πελάτης" : string.Concat(OwnerBox.Text.Trim().Split(Path.GetInvalidFileNameChars()));
            var d = new Microsoft.Win32.SaveFileDialog { Filter = "Αναφορά HTML (*.html)|*.html", FileName = $"Αναφορά_ΕΝΦΙΑ_{name}_{Year}.html", InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) };
            if (d.ShowDialog() != true) return;
            File.WriteAllText(d.FileName, html, System.Text.Encoding.UTF8);
            Status.Text = "Η αναφορά αποθηκεύτηκε: " + d.FileName;
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(d.FileName) { UseShellExecute = true });
        }
        catch (Exception ex) { Dlg.Show("Αδυναμία δημιουργίας αναφοράς: " + ex.Message, "ΕΝΦΙΑ Pro", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }
    static readonly string[] BasicColumns = { "Description", "Kind", "Area", "AuxArea", "ZonePrice", "UnitValue", "BuildYear", "Floor", "OwnershipPct", "ObjectiveValue", "IsMainResidence", "Insured" };
    /// Βασικές στήλες (καθαρός πίνακας) ή όλες οι στήλες Ε9· τα υπόλοιπα πεδία συμπληρώνονται στη φόρμα στα δεξιά.
    void ApplyColumnPreset()
    {
        var basic = BasicColumns.Select(n => Headers.TryGetValue(n, out var h) ? h : n).ToHashSet();
        foreach (var c in Grid.Columns) c.Visibility = cfg.ShowAllColumns || (c.Header is string hs && basic.Contains(hs)) ? Visibility.Visible : Visibility.Collapsed;
    }
    void Columns_Click(object? s, RoutedEventArgs? e)
    {
        cfg.ShowAllColumns = !cfg.ShowAllColumns; cfg.Save(); ApplyColumnPreset();
        Status.Text = cfg.ShowAllColumns ? "Πίνακας: εμφανίζονται όλες οι στήλες Ε9." : "Πίνακας: μόνο οι βασικές στήλες· τα υπόλοιπα πεδία στη φόρμα δεξιά (κουμπί «Φόρμα»).";
    }
    /// Διπλότυπο του επιλεγμένου ακινήτου (π.χ. ίδιο κτίριο, άλλο διαμέρισμα).
    void Duplicate_Click(object? s, RoutedEventArgs? e)
    {
        if (!NeedProp(out var p)) return;
        PushUndo(); var json = System.Text.Json.JsonSerializer.Serialize(p); var c = System.Text.Json.JsonSerializer.Deserialize<EnfiaPro.Models.PropertyItem>(json)!;
        c.TopoVertices = new(p.TopoVertices); c.Description = p.Description + " (αντίγραφο)"; props.Add(c); Grid.SelectedItem = c; Grid.ScrollIntoView(c); MarkDirty(); Status.Text = "Δημιουργήθηκε αντίγραφο του ακινήτου.";
    }
    void Search_Changed(object s, TextChangedEventArgs e)
    {
        var view = System.Windows.Data.CollectionViewSource.GetDefaultView(props); var q = E9Excel.Caps(SearchBox.Text.Trim());
        view.Filter = q == "" ? null : o => o is EnfiaPro.Models.PropertyItem p && E9Excel.Caps(string.Join(" ", p.Description, p.Street, p.Municipality, p.Community, p.Unit, p.Atak, p.Kaek)).Contains(q);
        view.Refresh(); UpdateTotals();
    }
    System.Windows.Threading.DispatcherTimer? totalsTimer;
    void StartTotals() { totalsTimer = new() { Interval = TimeSpan.FromSeconds(1) }; totalsTimer.Tick += (_, _) => { if (PageProps.IsVisible) UpdateTotals(); }; totalsTimer.Start(); UpdateTotals(); }
    /// Σύνοψη κάτω από τα φίλτρα: πλήθος ακινήτων και συνολική αντικειμενική αξία (με ποσοστά).
    void UpdateTotals()
    {
        if (TxtTotals == null) return;
        decimal v = props.Sum(p => EnfiaPro.Services.Money.D(p.ObjectiveValue * p.OwnershipPct / 100.0)); int b = props.Count(p => p.Kind == EnfiaPro.Models.PropKind.Building), l = props.Count(p => p.Kind == EnfiaPro.Models.PropKind.Land), f = props.Count(p => p.Kind == EnfiaPro.Models.PropKind.Field);
        TxtTotals.Text = props.Count == 0 ? "" : $"{props.Count} ακίνητα ({b} κτίσματα, {l} οικόπεδα, {f} γήπεδα) · αξία {v:N0} €";
    }
    void MenuToggle_Click(object? s, RoutedEventArgs? e) => SetMenuVisible(MainMenu.Visibility != Visibility.Visible);
    void SetMenuVisible(bool v)
    {
        MainMenu.Visibility = v ? Visibility.Visible : Visibility.Collapsed; cfg.MenuVisible = v; cfg.Save();
        Status.Text = v ? "Γραμμή μενού: εμφανίζεται (Ctrl+M για απόκρυψη)." : "Γραμμή μενού: κρυφή (Ctrl+M για εμφάνιση, Ctrl+K για αναζήτηση εντολών).";
    }
    void Analysis_Click(object s, RoutedEventArgs e)
    {
        Grid.CommitEdit(DataGridEditingUnit.Row, true);
        new AnalysisWindow(rules, Capture, Grid.SelectedItem as EnfiaPro.Models.PropertyItem, Year, scenarios, audit, MarkDirty) { Owner = this }.ShowDialog();
    }
    /// Ορισμός, αλλαγή ή αφαίρεση του κωδικού. Ισχύει από την επόμενη αποθήκευση (η οποία γίνεται αμέσως).
    void Password_Click(object s, RoutedEventArgs e)
    {
        if (projectPassword != null)
        {
            var r = Dlg.Show("Ο φάκελος έχει κωδικό. Ναι: αλλαγή κωδικού. Όχι: αφαίρεση της προστασίας.", "ΕΝΦΙΑ Pro", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (r == MessageBoxResult.Cancel) return;
            if (r == MessageBoxResult.No) { projectPassword = null; MarkDirty(); SaveCurrent(false); Status.Text = "Η προστασία με κωδικό αφαιρέθηκε."; return; }
        }
        var password = PasswordWindow.Ask(this, "Κωδικός προστασίας φακέλου",
            "Ο φάκελος και το αυτόματο αντίγραφό του θα κρυπτογραφούνται. Αν ξεχάσετε τον κωδικό, ο φάκελος ΔΕΝ ανακτάται. Οι αναφορές, τα Excel και τα πακέτα που εξάγετε δεν κρυπτογραφούνται.", true);
        if (password == null) return;
        var previous = projectPassword; projectPassword = password; MarkDirty();
        if (!SaveCurrent(false)) { projectPassword = previous; Status.Text = "Ο κωδικός δεν εφαρμόστηκε: ο φάκελος δεν αποθηκεύτηκε."; }
    }
    void Sources_Click(object s, RoutedEventArgs e) => new SourcesWindow(rules) { Owner = this }.Show();
    void AiUpdate_Click(object s, RoutedEventArgs e) => OpenAiUpdate(null);
    void OpenAiUpdate(string? file) => new AiUpdateWindow(ListAlerts.ItemsSource as IEnumerable<LawAlert>, () => { rules = RulesRepository.Load(); RefreshRules(); Status.Text = "Οι κανόνες ενημερώθηκαν (" + rules.Version + ")."; }, file, ids => { ListAlerts.ItemsSource = (ListAlerts.ItemsSource as IEnumerable<LawAlert> ?? Enumerable.Empty<LawAlert>()).Where(x => !ids.Contains(x.Id)).ToList(); UpdateBadge(); }) { Owner = this }.Show();
    void MenuAddProp_Click(object s, RoutedEventArgs e) { Navigate("props"); Add_Click(this, null!); }
    void MenuCalc_Click(object s, RoutedEventArgs e) { Navigate("enfia"); Calc_Click(this, new RoutedEventArgs()); }
    void MenuYearTable_Click(object s, RoutedEventArgs e) { Navigate("enfia"); YearTable_Click(this, new RoutedEventArgs()); }

    void MenuRecent_Opened(object s, RoutedEventArgs e)
    {
        if (e.OriginalSource != MenuRecent) return;
        MenuRecent.Items.Clear();
        foreach (var f in cfg.RecentFiles.Where(File.Exists))
        { var path = f; var mi = new MenuItem { Header = f }; mi.Click += (_, _) => { if (ConfirmDiscard()) OpenFile(path); }; MenuRecent.Items.Add(mi); }
        if (MenuRecent.Items.Count == 0) MenuRecent.Items.Add(new MenuItem { Header = "(κανένα πρόσφατο αρχείο)", IsEnabled = false });
    }

    /// Κουμπί «Εργαλεία»: δευτερεύουσες λειτουργίες ακινήτων (ώστε η γραμμή εργαλείων να μένει καθαρή)
    void Tools_Click(object s, RoutedEventArgs e)
    {
        var m = new ContextMenu { PlacementTarget = s as UIElement };
        void Add(string header, Action a) { var mi = new MenuItem { Header = header }; mi.Click += (_, _) => a(); m.Items.Add(mi); }
        Add("Τοπογραφικό (ΕΓΣΑ87)…", () => Topo_Click(this, new RoutedEventArgs()));
        Add("Γεωτεμάχιο από ΚΑΕΚ (Κτηματολόγιο)…", () => Kaek_Click(this, new RoutedEventArgs()));
        Add("Τιμή ζώνης", () => Zone_Click(this, new RoutedEventArgs()));
        Add("Διοικητική υπαγωγή", () => Admin_Click(this, new RoutedEventArgs()));
        Add("Εκτίμηση αξίας", () => Comm_Click(this, new RoutedEventArgs()));
        Add("Αξία κατοικίας (παρ.8.1)", () => Residence_Click(this, new RoutedEventArgs()));
        m.IsOpen = true;
    }

    /// Αναζήτηση γεωτεμαχίου ανά ΚΑΕΚ στο αρχείο της Περιφέρειας (ανοιχτά δεδομένα Κτηματολογίου, data.gov.gr)· συμπληρώνει πολύγωνο, εμβαδόν και εκτίμηση.
    void Kaek_Click(object s, RoutedEventArgs e)
    {
        var p = EnsureSelected("Ακίνητο από ΚΑΕΚ"); if (p == null) return;
        var kaek = PromptWindow.Ask(this, "ΚΑΕΚ", "Κωδικός ΚΑΕΚ του ακινήτου (12 ψηφία):", p.Kaek); if (string.IsNullOrWhiteSpace(kaek)) return;
        if (string.IsNullOrWhiteSpace(cfg.CadastreFile) || !System.IO.File.Exists(cfg.CadastreFile))
        {
            Dlg.Show("Δεν υπάρχει δεδομένο γεωτεμαχίων. Το Ελληνικό Κτηματολόγιο δημοσιεύει ανοιχτά δεδομένα (όρια και ΚΑΕΚ) ανά Περιφέρεια στο data.gov.gr, dataset «Γεωτεμάχια (όρια και ΚΑΕΚ) των περιοχών του Λειτουργούντος Κτηματολογίου» (αρχεία zip ~150 MB). Κατεβάστε το zip της Περιφέρειας και επιλέξτε το στο επόμενο παράθυρο· θα το θυμάμαι.", "Γεωτεμάχια Κτηματολογίου", MessageBoxButton.OK, MessageBoxImage.Information);
            var d = new Microsoft.Win32.OpenFileDialog { Filter = "Γεωτεμάχια Κτηματολογίου (*.zip;*.shp)|*.zip;*.shp" }; if (d.ShowDialog() != true) return;
            cfg.CadastreFile = d.FileName; try { cfg.Save(); } catch { }
        }
        PushUndo();
        Work("Αναζήτηση ΚΑΕΚ…", () =>
        {
            try
            {
                var parcel = CadastreService.FindByKaek(cfg.CadastreFile, kaek);
                if (parcel == null) { Status.Text = $"Ο ΚΑΕΚ {kaek} δεν βρέθηκε στο αρχείο {System.IO.Path.GetFileName(cfg.CadastreFile)} (ίσως ανήκει σε άλλη Περιφέρεια ή σε περιοχή εκτός «Λειτουργούντος Κτηματολογίου»)."; return; }
                p.Kaek = parcel.Kaek; p.TopoVertices = parcel.Ring.Select(v => (v.X, v.Y)).ToList(); p.Area = Math.Round(parcel.Area, 2);
                Status.Text = $"Γεωτεμάχιο {parcel.Kaek}: {parcel.Ring.Count} κορυφές, εμβαδόν {parcel.Area:N2} τ.μ. (το εμβαδόν είναι του οικοπέδου· για κτίσμα δώστε την επιφάνεια κτίσματος).";
                AutoEstimate(p, parcel.Ring.Count, parcel.Area, parcel.Perimeter);
            }
            catch (Exception ex) { Status.Text = "Σφάλμα ΚΑΕΚ: " + ex.Message; }
        });
    }

    record Cmd(string Title, string Hint, Action Run);

    List<Cmd> BuildCommands() => new()
    {
        new("Αρχική", "Ctrl+1", () => Navigate("dash")), new("Ακίνητα (Ε9)", "Ctrl+2", () => Navigate("props")), new("Ε9 ανά έτος", "Ctrl+3", () => Navigate("e9y")),
        new("Υπολογισμός ΕΝΦΙΑ", "Ctrl+4", () => Navigate("enfia")), new("Κληρονομιά", "Ctrl+5", () => Navigate("inh")), new("Οδηγός κληρονομιάς (βήμα προς βήμα)", "", () => { Navigate("inh"); (Host.Content as InheritanceView)?.StartWizard(); }),
        new("Δωρεά / Γονική παροχή", "Ctrl+6", () => Navigate("don")), new("Μεταβίβαση / Πλειστηριασμός (ΦΜΑ)", "Ctrl+7", () => Navigate("tx")), new("Βάση κανόνων", "Ctrl+8", () => Navigate("rules")),
        new("Υπολογισμός ΕΝΦΙΑ τώρα", "F5", () => MenuCalc_Click(this, new RoutedEventArgs())),
        new("Σύγκριση ΕΝΦΙΑ ανά έτος 2014–2026", "", () => MenuYearTable_Click(this, new RoutedEventArgs())),
        new("Νέος φάκελος πελάτη", "Ctrl+N", () => New_Click(this, null!)), new("Άνοιγμα αρχείου", "Ctrl+O", () => Open_Click(this, null!)),
        new("Αποθήκευση", "Ctrl+S", () => Save_Click(this, null!)), new("Αποθήκευση ως…", "Ctrl+Shift+S", () => SaveAs_Click(this, null!)),
        new("Νέο ακίνητο", "Ctrl+Shift+N", () => MenuAddProp_Click(this, new RoutedEventArgs())), new("Διαγραφή ακινήτου", "Ctrl+Del", () => Remove_Click(this, new RoutedEventArgs())),
        new("Φόρμα στοιχείων ακινήτου", "F4", () => ToggleForm_Click(this, new RoutedEventArgs())),
        new("Αντίγραφο επιλεγμένου ακινήτου", "Ctrl+D", () => Duplicate_Click(this, null)),
        new("Στήλες πίνακα: βασικές / όλες", "", () => Columns_Click(this, null)),
        new("Αναφορά πελάτη (HTML/PDF)", "Ctrl+R", () => Report_Click(this, null)),
        new("Ε9 → Excel (έντυπο ΑΑΔΕ)", "Ctrl+E", () => E9_Click(this, new RoutedEventArgs())), new("Εκτύπωση Ε9", "Ctrl+P", () => E9Print_Click(this, new RoutedEventArgs())),
        new("Έλεγχος Ε9: φόροι και πρόστιμα", "Ctrl+Shift+E", () => E9Check_Click(this, new RoutedEventArgs())),
        new("Τοπογραφικό (ΕΓΣΑ87)", "", () => Topo_Click(this, new RoutedEventArgs())), new("Γεωτεμάχιο από ΚΑΕΚ (Κτηματολόγιο)", "", () => Kaek_Click(this, new RoutedEventArgs())), new("Τιμή ζώνης", "", () => Zone_Click(this, new RoutedEventArgs())),
        new("Διοικητική υπαγωγή", "", () => Admin_Click(this, new RoutedEventArgs())), new("Εκτίμηση αξίας", "", () => Comm_Click(this, new RoutedEventArgs())),
        new("Αξία κατοικίας (παρ.8.1)", "", () => Residence_Click(this, new RoutedEventArgs())),
        new("Ανάλυση φακέλου (συμφωνία φόρου, σενάρια, έγγραφα)", "", () => Analysis_Click(this, new RoutedEventArgs())),
        new("Κωδικός προστασίας φακέλου", "", () => Password_Click(this, new RoutedEventArgs())),
        new("Έλεγχος τροποποιήσεων νομοθεσίας", "", () => LawCheck_Click(this, new RoutedEventArgs())), new("Ενημέρωση βάσης κανόνων", "", () => Update_Click(this, new RoutedEventArgs())),
        new("Εναλλαγή φωτεινού / σκούρου θέματος", "Ctrl+T", () => Theme_Click(this, new RoutedEventArgs())), new("Σύμπτυξη / επέκταση πλευρικού μενού", "Ctrl+B", () => Collapse_Click(this, new RoutedEventArgs())),
        new("Ενημέρωση κανόνων με Claude (πακέτο, έλεγχος, εφαρμογή)", "", () => AiUpdate_Click(this, new RoutedEventArgs())),
        new("Νομικές πηγές και έγγραφα PDF (εισαγωγή, διόρθωση, ανάλυση)", "", () => Sources_Click(this, new RoutedEventArgs())),
        new("Πίνακες τιμών ζώνης (PDF ΑΑΔΕ)", "", () => ZoneTables_Click(this, new RoutedEventArgs())),
        new("Λήψη ΦΕΚ από Εθνικό Τυπογραφείο (με OCR)", "", () => FekDownload_Click(this, new RoutedEventArgs())),
        new("Αντίγραφο ασφαλείας δεδομένων χρήστη (ZIP)", "", () => BackupUser_Click(this, new RoutedEventArgs())), new("Επαναφορά δεδομένων από αντίγραφο", "", () => RestoreUser_Click(this, new RoutedEventArgs())),
        new("Εμφάνιση / απόκρυψη γραμμής μενού", "Ctrl+M", () => MenuToggle_Click(this, null)),
        new("Προθεσμίες και υπενθυμίσεις", "", () => Deadlines_Click(this, new RoutedEventArgs())), new("Έλεγχος ενημερώσεων της εφαρμογής", "", () => AppUpdate_Click(this, new RoutedEventArgs())), new("Ρυθμίσεις", "Ctrl+,", () => Settings_Click(this, new RoutedEventArgs())), new("Πληροφορίες / Οδηγίες χρήσης", "F1", () => About_Click(this, new RoutedEventArgs())),
    };

    void BackupUser_Click(object s, RoutedEventArgs e)
    {
        var d = new Microsoft.Win32.SaveFileDialog { Filter = "Αντίγραφο ΕΝΦΙΑ Pro (*.zip)|*.zip", FileName = $"EnfiaPro-dedomena-{DateTime.Now:yyyyMMdd}.zip", Title = "Αντίγραφο ασφαλείας δεδομένων χρήστη" };
        if (d.ShowDialog() != true) return;
        try { int n = UserData.Export(d.FileName); Status.Text = $"Αντίγραφο δεδομένων: {n} αρχεία → {d.FileName}"; Dlg.Show($"Αποθηκεύτηκαν {n} αρχεία (ρυθμίσεις, έγγραφα, ζώνες).\nΓια μεταφορά σε άλλον υπολογιστή: εγκαταστήστε την εφαρμογή και επιλέξτε «Επαναφορά δεδομένων από αντίγραφο…».", "Αντίγραφο ασφαλείας", MessageBoxButton.OK, MessageBoxImage.Information); }
        catch (Exception ex) { Dlg.Show(ex.Message, "Αντίγραφο ασφαλείας", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    void RestoreUser_Click(object s, RoutedEventArgs e)
    {
        var d = new Microsoft.Win32.OpenFileDialog { Filter = "Αντίγραφο ΕΝΦΙΑ Pro (*.zip)|*.zip", Title = "Επαναφορά δεδομένων χρήστη" };
        if (d.ShowDialog() != true) return;
        bool over = Dlg.Show("Να αντικατασταθούν τα υπάρχοντα αρχεία με αυτά του αντιγράφου;\n\nΝαι = αντικατάσταση · Όχι = διατήρηση των υπαρχόντων (προστίθενται μόνο τα νέα).", "Επαναφορά δεδομένων", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
        try { var (w, sk) = UserData.Import(d.FileName, over); Dlg.Show($"Επαναφέρθηκαν {w} αρχεία" + (sk > 0 ? $", παραλείφθηκαν {sk} (υπήρχαν ήδη)" : "") + ".\nΕπανεκκινήστε την εφαρμογή για να φορτωθούν οι ρυθμίσεις.", "Επαναφορά δεδομένων", MessageBoxButton.OK, MessageBoxImage.Information); }
        catch (Exception ex) { Dlg.Show(ex.Message, "Επαναφορά δεδομένων", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    void ZoneTables_Click(object s, RoutedEventArgs e)
    {
        if (lastZone == null || (lastZone.PinakesUrl == "" && lastZone.CommercialUrl == "")) { Dlg.Show("Δεν υπάρχει πρόσφατη αναζήτηση ζώνης από τον χάρτη ΑΑΔΕ. Επιλέξτε ακίνητο με συντεταγμένες και πατήστε «Τιμή ζώνης».", "Πίνακες ζώνης", MessageBoxButton.OK, MessageBoxImage.Information); return; }
        if (!Ui.IsWebLink(lastZone.PinakesUrl != "" ? lastZone.PinakesUrl : lastZone.CommercialUrl, out var link)) { Dlg.Show("Ο σύνδεσμος των πινάκων δεν είναι διεύθυνση ιστού.", "Πίνακες ζώνης", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(link!.AbsoluteUri) { UseShellExecute = true }); }
        catch (Exception ex) { Dlg.Show(ex.Message, "Πίνακες ζώνης", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    void FekDownload_Click(object s, RoutedEventArgs e) => new SourcesWindow(rules, null, true) { Owner = this }.Show();

    void Palette_Click(object? s, RoutedEventArgs? e)
    {
        var win = new CommandPalette(BuildCommands().Select(c => (c.Title, c.Hint, c.Run)).ToList()) { Owner = this };
        win.ShowDialog();
        win.Chosen?.Invoke();
    }

    /// Συντομεύσεις χωρίς Ctrl (F1, F4, F5) και πρόσθετες με Ctrl· επιστρέφει true αν χειρίστηκε το πλήκτρο.
    bool ExtraShortcuts(KeyEventArgs e)
    {
        bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0, shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
        bool inText = Keyboard.FocusedElement is System.Windows.Controls.Primitives.TextBoxBase;
        switch (e.Key)
        {
            case Key.F1 when !ctrl: About_Click(this, new RoutedEventArgs()); return true;
            case Key.F4 when !ctrl: ToggleForm_Click(this, new RoutedEventArgs()); return true;
            case Key.F5 when !ctrl: MenuCalc_Click(this, new RoutedEventArgs()); return true;
            case Key.K when ctrl: Palette_Click(this, null); return true;
            case Key.D when ctrl && !inText: Duplicate_Click(this, null); return true;
            case Key.R when ctrl && !inText: Report_Click(this, null); return true;
            case Key.M when ctrl: MenuToggle_Click(this, null); return true;
            case Key.P when ctrl && !shift: E9Print_Click(this, new RoutedEventArgs()); return true;
            case Key.E when ctrl && !shift: E9_Click(this, new RoutedEventArgs()); return true;
            case Key.E when ctrl && shift: E9Check_Click(this, new RoutedEventArgs()); return true;
            case Key.N when ctrl && shift: MenuAddProp_Click(this, new RoutedEventArgs()); return true;
            case Key.B when ctrl && !inText: Collapse_Click(this, new RoutedEventArgs()); return true;
            case Key.T when ctrl && !inText: Theme_Click(this, new RoutedEventArgs()); return true;
            case Key.Delete when ctrl && !inText: Remove_Click(this, new RoutedEventArgs()); return true;
        }
        return false;
    }
}

/// Παλέτα εντολών: πληκτρολογήστε μέρος του ονόματος (χωρίς τόνους/κεφαλαία) και πατήστε Enter.
public class CommandPalette : Window
{
    readonly List<(string Title, string Hint, Action Run)> all; readonly ListBox list = new(); readonly TextBox box = new();
    public Action? Chosen { get; private set; }

    public CommandPalette(List<(string Title, string Hint, Action Run)> commands)
    {
        all = commands; Title = "Παλέτα εντολών"; Width = 560; Height = 420; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; FontSize = 14;
        SetResourceReference(BackgroundProperty, "BgBrush"); SetResourceReference(ForegroundProperty, "FgBrush");
        var dock = new DockPanel { Margin = new Thickness(12) };
        var hint = new TextBlock { Text = "Πληκτρολογήστε μια λειτουργία… (↑↓ επιλογή, Enter εκτέλεση, Esc κλείσιμο)", Margin = new Thickness(2, 0, 0, 6), TextWrapping = TextWrapping.Wrap };
        Ui.Muted(hint); DockPanel.SetDock(hint, Dock.Top); dock.Children.Add(hint);
        DockPanel.SetDock(box, Dock.Top); box.Margin = new Thickness(0, 0, 0, 8); dock.Children.Add(box);
        list.SetResourceReference(BackgroundProperty, "CardBrush"); dock.Children.Add(list); Content = dock;
        System.Windows.Automation.AutomationProperties.SetName(box, "Αναζήτηση εντολής");
        System.Windows.Automation.AutomationProperties.SetName(list, "Αποτελέσματα εντολών");
        box.TextChanged += (_, _) => Refresh(); box.PreviewKeyDown += Box_Key;
        list.MouseDoubleClick += (_, e) =>
        {
            if (e.OriginalSource is DependencyObject origin && ItemsControl.ContainerFromElement(list, origin) is ListBoxItem item && item.IsSelected) Run();
        };
        list.PreviewKeyDown += (_, e) => { if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None) { Run(); e.Handled = true; } };
        Loaded += (_, _) => { Refresh(); box.Focus(); };
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { Close(); e.Handled = true; } };
    }

    void Refresh()
    {
        var words = E9Excel.Caps(box.Text).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var hits = all.Where(c => words.All(w => E9Excel.Caps(c.Title).Contains(w))).ToList();
        list.ItemsSource = hits.Select(c => new ListBoxItem { Content = c.Hint == "" ? c.Title : $"{c.Title}      [{c.Hint}]", Tag = c.Run }).ToList();
        if (hits.Count > 0) list.SelectedIndex = 0;
    }

    void Box_Key(object s, KeyEventArgs e)
    {
        if (e.Key == Key.Down && list.SelectedIndex < list.Items.Count - 1) { list.SelectedIndex++; list.ScrollIntoView(list.SelectedItem); e.Handled = true; }
        else if (e.Key == Key.Up && list.SelectedIndex > 0) { list.SelectedIndex--; list.ScrollIntoView(list.SelectedItem); e.Handled = true; }
        else if (e.Key == Key.Enter) { Run(); e.Handled = true; }
    }

    void Run() { if (list.SelectedItem is ListBoxItem it && it.Tag is Action a) { Chosen = a; Close(); } }
}
