using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using EnfiaPro.Models;
using EnfiaPro.Services;
using Microsoft.Win32;
namespace EnfiaPro;

// Φάκελος πελάτη (.enfia), αλλαγές, αναίρεση/επανάληψη, drag & drop, δείκτης αναμονής, στήλες πίνακα στα ελληνικά
public partial class MainWindow
{
    static readonly string AutoSavePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EnfiaPro", "autosave.enfia");
    string? currentPath; bool dirty, restoring;
    readonly Stack<string> undo = new(), redo = new();
    readonly ObservableCollection<E9Declaration> e9Years = new();
    readonly List<Scenario> scenarios = new();
    readonly List<AuditEntry> audit = new();
    string? projectPassword;   // μόνο στη μνήμη· ποτέ στον δίσκο ή στις ρυθμίσεις

    /// Αντικαθιστά ή προσθέτει γραμμές στη λίστα εργασίας (από την οθόνη «Ε9 ανά έτος»).
    void SetWorking(IEnumerable<PropertyItem> items, bool replace)
    {
        PushUndo();
        if (replace) { restoring = true; props.Clear(); restoring = false; }
        foreach (var p in items) props.Add(p);
        MarkDirty();
    }
    readonly DispatcherTimer autoTimer = new() { Interval = TimeSpan.FromMinutes(2) };

    void InitProject()
    {
        E9Kind.ItemsSource = E9Codes.DeclarationKind.Select(k => k.Label).ToList(); E9Kind.SelectedIndex = 0;
        props.CollectionChanged += Props_CollectionChanged;
        autoTimer.Tick += (_, _) => AutoSave(); autoTimer.Start();
    }

    // ---------- Παρακολούθηση αλλαγών ----------
    void Props_CollectionChanged(object? s, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems != null) foreach (PropertyItem p in e.NewItems) p.PropertyChanged += Item_Changed;
        if (e.OldItems != null) foreach (PropertyItem p in e.OldItems) p.PropertyChanged -= Item_Changed;
        MarkDirty();
    }
    void Item_Changed(object? s, PropertyChangedEventArgs e) => MarkDirty();
    void Meta_Changed(object s, RoutedEventArgs e) { if (IsLoaded) { MarkHouseholdInput(); MarkDirty(); } }
    void MarkDirty() { if (restoring) return; dirty = true; UpdateTitle(); }
    void UpdateTitle() =>
        Title = $"ΕΝΦΙΑ Pro  v{AppSettings.Version}  —  {(currentPath == null ? "Χωρίς τίτλο" : Path.GetFileName(currentPath))}{(dirty ? " *" : "")}";

    ProjectData Capture() => new()
    {
        RulesVersion = rules.Version, TaxYear = Year, Owner = OwnerBox.Text.Trim(), Afm = AfmBox.Text.Trim(),
        Properties = props.ToList(), Household = ReadHousehold(), E9 = ReadE9Header(), E9Declarations = e9Years.ToList(),
        Scenarios = scenarios.ToList(), Audit = audit.ToList()
    };
    E9Header ReadE9Header() => new()
    {
        Doy = E9Doy.Text.Trim(), Year = E9Year.Text.Trim(), Kind = E9Kind.SelectedItem as string ?? "Αρχική", Name = E9Name.Text.Trim(), Patronymic = E9Patr.Text.Trim(),
        LegalType = E9Legal.Text.Trim(), Notes = E9Notes.Text.Trim(), RepCapacity = E9RepCap.Text.Trim(), RepAfm = E9RepAfm.Text.Trim(), RepSurname = E9RepSur.Text.Trim(),
        RepName = E9RepName.Text.Trim(), RepPatronymic = E9RepPatr.Text.Trim(), RepId = E9RepId.Text.Trim()
    };
    void ApplyE9Header(E9Header h)
    {
        E9Doy.Text = h.Doy; E9Year.Text = h.Year; E9Kind.SelectedItem = h.Kind; if (E9Kind.SelectedItem == null) E9Kind.SelectedIndex = 0; E9Name.Text = h.Name; E9Patr.Text = h.Patronymic;
        E9Legal.Text = h.LegalType; E9Notes.Text = h.Notes; E9RepCap.Text = h.RepCapacity; E9RepAfm.Text = h.RepAfm; E9RepSur.Text = h.RepSurname;
        E9RepName.Text = h.RepName; E9RepPatr.Text = h.RepPatronymic; E9RepId.Text = h.RepId;
    }
    void E9Kind_Changed(object s, SelectionChangedEventArgs e) { if (IsLoaded) MarkDirty(); }

    static decimal Dec(string t) => Services.GreekNumber.Parse(t);
    bool HouseholdInputValid => !string.IsNullOrWhiteSpace(HhIncome.Text) && GreekNumber.IsValidInput(HhIncome.Text)
        && GreekNumber.IsValidInput(HhChildren.Text, integer: true) && GreekNumber.IsValidInput(HhOther.Text, integer: true);
    void MarkHouseholdInput()
    {
        foreach (var (box, ok) in new[] { (HhIncome, !string.IsNullOrWhiteSpace(HhIncome.Text) && GreekNumber.IsValidInput(HhIncome.Text)),
            (HhChildren, GreekNumber.IsValidInput(HhChildren.Text, integer: true)), (HhOther, GreekNumber.IsValidInput(HhOther.Text, integer: true)) })
        {
            if (ok || HhUse.IsChecked != true) { box.ClearValue(Control.BorderBrushProperty); box.ClearValue(FrameworkElement.ToolTipProperty); continue; }
            box.BorderBrush = System.Windows.Media.Brushes.Red; box.ToolTip = "Μη έγκυρος αριθμός. Η μείωση χαμηλού εισοδήματος δεν εφαρμόζεται.";
            Status.Text = "⚠ Διορθώστε τα στοιχεία νοικοκυριού· η μείωση χαμηλού εισοδήματος δεν εφαρμόζεται.";
        }
    }
    HouseholdInfo ReadHousehold() => new()
    {
        EntityKind = Math.Max(0, HhEntity.SelectedIndex), Provided = HhUse.IsChecked == true && HouseholdInputValid, FamilyIncome = Dec(HhIncome.Text), Married = HhMarried.IsChecked == true,
        Children = (int)Dec(HhChildren.Text), OtherDependents = (int)Dec(HhOther.Text), Disability80 = HhDisab.IsChecked == true, TaxResident = HhResident.IsChecked == true
    };
    void ApplyHousehold(HouseholdInfo h)
    {
        HhEntity.SelectedIndex = Math.Clamp(h.EntityKind, 0, 2); HhUse.IsChecked = h.Provided; HhIncome.Text = GreekNumber.Format(h.FamilyIncome); HhMarried.IsChecked = h.Married;
        HhChildren.Text = h.Children.ToString(); HhOther.Text = h.OtherDependents.ToString(); HhDisab.IsChecked = h.Disability80; HhResident.IsChecked = h.TaxResident;
    }
    string Snapshot() => ProjectFile.Serialize(new ProjectData { Properties = props.ToList() });

    // ---------- Αναίρεση / επανάληψη (στιγμιότυπα της λίστας ακινήτων) ----------
    void PushUndo()
    {
        if (restoring) return;
        var snap = Snapshot();
        if (undo.Count == 0 || undo.Peek() != snap) undo.Push(snap);
        TrimUndo(undo);
        redo.Clear();
    }
    /// Έως 100 βήματα και περίπου 20 εκατ. χαρακτήρες συνολικά (τουλάχιστον 5 βήματα πάντα).
    internal static void TrimUndo(Stack<string> history, int maxSteps = 100, long maxChars = 20_000_000)
    {
        long total = 0; int keep = 0;
        foreach (var s in history) { total += s.Length; if (keep >= maxSteps || (keep >= 5 && total > maxChars)) break; keep++; }
        if (keep == history.Count) return;
        var newest = history.Take(keep).Reverse().ToList(); history.Clear(); foreach (var s in newest) history.Push(s);
    }
    void Restore(string snap)
    {
        restoring = true;
        try { props.Clear(); foreach (var p in ProjectFile.Deserialize(snap).Properties) props.Add(p); }
        finally { restoring = false; }
        dirty = true; UpdateTitle();
    }
    void Undo_Click(object? s, RoutedEventArgs? e)
    {
        Grid.CommitEdit(DataGridEditingUnit.Row, true);
        if (undo.Count == 0) { Status.Text = "Δεν υπάρχει τίποτα για αναίρεση."; return; }
        redo.Push(Snapshot()); Restore(undo.Pop()); Status.Text = "Αναίρεση.";
    }
    void Redo_Click(object? s, RoutedEventArgs? e)
    {
        if (redo.Count == 0) { Status.Text = "Δεν υπάρχει τίποτα για επανάληψη."; return; }
        undo.Push(Snapshot()); Restore(redo.Pop()); Status.Text = "Επανάληψη.";
    }
    void Grid_BeginningEdit(object? s, DataGridBeginningEditEventArgs e) => PushUndo();

    // ---------- Νέο / Άνοιγμα / Αποθήκευση ----------
    bool ConfirmDiscard()
    {
        if (!dirty) return true;
        var r = Dlg.Show("Υπάρχουν μη αποθηκευμένες αλλαγές. Θέλετε να αποθηκευτούν;", "ΕΝΦΙΑ Pro", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
        return r switch { MessageBoxResult.Yes => SaveCurrent(false), MessageBoxResult.No => true, _ => false };
    }

    void New_Click(object s, RoutedEventArgs e)
    {
        if (!ConfirmDiscard()) return;
        restoring = true;
        try
        {
            props.Clear(); e9Years.Clear(); scenarios.Clear(); audit.Clear(); projectPassword = null;
            OwnerBox.Text = AfmBox.Text = "";
            YearBox.Text = cfg.DefaultYear.ToString();
            ApplyHousehold(new HouseholdInfo());
            ApplyE9Header(new E9Header());
            Output.Clear();
        }
        finally { restoring = false; }
        undo.Clear(); redo.Clear(); currentPath = null; dirty = false;
        RefreshFolderView(); UpdateTitle(); Status.Text = "Νέος φάκελος.";
    }
    void Open_Click(object s, RoutedEventArgs e)
    {
        if (!ConfirmDiscard()) return;
        var d = new OpenFileDialog { Filter = "Φάκελος πελάτη ΕΝΦΙΑ Pro (*.enfia)|*.enfia|Όλα τα αρχεία|*.*" };
        if (d.ShowDialog() == true) OpenFile(d.FileName);
    }
    bool OpenFile(string path)
    {
        try
        {
            string? password = null; ProjectData data;
            if (ProjectCrypto.IsEncrypted(File.ReadAllText(path)))
            {
                while (true)
                {
                    password = PasswordWindow.Ask(this, "Κωδικός φακέλου", $"Ο φάκελος «{Path.GetFileName(path)}» προστατεύεται με κωδικό.", false);
                    if (password == null) return false;
                    try { data = ProjectFile.Load(path, password); break; }
                    catch (System.Security.Cryptography.CryptographicException ex) { Dlg.Show(ex.Message, "ΕΝΦΙΑ Pro", MessageBoxButton.OK, MessageBoxImage.Warning); }
                }
            }
            else data = ProjectFile.Load(path);
            restoring = true;
            try
            {
                props.Clear(); foreach (var p in data.Properties) props.Add(p);
                YearBox.Text = data.TaxYear.ToString(); OwnerBox.Text = data.Owner; AfmBox.Text = data.Afm;
                ApplyHousehold(data.Household); ApplyE9Header(data.E9);
                e9Years.Clear(); foreach (var d9 in data.E9Declarations) e9Years.Add(d9);
                scenarios.Clear(); scenarios.AddRange(data.Scenarios); audit.Clear(); audit.AddRange(data.Audit);
                projectPassword = password;
                Output.Clear();
            }
            finally { restoring = false; }
            undo.Clear(); redo.Clear(); currentPath = path; dirty = false;
            if (!path.Equals(AutoSavePath, StringComparison.OrdinalIgnoreCase)) { cfg.AddRecent(path); try { cfg.Save(); } catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Recent files settings: " + ex.Message); } }
            RefreshFolderView(); UpdateTitle();
            Status.Text = $"Άνοιξε το «{Path.GetFileName(path)}» ({props.Count} ακίνητα)." +
                (data.RulesVersion != rules.Version && data.RulesVersion != "" ? $" ⚠ Αποθηκεύτηκε με κανόνες {data.RulesVersion}, τώρα ισχύουν {rules.Version}." : "");
            return true;
        }
        catch (Exception ex) { restoring = false; Dlg.Show("Αδυναμία ανοίγματος: " + ex.Message, "ΕΝΦΙΑ Pro", MessageBoxButton.OK, MessageBoxImage.Warning); return false; }
    }
    void RefreshFolderView()
    {
        var page = navFull.Keys.FirstOrDefault(rb => rb.IsChecked == true)?.Tag as string ?? "dash";
        Show(page);
    }
    void Save_Click(object s, RoutedEventArgs e) => SaveCurrent(false);
    void SaveAs_Click(object s, RoutedEventArgs e) => SaveCurrent(true);
    bool SaveCurrent(bool saveAs)
    {
        Grid.CommitEdit(DataGridEditingUnit.Row, true);
        var path = currentPath;
        if (saveAs || path == null)
        {
            var d = new SaveFileDialog { Filter = "Φάκελος πελάτη ΕΝΦΙΑ Pro (*.enfia)|*.enfia", DefaultExt = ".enfia", FileName = path == null ? "Πελάτης.enfia" : Path.GetFileName(path) };
            if (d.ShowDialog() != true) return false; path = d.FileName;
        }
        try
        {
            ProjectFile.Save(path, Capture(), projectPassword); currentPath = path; dirty = false; cfg.AddRecent(path); cfg.Save(); UpdateTitle();
            try { if (File.Exists(AutoSavePath)) File.Delete(AutoSavePath); } catch { }
            Status.Text = $"Αποθηκεύτηκε: {path}"; return true;
        }
        catch (Exception ex) { Dlg.Show("Αδυναμία αποθήκευσης: " + ex.Message, "ΕΝΦΙΑ Pro", MessageBoxButton.OK, MessageBoxImage.Warning); return false; }
    }
    void Recent_Click(object s, RoutedEventArgs e)
    {
        var m = new ContextMenu();
        foreach (var f in cfg.RecentFiles.Where(File.Exists))
        { var mi = new MenuItem { Header = f }; var path = f; mi.Click += (_, _) => { if (ConfirmDiscard()) OpenFile(path); }; m.Items.Add(mi); }
        if (m.Items.Count == 0) m.Items.Add(new MenuItem { Header = "(κανένα πρόσφατο αρχείο)", IsEnabled = false });
        m.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint; m.IsOpen = true;
    }

    // ---------- Αυτόματο αντίγραφο ασφαλείας ----------
    void AutoSave()
    {
        if (dirty && cfg.AutoSaveToFile && currentPath != null && !restoring)
        {   // αυτόματη αποθήκευση στο ίδιο το αρχείο (προαιρετική)
            try { ProjectFile.Save(currentPath, Capture(), projectPassword); dirty = false; UpdateTitle(); Status.Text = $"Αυτόματη αποθήκευση {DateTime.Now:HH:mm}: {currentPath}"; try { if (File.Exists(AutoSavePath)) File.Delete(AutoSavePath); } catch { } return; }
            catch (Exception ex) { Status.Text = "Η αυτόματη αποθήκευση στο αρχείο απέτυχε: " + ex.Message; }
        }
        if (!dirty || !cfg.AutoSave || restoring) return;
        try { Directory.CreateDirectory(Path.GetDirectoryName(AutoSavePath)!); ProjectFile.Save(AutoSavePath, Capture(), projectPassword); } catch (Exception ex) { Status.Text = "Το αυτόματο αντίγραφο ασφαλείας απέτυχε: " + ex.Message; }
    }
    void OfferRecovery()
    {
        if (!File.Exists(AutoSavePath)) return;
        if (Dlg.Show("Βρέθηκε αυτόματο αντίγραφο ασφαλείας από προηγούμενη συνεδρία που δεν αποθηκεύτηκε. Επαναφορά;", "ΕΝΦΙΑ Pro", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
        { if (OpenFile(AutoSavePath)) { currentPath = null; dirty = true; RefreshFolderView(); UpdateTitle(); } }
        else try { File.Delete(AutoSavePath); } catch { }
    }
    void Window_Closing(object? s, CancelEventArgs e)
    {
        if (!ConfirmDiscard()) { e.Cancel = true; return; }
        try
        {   // μνήμη θέσης/μεγέθους παραθύρου
            cfg.WinMax = WindowState == WindowState.Maximized; var b = RestoreBounds;
            if (b.Width > 300 && b.Height > 300) { cfg.WinW = b.Width; cfg.WinH = b.Height; cfg.WinL = b.Left; cfg.WinT = b.Top; }
            cfg.Save();
        } catch { }
        try { if (File.Exists(AutoSavePath)) File.Delete(AutoSavePath); } catch { }
    }

    // ---------- Συντομεύσεις και drag & drop ----------
    // Exact local gestures only: never consume AltGr, Alt, Windows or undeclared Shift combinations.
    internal static bool IsApplicationShortcut(Key key, ModifierKeys modifiers, bool inEditor)
    {
        if (inEditor)
            return key == Key.S && (modifiers == ModifierKeys.Control || modifiers == (ModifierKeys.Control | ModifierKeys.Shift));
        return modifiers switch
        {
            ModifierKeys.None => key is Key.F1 or Key.F4 or Key.F5,
            ModifierKeys.Control => key is >= Key.D1 and <= Key.D8 or Key.OemComma or Key.S or Key.O or Key.N or Key.Z or Key.Y or Key.K or Key.D or Key.R or Key.M or Key.P or Key.E or Key.B or Key.T or Key.Delete,
            ModifierKeys.Control | ModifierKeys.Shift => key is Key.S or Key.E or Key.N,
            _ => false
        };
    }

    void Window_KeyDown(object s, KeyEventArgs e)
    {
        if (e.Handled || !IsActive) return;
        bool inEditor = Keyboard.FocusedElement is System.Windows.Controls.Primitives.TextBoxBase or PasswordBox or ComboBox;
        if (!IsApplicationShortcut(e.Key, Keyboard.Modifiers, inEditor)) return;
        if (e.IsRepeat) { e.Handled = true; return; }
        if (ExtraShortcuts(e)) { e.Handled = true; return; }
        if ((Keyboard.Modifiers & ModifierKeys.Control) == 0) return;
        bool inText = Keyboard.FocusedElement is System.Windows.Controls.Primitives.TextBoxBase;
        switch (e.Key)
        {
            case >= Key.D1 and <= Key.D8: if (NavShortcut(e.Key)) e.Handled = true; break;
            case Key.OemComma: Settings_Click(this, new RoutedEventArgs()); e.Handled = true; break;
            case Key.S: if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0) SaveAs_Click(this, null!); else Save_Click(this, null!); e.Handled = true; break;
            case Key.O: Open_Click(this, null!); e.Handled = true; break;
            case Key.N: New_Click(this, null!); e.Handled = true; break;
            case Key.Z when !inText: Undo_Click(this, null); e.Handled = true; break;
            case Key.Y when !inText: Redo_Click(this, null); e.Handled = true; break;
        }
    }

    /// Αρχείο .enfia ανοίγει φάκελο· αρχείο .csv/.txt φορτώνεται ως τοπογραφικό στο επιλεγμένο ακίνητο (ή σε νέο)· αρχείο .pdf εισάγεται στη βιβλιοθήκη εγγράφων.
    void Window_Drop(object s, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] files || files.Length == 0) return;
        var f = files[0]; var ext = Path.GetExtension(f).ToLowerInvariant();
        if (ext == ProjectFile.Extension) { if (ConfirmDiscard()) OpenFile(f); }
        else if (ext is ".csv" or ".txt" or ".dxf" or ".geojson" or ".json" or ".kml")
        {
            Navigate("props");
            PushUndo();
            if (Grid.SelectedItem is not PropertyItem p) { p = new PropertyItem { Description = Path.GetFileNameWithoutExtension(f) }; props.Add(p); Grid.SelectedItem = p; }
            LoadTopo(p, f);
        }
        else if (ext == ".pdf")
        {   // PDF (ΦΕΚ, εγκύκλιος, απόφαση): εισαγωγή στη βιβλιοθήκη εγγράφων εκτός σύνδεσης και άνοιγμα για έλεγχο/διόρθωση
            var pdfs = files.Where(x => Path.GetExtension(x).Equals(".pdf", StringComparison.OrdinalIgnoreCase)).ToList();
            Status.Text = "Εισαγωγή PDF στη βιβλιοθήκη εγγράφων… (τα σκαναρισμένα ΦΕΚ διαβάζονται με OCR – μπορεί να πάρει λίγα λεπτά)";
            OcrService.Progress = new Progress<string>(m => Status.Text = m);
            _ = Task.Run(() => { var errors = DocLibrary.ImportPdfFiles(pdfs, out var l); return (Errors: errors, Last: l); }).ContinueWith(t => Dispatcher.Invoke(() =>
            {
                OcrService.Progress = null;
                var errors = t.IsCompletedSuccessfully ? t.Result.Errors : new() { t.Exception?.GetBaseException().Message ?? "" }; var last = t.IsCompletedSuccessfully ? t.Result.Last : null;
                Status.Text = errors.Count == 0 ? "Το PDF εισήχθη στη βιβλιοθήκη εγγράφων (Νομικές πηγές)." : $"Δεν εισήχθησαν {errors.Count} από {pdfs.Count} PDF.";
                if (errors.Count > 0) Dlg.Show(string.Join(Environment.NewLine, errors), "Εισαγωγή PDF", MessageBoxButton.OK, MessageBoxImage.Warning);
                if (last != null) new SourcesWindow(rules, last) { Owner = this }.Show();
            }));
        }
        else Status.Text = "Μη υποστηριζόμενος τύπος αρχείου. Υποστηρίζονται .enfia (φάκελος), τοπογραφικό (.csv/.txt/.dxf/.geojson) και PDF εγγράφων (εισαγωγή στις Νομικές πηγές).";
    }

    // ---------- Δείκτης αναμονής για αργές ενέργειες ----------
    void Work(string message, Action a)
    {
        Status.Text = message; Busy.Visibility = Visibility.Visible; Mouse.OverrideCursor = Cursors.Wait;
        try { Dispatcher.Invoke(() => { }, DispatcherPriority.Render); a(); }
        finally { Busy.Visibility = Visibility.Collapsed; Mouse.OverrideCursor = null; }
    }

    // ---------- Πίνακας ακινήτων: ελληνικές επικεφαλίδες και λίστες επιλογής ----------
    static readonly Dictionary<string, string> Headers = new()
    {
        ["Description"] = "Περιγραφή", ["Kind"] = "Είδος", ["Area"] = "Εμβαδόν (τ.μ.)", ["AuxArea"] = "Βοηθ. χώροι (τ.μ.)",
        ["ZonePrice"] = "Τιμή ζώνης (€/τ.μ.)", ["UnitValue"] = "Αξία οικοπέδου (€/τ.μ.)", ["BuildYear"] = "Έτος κατασκευής",
        ["Floor"] = "Όροφος", ["Frontage"] = "Πρόσοψη", ["OwnershipPct"] = "Ποσοστό κυριότητας (%)", ["Insured"] = "Ασφαλισμένο",
        ["LandClass"] = "Κατηγορία γης", ["Region"] = "Περιφέρεια", ["Unit"] = "Νομός / Δ.Ε.", ["Municipality"] = "Δήμος", ["Community"] = "Κοινότητα",
        ["ObjectiveValue"] = "Αντικειμενική αξία (€)", ["CommercialValue"] = "Εμπορική αξία (€)", ["IsMainResidence"] = "Κύρια κατοικία",
        ["ZoneTransition"] = "Μεταβατική ζώνη 2022–24 (ήταν ζώνη 1/3 την 1.1.2021)", ["VacantUnpowered"] = "Κενό/μη ηλεκτροδοτούμενο (μείωση 20%, μόνο ΕΝΦΙΑ 2014–15)", ["SmallVillage"] = "Οικισμός ≤1.500 κατ. (≤1.700 παραμεθόριος)", ["SmallVillage2027"] = "Οικισμός 1.501–2.000 κατ. (1.701–2.200): απαλλαγή από 2027", ["Unfinished"] = "Ημιτελές κτίσμα", ["Exempt"] = "Απαλλαγή (άρθρα 10/17 ΚΦΠ)", ["PartialBan"] = "Μερική απαγόρευση χρήσης", ["SpecialBuilding"] = "Ειδικό κτήριο (άρθρο 11 παρ.1γ)", ["BusinessOwnUse"] = "Νομ. πρόσωπο: ιδιοχρήση για επιχείρηση (1‰)", ["AgriculturalUse"] = "Ειδικό κτήριο αγροτικής χρήσης (φόρος 0)", ["CreditSurcharge"] = "Πιστωτικό ίδρυμα/servicer (+100%, Ενότ. ΣΤ΄)", ["LeasedSixMonths"] = "Μισθωμένο ≥6 μήνες (εξαίρεση από ΣΤ΄)", ["FieldBaseValue"] = "Γήπεδο: Α.Β.Α. (€/τ.μ.)", ["FieldUsage"] = "Γήπεδο: χρήση", ["HouseOnField"] = "Γήπεδο: κατοικία", ["CoordX"] = "ΕΓΣΑ87 Ε (X)", ["CoordY"] = "ΕΓΣΑ87 Β (Y)"
    };
    internal static readonly Dictionary<string, Dictionary<string, string>> Choices = new()
    {
        ["Kind"] = new() { ["Building"] = "Κτίσμα", ["Land"] = "Οικόπεδο", ["Field"] = "Γήπεδο (Πίνακας 2)" },
        ["PartialBan"] = new() { ["None"] = "Όχι", ["PartialOutsidePlan"] = "Μερική – εκτός σχεδίου (−30%)", ["PartialInsidePlan"] = "Μερική – εντός σχεδίου (−60%)", ["Full"] = "Πλήρης – απαλλάσσεται (άρθρο 10 παρ.2)" },
        ["FieldUsage"] = new() { ["Cultivation"] = "Καλλιέργειες (×2)", ["Forest"] = "Δάσος (×0,1)", ["Pasture"] = "Βοσκότοπος (×0,5)", ["Mine"] = "Μεταλλείο/λατομείο (×5)", ["Outdoor"] = "Υπαίθρια έκθεση/στάθμευση (×8)" },
        ["HouseOnField"] = new() { ["None"] = "Χωρίς κατοικία", ["WithHouse"] = "Με κατοικία (×5)", ["WithHouseExempt"] = "Με κατοικία <150 τ.μ. χωρίς άλλη κατοικία (δεν εφαρμόζεται ×5)" },
        ["Floor"] = new() { ["Basement"] = "Υπόγειο", ["Ground1"] = "Ισόγειο / 1ος", ["F2_3"] = "2ος–3ος", ["F4_5"] = "4ος–5ος", ["F6Plus"] = "6ος και άνω", ["Detached"] = "Μονοκατοικία" },
        ["Frontage"] = new() { ["None"] = "Καμία", ["One"] = "Μία πρόσοψη", ["TwoPlus"] = "Δύο ή περισσότερες" },
        ["LandClass"] = new() { ["ArtioInside"] = "Άρτιο εντός σχεδίου/οικισμού", ["ArtioOutside"] = "Άρτιο εκτός σχεδίου", ["AnartioInside"] = "Μη άρτιο εντός σχεδίου/οικισμού", ["AnartioOutside"] = "Μη άρτιο εκτός σχεδίου" }
    };
    static readonly Dictionary<string, Type> EnumTypes = new() { ["Kind"] = typeof(PropKind), ["Floor"] = typeof(FloorKind), ["Frontage"] = typeof(Frontage), ["LandClass"] = typeof(LandClass), ["PartialBan"] = typeof(UseBan), ["FieldUsage"] = typeof(FieldUse), ["HouseOnField"] = typeof(FieldHouse) };
    void Grid_AutoGeneratingColumn(object? s, DataGridAutoGeneratingColumnEventArgs e)
    {
        var name = e.PropertyName;
        if (name is "TopoVertices" or "TopoPoints" or "Evidence") { e.Cancel = true; return; }
        if (Choices.TryGetValue(name, out var map))
        {
            e.Column = new DataGridComboBoxColumn
            {
                Header = Headers[name], ItemsSource = map.ToList(), SelectedValuePath = "Key", DisplayMemberPath = "Value",
                SelectedValueBinding = new Binding(name) { Converter = EnumKeyConverter.Instance, ConverterParameter = EnumTypes[name], Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged }
            };
            return;
        }
        if (CodeChoices.TryGetValue(name, out var list))
        {
            e.Column = new DataGridComboBoxColumn
            {
                Header = Headers9[name], SelectedValuePath = "Key", DisplayMemberPath = "Value",
                ItemsSource = list.Select(x => new KeyValuePair<string, string>(x.Code, x.Code == "" ? "—" : x.Code + " – " + x.Label)).ToList(),
                SelectedValueBinding = new Binding(name) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged, TargetNullValue = "" }
            };
            e.Column.MinWidth = 120; return;
        }
        if (Headers.TryGetValue(name, out var h) || Headers9.TryGetValue(name, out h)) e.Column.Header = h;
        if (e.Column is DataGridTextColumn { Binding: Binding number } && GreekNumberConverter.Handles(e.PropertyType)) number.Converter = GreekNumberConverter.Instance;
        e.Column.MinWidth = 90;
    }

    // Πεδία Ε9: επικεφαλίδες με τον αριθμό στήλης του εντύπου και λίστες κωδικών
    static readonly Dictionary<string, string> Headers9 = new()
    {
        ["Atak"] = "ΑΤΑΚ (1)", ["Kaek"] = "ΚΑΕΚ (27)", ["Street"] = "Οδός - αριθμός / θέση (5)", ["PostalCode"] = "Τ.Κ. (25)", ["Street2"] = "Λοιπός δρόμος πρόσοψης 1 (7)", ["Street3"] = "Λοιπός δρόμος πρόσοψης 2 (7)",
        ["Street4"] = "Λοιπός δρόμος πρόσοψης 3 (7)", ["BlockNumber"] = "Αρ. οικοδομικού τετραγώνου (8)", ["ApaaCode"] = "Ένδειξη ΑΠΑΑ (26)", ["CategoryCode"] = "Κατηγορία ακινήτου (9)",
        ["SpecialConditionCode"] = "Ειδικών συνθηκών (10)", ["FloorCode"] = "Όροφος Ε9 (11)", ["RightCode"] = "Είδος δικαιώματος (15/19)", ["UsufructYear"] = "Έτος γέννησης επικαρπωτή (17/21)",
        ["UsufructAfm"] = "ΑΦΜ επικαρπωτή (34/35)", ["PowerSupplyNo"] = "Αρ. παροχής ρεύματος (31)", ["SpecialCategoryCode"] = "Ειδική κατηγορία (32)", ["UseCode"] = "Χρήση (33)", ["ChangeCode"] = "Κωδικός μεταβολής (24)",
        ["FrontLength"] = "Μήκος πρόσοψης μ. (29)", ["Electrified"] = "Ηλεκτροδοτούμενο (30)",
        ["FieldRoadCode"] = "Γήπεδο: πρόσοψη σε οδό (6)", ["FieldAreaType"] = "Γήπεδο: είδος έκτασης (10-16)", ["FieldSpecialUse"] = "Γήπεδο: ειδικές χρήσεις γης (29)", ["FieldSpecialCategory"] = "Γήπεδο: ειδική κατηγορία (26)",
        ["FieldUseCode"] = "Γήπεδο: χρήση (28)", ["FieldSeaDistance"] = "Γήπεδο: απόσταση από θάλασσα μ. (7)", ["FieldBuildingsArea"] = "Γήπεδο: επιφάνεια κτισμάτων (17)", ["FieldExpropriated"] = "Γήπεδο: απαλλοτριωτέο (8)", ["FieldIrrigated"] = "Γήπεδο: αρδευόμενο (9)"
    };
    static readonly Dictionary<string, (string Code, string Label)[]> CodeChoices = new()
    {
        ["ApaaCode"] = E9Codes.Apaa, ["CategoryCode"] = E9Codes.Category, ["SpecialConditionCode"] = E9Codes.SpecialCondition, ["FloorCode"] = E9Codes.Floor, ["RightCode"] = E9Codes.Right,
        ["SpecialCategoryCode"] = E9Codes.SpecialCategory, ["UseCode"] = E9Codes.Use, ["ChangeCode"] = E9Codes.Change, ["FieldRoadCode"] = E9Codes.FieldRoad, ["FieldAreaType"] = E9Codes.FieldAreaType,
        ["FieldSpecialUse"] = E9Codes.FieldSpecialUse, ["FieldSpecialCategory"] = E9Codes.FieldSpecialCategory, ["FieldUseCode"] = E9Codes.Use
    };
}

/// Μετατρέπει enum ↔ όνομα (string) για τις στήλες επιλογής του πίνακα ακινήτων.
public class EnumKeyConverter : IValueConverter
{
    public static readonly EnumKeyConverter Instance = new();
    public object Convert(object value, Type t, object p, System.Globalization.CultureInfo c) => value?.ToString() ?? "";
    public object ConvertBack(object value, Type t, object p, System.Globalization.CultureInfo c) =>
        value is string str && p is Type et && Enum.TryParse(et, str, out var r) ? r! : Binding.DoNothing;
}
