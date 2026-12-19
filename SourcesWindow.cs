using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EnfiaPro.Services;
namespace EnfiaPro;

/// Βιβλιοθήκη εγγράφων εκτός σύνδεσης: ενσωματωμένες νομικές πηγές + έγγραφα που εισάγει ο χρήστης από PDF (ΦΕΚ, εγκύκλιοι, αποφάσεις).
/// Εισαγωγή PDF → κείμενο (PDFium) → οπτικός έλεγχος σελίδων → διόρθωση κειμένου (το πρωτότυπο φυλάσσεται) → «ελεγμένο» → αναζήτηση και αυτόματη ανάλυση.
public class SourcesWindow : Window
{
    readonly DocLibrary lib = new(); readonly Rules rules;
    readonly ListBox list = new() { Width = 360 };
    readonly TextBox text = new() { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, AcceptsReturn = true, AcceptsTab = true, FontFamily = new FontFamily("Consolas") };
    readonly TextBox find = new() { Width = 220 };
    readonly TextBlock info = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
    readonly Image img = new() { Stretch = Stretch.Uniform };
    readonly TextBlock pageInfo = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 8, 0) };
    readonly Border pdfPane = new() { Visibility = Visibility.Collapsed, BorderThickness = new Thickness(1), Margin = new Thickness(10, 0, 0, 0), Width = 520 };
    readonly Button bImport = new() { Content = "📥 Εισαγωγή PDF…" }, bFek = new() { Content = "🌐 Λήψη ΦΕΚ από Εθνικό Τυπογραφείο…" }, bCopy = new() { Content = "Αντιγραφή για επεξεργασία" }, bEdit = new() { Content = "✎ Επεξεργασία" }, bSave = new() { Content = "💾 Αποθήκευση διόρθωσης" },
        bRevert = new() { Content = "↩ Επαναφορά πρωτοτύπου" }, bVerify = new() { Content = "✓ Ελεγμένο" }, bPdf = new() { Content = "📄 Προβολή PDF" }, bAnalyze = new() { Content = "🔎 Ανάλυση εγγράφου" },
        bNums = new() { Content = "# Αριθμοί/πίνακες" }, bDraft = new() { Content = "📝 Σχέδιο κανόνων" }, bDelete = new() { Content = "🗑 Διαγραφή" };
    readonly Slider sBright = new() { Minimum = -120, Maximum = 120, Value = 0, Width = 150, TickFrequency = 10, ToolTip = "Φωτεινότητα" };
    readonly Slider sContrast = new() { Minimum = 0.5, Maximum = 4, Value = 1, Width = 150, ToolTip = "Αντίθεση" };
    readonly Slider sGamma = new() { Minimum = 0.4, Maximum = 2.5, Value = 1, Width = 150, ToolTip = "Gamma – χαμηλότερη τιμή φωτίζει τις σκιές" };
    readonly Slider sThr = new() { Minimum = 0, Maximum = 255, Value = 128, Width = 150, ToolTip = "Κατώφλι ασπρόμαυρου" };
    readonly Slider sZoom = new() { Minimum = 1, Maximum = 4, Value = 1.5, Width = 150, ToolTip = "Μεγέθυνση" };
    readonly CheckBox cBw = new() { Content = "Ασπρόμαυρο", Margin = new Thickness(0, 0, 10, 0) }, cAuto = new() { Content = "αυτόματο κατώφλι", IsChecked = true, Margin = new Thickness(0, 0, 10, 0) }, cInv = new() { Content = "Αρνητικό" };
    readonly Button bAdjReset = new() { Content = "Επαναφορά" }, bAdjAuto = new() { Content = "Αυτόματη βελτίωση" }, bOcrPage = new() { Content = "🔤 OCR σελίδας" };
    byte[]? rawBgra; int rawW, rawH; double rawScale; int rawPage = -1;
    List<LibDoc> docs = new(); LibDoc? cur; bool editing; byte[]? pdf; int page, pages, pos;

    public SourcesWindow(Rules? rules = null, string? select = null, bool fetchFek = false)
    {
        this.rules = rules ?? RulesRepository.Load();
        Title = "Νομικές πηγές και έγγραφα (εκτός σύνδεσης)"; Width = 1280; Height = 780; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SizeChanged += (_, e) => FitColumns(e.NewSize.Width);
        SetResourceReference(BackgroundProperty, "BgBrush"); SetResourceReference(ForegroundProperty, "FgBrush");
        var dock = new DockPanel { Margin = new Thickness(12) };
        var top = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        top.Children.Add(new TextBlock { Text = "Αναζήτηση στο κείμενο:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) }); top.Children.Add(find); top.Children.Add(info);
        DockPanel.SetDock(top, Dock.Top); dock.Children.Add(top);
        var bar = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        foreach (var b in new[] { bImport, bFek, bCopy, bEdit, bSave, bRevert, bVerify, bPdf, bAnalyze, bNums, bDraft, bDelete }) { b.Margin = new Thickness(0, 0, 8, 4); bar.Children.Add(b); }
        DockPanel.SetDock(bar, Dock.Top); dock.Children.Add(bar);
        var note = Ui.Muted(new TextBlock { Text = "Ενσωματωμένες πηγές: φάκελος Data\\sources (μόνο ανάγνωση). Τα έγγραφά σας αποθηκεύονται στο %APPDATA%\\EnfiaPro\\sources· το πρωτότυπο της εξαγωγής κειμένου φυλάσσεται πάντα και μπορεί να επαναφερθεί. Έλεγχος πινάκων: «Προβολή PDF» δίπλα στο κείμενο.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) });
        DockPanel.SetDock(note, Dock.Bottom); dock.Children.Add(note);
        DockPanel.SetDock(list, Dock.Left); list.Margin = new Thickness(0, 0, 10, 0); dock.Children.Add(list);
        pdfPane.SetResourceReference(Border.BorderBrushProperty, "MutedBrush");
        var pdfDock = new DockPanel();
        var nav = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(4) };
        var prev = new Button { Content = "◀" }; var next = new Button { Content = "▶" }; nav.Children.Add(prev); nav.Children.Add(pageInfo); nav.Children.Add(next);
        DockPanel.SetDock(nav, Dock.Top); pdfDock.Children.Add(nav);
        var adj = new StackPanel { Margin = new Thickness(4, 0, 4, 4) };
        StackPanel Row(string label, Slider s) { var r = new StackPanel { Orientation = Orientation.Horizontal }; r.Children.Add(new TextBlock { Text = label, Width = 86, VerticalAlignment = VerticalAlignment.Center }); r.Children.Add(s); return r; }
        adj.Children.Add(Row("Φωτεινότητα", sBright)); adj.Children.Add(Row("Αντίθεση", sContrast)); adj.Children.Add(Row("Gamma", sGamma)); adj.Children.Add(Row("Μεγέθυνση", sZoom));
        var bw = new WrapPanel { Margin = new Thickness(0, 2, 0, 2) }; bw.Children.Add(cBw); bw.Children.Add(cAuto); bw.Children.Add(cInv); adj.Children.Add(bw); adj.Children.Add(Row("Κατώφλι", sThr));
        var ab = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) }; foreach (var bt in new[] { bAdjAuto, bAdjReset, bOcrPage }) { bt.Margin = new Thickness(0, 0, 6, 4); ab.Children.Add(bt); } adj.Children.Add(ab);
        adj.Children.Add(Ui.Muted(new TextBlock { Text = "Για ξεθωριασμένα γράμματα: αυξήστε αντίθεση, μειώστε gamma ή δοκιμάστε «Ασπρόμαυρο» όπως στα παλιά φιλμ. Το «OCR σελίδας» διαβάζει την εικόνα όπως τη βλέπετε.", TextWrapping = TextWrapping.Wrap, FontSize = 11 }));
        DockPanel.SetDock(adj, Dock.Top); pdfDock.Children.Add(adj);
        foreach (var sl in new[] { sBright, sContrast, sGamma, sThr, sZoom }) sl.ValueChanged += (_, _) => { if (pdfPane.IsVisible) QueueRender(); };
        foreach (var cb in new[] { cBw, cAuto, cInv }) { cb.Checked += (_, _) => QueueRender(); cb.Unchecked += (_, _) => QueueRender(); }
        bAdjReset.Click += (_, _) => ResetAdjust(); bAdjAuto.Click += (_, _) => AutoAdjust(); bOcrPage.Click += async (_, _) => await OcrCurrentPage();
        pdfDock.Children.Add(new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = img }); pdfPane.Child = pdfDock;
        DockPanel.SetDock(pdfPane, Dock.Right); dock.Children.Add(pdfPane);
        dock.Children.Add(text); Content = dock;

        list.SelectionChanged += (_, _) => { if (list.SelectedItem is ListBoxItem li && li.Tag is LibDoc d) Select(d); };
        find.KeyDown += (_, e) => { if (e.Key == Key.Enter) Next(); };
        bImport.Click += async (_, _) => await OneImport(Import); bFek.Click += async (_, _) => await OneImport(FetchFek); bCopy.Click += (_, _) => CopyBuiltIn(); bEdit.Click += (_, _) => ToggleEdit(); bSave.Click += (_, _) => SaveEdit();
        bRevert.Click += (_, _) => Revert(); bVerify.Click += (_, _) => ToggleVerified(); bPdf.Click += (_, _) => TogglePdf();
        bAnalyze.Click += (_, _) => { if (cur == null) return; var map = this.rules.LawWatch?.ArticleMap ?? new List<ArticleMapEntry>(); ShowResult("Ανάλυση εγγράφου", DocLibrary.Analyze(text.Text, map)); };
        bNums.Click += (_, _) => ShowResult("Αριθμοί και πίνακες του κειμένου", cur == null ? "" : "Γραμμές του κειμένου με ποσά/ποσοστά – ελέγξτε τις με το PDF (προβολή σελίδων) πριν στηριχθείτε σε αυτές.\n\n" + string.Join("\n", DocLibrary.NumericLines(text.Text).Select(x => $"{x.Line,5}: {x.Text}")));
        bDraft.Click += (_, _) => Draft(); bDelete.Click += (_, _) => Delete();
        prev.Click += (_, _) => { if (page > 0) { page--; Render(); } }; next.Click += (_, _) => { if (page < pages - 1) { page++; Render(); } };
        Reload(select); if (fetchFek) Loaded += async (_, _) => await OneImport(FetchFek);
    }

    void Reload(string? select)
    {
        docs = lib.List();
        list.ItemsSource = docs.Select(d => new ListBoxItem { Content = SrcRow(d), ToolTip = string.IsNullOrWhiteSpace(d.Source) ? d.Use : d.Use + Environment.NewLine + d.Source, Tag = d }).ToList();
        if (docs.Count == 0) { text.Text = "Δεν βρέθηκε ο φάκελος Data\\sources."; Buttons(); return; }
        var i = select == null ? 0 : Math.Max(0, docs.FindIndex(d => d.File == select)); list.SelectedIndex = i;
    }
    static UIElement SrcRow(LibDoc d)
    {
        var sp = new StackPanel { Margin = new Thickness(0, 3, 0, 3) };
        var t = new TextBlock { TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold };
        var br = new System.Windows.Documents.Run(Badge(d)); br.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "AccentBrush"); t.Inlines.Add(br);
        t.Inlines.Add(new System.Windows.Documents.Run(d.Title));
        sp.Children.Add(t);
        if (!string.IsNullOrWhiteSpace(d.Use)) { var u = new TextBlock { Text = d.Use, TextWrapping = TextWrapping.Wrap, FontSize = 11.5 }; u.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush"); sp.Children.Add(u); }
        return sp;
    }
    static string Badge(LibDoc d) => (d.Verified && !d.BuiltIn ? "✓ " : "") + (d.Edited ? "✎ " : "") + (d.HasPdf ? "📄 " : "") + (d.IsResearchReference ? "ⓘ " : "") + (d.Kind == "auto" ? "⟳ " : "");

    void Select(LibDoc d)
    {
        cur = d; editing = false; text.IsReadOnly = true; text.Text = lib.Read(d); pos = 0; pdf = lib.ReadPdf(d); page = 0; pages = 0;
        info.Text = $"{text.Text.Length / 1024:N0} KB" + (d.IsResearchReference ? " · παραπομπή — όχι πιστοποιημένο πρωτότυπο" : d.BuiltIn ? " · ενσωματωμένο" : d.Verified ? " · ελεγμένο ✓" : d.Edited ? " · διορθωμένο" : " · μη ελεγμένο");
        if (pdfPane.Visibility == Visibility.Visible) Render();
        Buttons();
    }

    void Buttons()
    {
        bool has = cur != null, own = has && !cur!.BuiltIn;
        bCopy.IsEnabled = has && cur!.BuiltIn; bEdit.IsEnabled = own; bEdit.Content = editing ? "✎ Λήξη επεξεργασίας" : "✎ Επεξεργασία"; bSave.IsEnabled = own && editing;
        bRevert.IsEnabled = own && cur!.Edited; bVerify.IsEnabled = has && cur!.CanMarkVerified; bVerify.Content = own && cur!.Verified ? "✓ Ελεγμένο (αφαίρεση)" : "✓ Σήμανση ως ελεγμένο"; bPdf.IsEnabled = has && (pdf != null || pdfPane.Visibility == Visibility.Visible);
        bAnalyze.IsEnabled = has; bNums.IsEnabled = has; bDraft.IsEnabled = has && cur!.CanDraftRules && !editing; bDelete.IsEnabled = own;
    }

    async Task OneImport(Func<Task> work)
    {
        bImport.IsEnabled = bFek.IsEnabled = false;
        try { await work(); }
        finally { bImport.IsEnabled = bFek.IsEnabled = true; }
    }

    async Task FetchFek()
    {
        var win = new Window { Title = "Λήψη ΦΕΚ από το Εθνικό Τυπογραφείο", Width = 460, SizeToContent = SizeToContent.Height, Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner, ResizeMode = ResizeMode.NoResize };
        win.SetResourceReference(BackgroundProperty, "BgBrush"); win.SetResourceReference(ForegroundProperty, "FgBrush");
        var tb = new TextBox { Margin = new Thickness(0, 6, 0, 10), Padding = new Thickness(4), Text = "Α΄ 50/1986" };
        var ok = new Button { Content = "Λήψη", IsDefault = true, Padding = new Thickness(18, 4, 18, 4), HorizontalAlignment = HorizontalAlignment.Right };
        var sp = new StackPanel { Margin = new Thickness(14) };
        sp.Children.Add(new TextBlock { Text = "Αριθμός ΦΕΚ (τεύχος/αριθμός/έτος), π.χ. Α΄ 50/1986 ή Β΄ 6492/2024:", TextWrapping = TextWrapping.Wrap }); sp.Children.Add(tb); sp.Children.Add(ok);
        win.Content = sp; ok.Click += (_, _) => win.DialogResult = true; tb.Loaded += (_, _) => { tb.Focus(); tb.SelectAll(); };
        if (win.ShowDialog() != true) return;
        Mouse.OverrideCursor = Cursors.Wait; OcrService.Progress = new Progress<string>(m => info.Text = m);
        try
        {
            var d = await Task.Run(() => lib.DownloadFekAsync(tb.Text)); var t = lib.Read(d);
            Reload(d.File);
            Dlg.Show($"Λήφθηκε: {d.Title}." + (t.Length < 300 || FekPdf.GreekRatio(t) < 0.35 ? " Το κείμενο δεν αναγνωρίστηκε (σκαναρισμένο ΦΕΚ) – χρησιμοποιήστε «Προβολή PDF» και, αν χρειάζεται, επικολλήστε διορθωμένο κείμενο με «Επεξεργασία»." : $" Κείμενο: {t.Length / 1024:N0} KB."), "Λήψη ΦΕΚ", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) { Dlg.Show(ex.Message, "Λήψη ΦΕΚ", MessageBoxButton.OK, MessageBoxImage.Warning); }
        finally { Mouse.OverrideCursor = null; OcrService.Progress = null; }
    }

    async Task Import()
    {
        var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Έγγραφα PDF (*.pdf)|*.pdf", Title = "Εισαγωγή PDF στη βιβλιοθήκη", Multiselect = true }; if (dlg.ShowDialog() != true) return;
        string? last = null; var sb = new System.Text.StringBuilder();
        Mouse.OverrideCursor = Cursors.Wait;
        try
        {
            foreach (var f in dlg.FileNames)
            {
                try
                {
                    var bytes = File.ReadAllBytes(f); var title = Path.GetFileNameWithoutExtension(f); var d = await Task.Run(() => lib.ImportPdf(bytes, title, "Εισαγωγή χρήστη", f, "pdf"));
                    var t = lib.Read(d); var gr = FekPdf.GreekRatio(t); last = d.File;
                    sb.AppendLine($"• {title}: {t.Length / 1024:N0} KB κειμένου" + (t.Length < 300 || gr < 0.35 ? " – ΠΡΟΣΟΧΗ: το κείμενο δεν αναγνωρίστηκε καλά (σκαναρισμένο PDF ή ειδική γραμματοσειρά). Χρησιμοποιήστε «Προβολή PDF» και διορθώστε με το χέρι." : ""));
                }
                catch (Exception ex) { sb.AppendLine($"• {Path.GetFileName(f)}: σφάλμα – {ex.Message}"); }
            }
        }
        finally { Mouse.OverrideCursor = null; }
        Reload(last); Dlg.Show(sb.ToString().TrimEnd(), "Εισαγωγή PDF", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    void CopyBuiltIn() { if (cur == null || !cur.BuiltIn) return; var c = lib.CopyBuiltIn(cur); Reload(c.File); }

    void ToggleEdit()
    {
        if (cur == null || cur.BuiltIn) return;
        editing = !editing; text.IsReadOnly = !editing; if (editing) text.Focus(); Buttons();
    }

    void SaveEdit()
    {
        if (cur == null || cur.BuiltIn) return;
        try { bool changed = lib.SaveText(cur, text.Text); var f = cur.File; Reload(f); info.Text += changed ? " · αποθηκεύτηκε" : " · καμία αλλαγή"; }
        catch (Exception ex) { Dlg.Show(ex.Message, "Αποθήκευση", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    void Revert()
    {
        if (cur == null || cur.BuiltIn) return;
        if (Dlg.Show("Επαναφορά του κειμένου στο πρωτότυπο της εξαγωγής από το PDF; Οι διορθώσεις σας θα χαθούν.", "Επαναφορά", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        lib.Revert(cur); Reload(cur.File);
    }

    void ToggleVerified() { if (cur == null || !cur.CanMarkVerified) return; lib.SetVerified(cur, !cur.Verified); Reload(cur.File); }

    void Delete()
    {
        if (cur == null || cur.BuiltIn) return;
        if (Dlg.Show($"Διαγραφή του εγγράφου «{cur.Title}» (κείμενο, πρωτότυπο και PDF);", "Διαγραφή", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        lib.Delete(cur); cur = null; Reload(null);
    }

    /// Από τα ευρήματα της ανάλυσης φτιάχνει ΣΧΕΔΙΟ rules.json (ποιες ενότητες κανόνων να ελεγχθούν). Δεν αλλάζει τιμές και δεν ενεργοποιείται αυτόματα.
    void Draft()
    {
        if (cur == null || !cur.CanDraftRules || editing) return;
        var f = LawAnalyzer.Analyze(text.Text, this.rules.LawWatch.ArticleMap);
        if (f.Count == 0) { Dlg.Show("Δεν βρέθηκαν διατάξεις που τροποποιούν άρθρα κωδίκων – δεν υπάρχει τι να μπει στο σχέδιο.", "Σχέδιο κανόνων", MessageBoxButton.OK, MessageBoxImage.Information); return; }
        var alerts = f.Select(x => new LawAlert($"doc:{cur.File}:{x.Code}:{x.TargetArticle}", "Βιβλιοθήκη εγγράφων", $"{cur.Title}: {x.Action} άρθρου {x.TargetArticle} {x.Code}", LawAnalyzer.Summarize(new[] { x }) + Environment.NewLine + x.Excerpt, "")).ToList();
        try
        {
            var path = RuleDraft.Save(alerts);
            var nl = Environment.NewLine;
            Dlg.Show($"Δημιουργήθηκε σχέδιο κανόνων με {alerts.Count} σημεία προς έλεγχο:{nl}{path}{nl}{nl}Το σχέδιο ΔΕΝ ενεργοποιείται αυτόματα· ελέγξτε τις τιμές με το έγγραφο και αντικαταστήστε το rules.json μόνο αφού τις επαληθεύσετε.", "Σχέδιο κανόνων", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) { Dlg.Show(ex.Message, "Σχέδιο κανόνων", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    public void DevShowPdf() { if (pdfPane.Visibility != Visibility.Visible) TogglePdf(); }

    /// Σε στενό παράθυρο (μικρή οθόνη) στενεύουν λίστα και προβολή PDF, ώστε να μένει αναγνώσιμη η στήλη του κειμένου.
    internal void FitColumns(double width)
    {
        list.Width = width < 1200 ? 260 : 360;
        pdfPane.Width = Math.Clamp(width - list.Width - 360, 380, 520);
    }
    internal (double List, double Pdf) ColumnWidths => (list.Width, pdfPane.Width);

    void TogglePdf()
    {
        if (pdfPane.Visibility == Visibility.Visible) { pdfPane.Visibility = Visibility.Collapsed; Buttons(); return; }
        if (pdf == null) { Dlg.Show("Το έγγραφο δεν έχει αποθηκευμένο PDF.", "Προβολή PDF", MessageBoxButton.OK, MessageBoxImage.Information); return; }
        pdfPane.Visibility = Visibility.Visible; Render(); Buttons();
    }

    ImageAdjustSettings Settings() => new((int)sBright.Value, sContrast.Value, sGamma.Value, cBw.IsChecked == true, cAuto.IsChecked == true ? -1 : (int)sThr.Value, cInv.IsChecked == true);

    void ResetAdjust() { sBright.Value = 0; sContrast.Value = 1; sGamma.Value = 1; sThr.Value = 128; cBw.IsChecked = false; cAuto.IsChecked = true; cInv.IsChecked = false; QueueRender(); }

    /// Αυτόματη βελτίωση: τεντώνει το ιστόγραμμα (το πιο σκούρο 1% → μαύρο, το πιο φωτεινό 1% → λευκό) και ενεργοποιεί ελαφρά αύξηση αντίθεσης.
    void AutoAdjust()
    {
        if (rawBgra == null) return;
        var hist = new int[256]; for (int i = 0; i + 3 < rawBgra.Length; i += 4) hist[(rawBgra[i] * 114 + rawBgra[i + 1] * 587 + rawBgra[i + 2] * 299) / 1000]++;
        long total = hist.Sum(), acc = 0; int lo = 0, hi = 255;
        for (int v = 0; v < 256; v++) { acc += hist[v]; if (acc >= total * 0.01) { lo = v; break; } }
        acc = 0; for (int v = 255; v >= 0; v--) { acc += hist[v]; if (acc >= total * 0.01) { hi = v; break; } }
        if (hi - lo < 20) return;
        double c = 255.0 / (hi - lo), br = -128 - (lo - 128) * c;
        sContrast.Value = Math.Clamp(c, 0.5, 4); sBright.Value = Math.Clamp(br, -120, 120); sGamma.Value = 1; QueueRender();
    }

    async Task OcrCurrentPage()
    {
        if (pdf == null) return;
        if (!OcrService.IsAvailable()) { Dlg.Show("Δεν υπάρχει OCR ελληνικών στα Windows. Εγκατάσταση: Ρυθμίσεις → Ώρα & γλώσσα → Γλώσσα και περιοχή → Ελληνικά → Επιλογές γλώσσας → Αναγνώριση κειμένου.", "OCR σελίδας", MessageBoxButton.OK, MessageBoxImage.Information); return; }
        var st = Settings(); int pg = page; Mouse.OverrideCursor = Cursors.Wait; info.Text = $"OCR σελίδας {pg + 1}…";
        try
        {
            var txt = await Task.Run(() => { var (w, h, bgra) = FekPdf.RenderPage(pdf, pg, 4.0); return OcrService.OcrImage(st.IsIdentity ? bgra : ImageAdjust.Apply(bgra, st), w, h); });
            Clipboard.SetText(txt);
            ShowResult($"OCR σελίδας {pg + 1} (αντιγράφηκε στο πρόχειρο)", txt + "\n\n— Επικολλήστε το κείμενο στην «Επεξεργασία» και διορθώστε τα ψηφία συγκρίνοντας με την εικόνα.");
        }
        catch (Exception ex) { Dlg.Show(ex.Message, "OCR σελίδας", MessageBoxButton.OK, MessageBoxImage.Warning); }
        finally { Mouse.OverrideCursor = null; }
    }

    bool renderQueued;
    void QueueRender()
    {
        if (renderQueued) return;
        renderQueued = true;
        Dispatcher.BeginInvoke(() => { renderQueued = false; if (pdfPane.Visibility == Visibility.Visible) Render(); }, System.Windows.Threading.DispatcherPriority.Background);
    }

    void Render()
    {
        if (pdf == null) { img.Source = null; pageInfo.Text = "—"; return; }
        try
        {
            if (pages == 0) pages = FekPdf.PageCount(pdf);
            page = Math.Clamp(page, 0, Math.Max(0, pages - 1));
            double sc = Math.Round(sZoom.Value * 2) / 2;
            if (rawBgra == null || rawPage != page || rawScale != sc) { (rawW, rawH, rawBgra) = FekPdf.RenderPage(pdf, page, sc); rawPage = page; rawScale = sc; }
            var shown = Settings().IsIdentity ? rawBgra : ImageAdjust.Apply(rawBgra, Settings());
            img.Source = BitmapSource.Create(rawW, rawH, 96, 96, PixelFormats.Bgra32, null, shown, rawW * 4); img.Width = rawW / sc * 1.5; pageInfo.Text = $"Σελίδα {page + 1} / {pages}";
        }
        catch (Exception ex) { img.Source = null; pageInfo.Text = "Σφάλμα: " + ex.Message; }
    }

    void ShowResult(string title, string body)
    {
        var tb = new TextBox { Text = body, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, FontFamily = new FontFamily("Consolas"), Margin = new Thickness(10) };
        var w = new Window { Title = title, Width = 900, Height = 620, Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner, Content = tb };
        w.SetResourceReference(BackgroundProperty, "BgBrush"); w.SetResourceReference(ForegroundProperty, "FgBrush"); if (Application.Current != null) w.ThemeMode = Application.Current.ThemeMode; w.Show();
    }

    void Next()
    {
        if (string.IsNullOrEmpty(find.Text) || text.Text.Length == 0) return;
        int i = text.Text.IndexOf(find.Text, Math.Min(pos, text.Text.Length - 1), StringComparison.CurrentCultureIgnoreCase);
        if (i < 0 && pos > 0) i = text.Text.IndexOf(find.Text, 0, StringComparison.CurrentCultureIgnoreCase);
        if (i < 0) { info.Text = "Δεν βρέθηκε"; return; }
        text.Focus(); text.Select(i, find.Text.Length); text.ScrollToLine(text.GetLineIndexFromCharacterIndex(i)); pos = i + find.Text.Length; find.Focus(); info.Text = "Enter = επόμενο";
    }
}
