using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using EnfiaPro.Services;
namespace EnfiaPro;

/// Ενημέρωση κανόνων με Claude: (1) πακέτο ανάλυσης  (2) επικόλληση/αρχείο απάντησης  (3) έλεγχος αλλαγών  (4) εφαρμογή με έγκριση και αντίγραφο ασφαλείας.
public class AiUpdateWindow : Window
{
    readonly Action? onInstalled; readonly Action<IEnumerable<string>>? onReviewed; List<LawAlert> alerts;
    readonly TextBox paste = new() { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, FontFamily = new FontFamily("Consolas"), MinHeight = 90 };
    readonly TextBox result = new() { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, FontFamily = new FontFamily("Consolas") };
    readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
    readonly CheckBox chkCheck = new() { Content = "Πρώτα έλεγχος για νέους νόμους (απαιτεί σύνδεση)", IsChecked = true, Margin = new Thickness(0, 6, 0, 0) };
    readonly Button bPack = new() { Content = "📦 1. Δημιουργία πακέτου ανάλυσης" }, bFolder = new() { Content = "📂 Άνοιγμα φακέλου" }, bCopy = new() { Content = "📋 Αντιγραφή για claude.ai (δωρεάν)" }, bCode = new() { Content = "🤖 Εκτέλεση με Claude Code (Pro/Max)" },
        bFile = new() { Content = "📁 Επιλογή αρχείου…" }, bCheck = new() { Content = "🔎 2. Έλεγχος αλλαγών" }, bApply = new() { Content = "✅ Εφαρμογή αλλαγών", IsEnabled = false }, bMark = new() { Content = "✔ Δεν χρειάζεται αλλαγή – σημείωση ως ελεγμένα", ToolTip = "Βγάζει τα ΦΕΚ/ειδοποιήσεις του πακέτου από τις εκκρεμότητες χωρίς να αλλάξει κανόνες" };
    readonly Button bRestore = new() { Content = "↩ Επαναφορά κανόνων…", ToolTip = "Επιστροφή σε αντίγραφο ασφαλείας προηγούμενων κανόνων (με επιβεβαίωση)" };
    readonly TextBlock hint = new() { Text = "Ο έλεγχος ενεργοποιεί το «Εφαρμογή»", VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, MaxWidth = 300 };
    string? pkg; PatchResult? last; string? currentJson;

    public AiUpdateWindow(IEnumerable<LawAlert>? alerts = null, Action? onInstalled = null, string? preloadFile = null, Action<IEnumerable<string>>? onReviewed = null)
    {
        this.alerts = alerts?.ToList() ?? new(); this.onInstalled = onInstalled; this.onReviewed = onReviewed;
        Title = "Ενημέρωση κανόνων με Claude"; Width = 980; Height = 780; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SetResourceReference(BackgroundProperty, "BgBrush"); SetResourceReference(ForegroundProperty, "FgBrush");
        var root = new DockPanel { Margin = new Thickness(14) };
        TextBlock T(string s, bool bold = false, bool muted = false) { var t = new TextBlock { Text = s, TextWrapping = TextWrapping.Wrap, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, Margin = new Thickness(0, 6, 0, 4) }; if (muted) Ui.Muted(t); return t; }
        var head = new StackPanel();
        head.Children.Add(T("Η εφαρμογή ετοιμάζει ένα πακέτο με τους νέους νόμους, το Claude προτείνει τις αλλαγές στους κανόνες, και εσείς ελέγχετε και εγκρίνετε. Τίποτα δεν αλλάζει χωρίς τη δική σας έγκριση· κάθε εφαρμογή κρατά αντίγραφο ασφαλείας και οι παλιές περίοδοι δεν πειράζονται (νέος νόμος = νέα περίοδος).", muted: true));
        head.Children.Add(T("Βήμα 1 — Πακέτο ανάλυσης", true));
        var b1 = new WrapPanel(); foreach (var b in new[] { bPack, bFolder, bCopy, bCode }) { b.Margin = new Thickness(0, 0, 8, 4); b1.Children.Add(b); } head.Children.Add(b1); head.Children.Add(chkCheck);
        head.Children.Add(T("Με Claude Code (Pro/Max): το κουμπί 🤖 τρέχει το EnfiaPro-AI-Update.bat (σύνδεση με το email σας και αυτόματη ανάλυση). Δωρεάν σχέδιο: «Αντιγραφή για claude.ai», επικολλήστε σε νέα συνομιλία και αντιγράψτε την απάντηση εδώ (βήμα 2).", muted: true));
        head.Children.Add(status);
        head.Children.Add(T("Βήμα 2 — Επικολλήστε την απάντηση του Claude (ή επιλέξτε το αρχείο rules.patch.json)", true));
        var foot = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
        bApply.Padding = new Thickness(18, 8, 18, 8); bApply.FontWeight = FontWeights.SemiBold; bApply.Margin = new Thickness(8, 0, 0, 0); bApply.ToolTip = "Ενεργοποιείται μετά από «Έλεγχος αλλαγών» χωρίς σφάλματα";
        DockPanel.SetDock(bApply, Dock.Right); foot.Children.Add(bApply);
        var left = new WrapPanel { VerticalAlignment = VerticalAlignment.Center }; foreach (var b in new[] { bFile, bCheck, bMark, bRestore }) { b.Margin = new Thickness(0, 0, 8, 4); left.Children.Add(b); }
        left.Children.Add(hint); foot.Children.Add(left);
        DockPanel.SetDock(foot, Dock.Bottom); root.Children.Add(foot);                                  // πάντα ορατό, ό,τι μέγεθος κι αν έχει το παράθυρο
        paste.Height = 110;
        var rh = T("Βήμα 3 — Αλλαγές που προτείνονται (ελέγξτε πριν εφαρμόσετε)", true); 
        // Σε μικρό παράθυρο τα βήματα κυλούν, ώστε το πλαίσιο των αλλαγών να μη χάνεται· σε μεγάλο γεμίζει τον χώρο.
        var body = new StackPanel { Margin = new Thickness(0, 0, 12, 0) }; foreach (var e in new UIElement[] { head, paste, rh, result }) body.Children.Add(e);
        var scroller = new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, -12, 0) }; root.Children.Add(scroller);
        void Fit() { if (scroller.ViewportHeight > 0) result.Height = Math.Max(160, scroller.ViewportHeight - (body.ActualHeight - result.ActualHeight)); }
        scroller.ScrollChanged += (_, e) => { if (e.ViewportHeightChange != 0 || e.ExtentHeightChange != 0) Fit(); };
        result.Height = 160;
        Content = root; MinWidth = 760; MinHeight = 560;

        bPack.Click += async (_, _) => await MakePackage();
        bFolder.Click += (_, _) => OpenFolder();
        bCopy.Click += (_, _) => CopyPaste();
        bCode.Click += (_, _) => RunClaudeCode();
        bFile.Click += (_, _) => PickFile();
        bCheck.Click += (_, _) => Check();
        bApply.Click += (_, _) => Apply();
        bMark.Click += (_, _) => MarkOnly();
        bRestore.Click += (_, _) => PickBackup();
        bRestore.IsEnabled = AiUpdate.ListBackups().Count > 0;
        paste.TextChanged += (_, _) => { bApply.IsEnabled = false; bApply.Content = "✅ Εφαρμογή αλλαγών"; hint.Text = "Ο έλεγχος ενεργοποιεί το «Εφαρμογή»"; };
        if (preloadFile != null && File.Exists(preloadFile)) { paste.Text = File.ReadAllText(preloadFile, Encoding.UTF8); Loaded += (_, _) => Check(); }
        else { var latest = Path.Combine(AiUpdate.BaseFolder, "latest.txt"); if (File.Exists(latest)) { pkg = File.ReadAllText(latest).Trim().Trim('﻿'); if (!Directory.Exists(pkg)) pkg = null; else status.Text = "Τελευταίο πακέτο: " + pkg; } }
    }

    async Task MakePackage()
    {
        bPack.IsEnabled = false;
        try
        {
            if (chkCheck.IsChecked == true)
            {
                if (!System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable()) status.Text = "Εκτός σύνδεσης: το πακέτο φτιάχνεται από τα έγγραφα που υπάρχουν ήδη στη βιβλιοθήκη.";
                else
                {
                    status.Text = "Έλεγχος νέων νόμων και λήψη εγγράφων… (έως λίγα λεπτά)";
                    var (al, err) = await AiUpdate.CheckAlertsAsync(RulesRepository.Load(), TimeSpan.FromMinutes(4)); alerts = al;
                    if (err != "") status.Text = "Ο έλεγχος νόμων απέτυχε (" + err + ") – συνεχίζω με τη βιβλιοθήκη.";
                }
            }
            var rules = RulesRepository.Load(); currentJson = AiUpdate.CurrentRulesJson();
            var docs = await Task.Run(() => AiUpdate.PendingDocs(rules));
            pkg = AiUpdate.CreatePackage(currentJson, alerts, docs, DateTime.Now);
            status.Text = $"Έτοιμο πακέτο: {docs.Count} έγγραφα, {alerts.Count} ειδοποιήσεις → {pkg}" + (docs.Count == 0 ? "\nΠροσοχή: δεν υπάρχουν νέα (μη ελεγμένα) έγγραφα στη βιβλιοθήκη. Εισάγετε το ΦΕΚ ως PDF (Νομικές πηγές) ή κατεβάστε το από το Εθνικό Τυπογραφείο και ξαναδημιουργήστε το πακέτο." : "");
        }
        catch (Exception ex) { status.Text = "Σφάλμα: " + ex.Message; }
        finally { bPack.IsEnabled = true; }
    }

    bool NeedPkg() { if (pkg != null && Directory.Exists(pkg)) return false; status.Text = "Δημιουργήστε πρώτα το πακέτο (βήμα 1)."; return true; }
    void OpenFolder() { if (NeedPkg()) return; Process.Start(new ProcessStartInfo("explorer.exe", "\"" + pkg + "\"") { UseShellExecute = true }); }
    void CopyPaste()
    {
        if (NeedPkg()) return;
        var f = Path.Combine(pkg!, "PASTE_TO_CLAUDE.md"); var t = File.ReadAllText(f, Encoding.UTF8);
        Clipboard.SetText(t);
        status.Text = $"Αντιγράφηκαν {t.Length:N0} χαρακτήρες. Ανοίγει το claude.ai: ξεκινήστε νέα συνομιλία, επικολλήστε (Ctrl+V), αποστείλετε και μετά αντιγράψτε εδώ την απάντηση." + (t.Length > 120_000 ? "\nΤο κείμενο είναι μεγάλο: αν το δωρεάν σχέδιο το απορρίψει, αφαιρέστε νόμους που δεν σας αφορούν και ξαναδημιουργήστε το πακέτο." : "");
        try { Process.Start(new ProcessStartInfo("https://claude.ai/new") { UseShellExecute = true }); } catch { }
    }
    void RunClaudeCode()
    {
        var bat = new[] { Path.Combine(AppContext.BaseDirectory, "EnfiaPro-AI-Update.bat"), Path.Combine(AppContext.BaseDirectory, "..", "EnfiaPro-AI-Update.bat") }.FirstOrDefault(File.Exists);
        if (bat == null) { status.Text = "Δεν βρέθηκε το EnfiaPro-AI-Update.bat δίπλα στην εφαρμογή."; return; }
        if (NeedPkg()) return;
        try { Process.Start(new ProcessStartInfo("cmd.exe", $"/c \"\"{bat}\" \"{pkg}\"\"") { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(bat)! }); status.Text = "Άνοιξε το παράθυρο εντολών. Όταν τελειώσει, πατήστε «Επιλογή αρχείου…»: το αποτέλεσμα είναι το rules.patch.json στον φάκελο του πακέτου."; }
        catch (Exception ex) { status.Text = "Αποτυχία εκκίνησης: " + ex.Message; }
    }
    void PickFile()
    {
        var d = new Microsoft.Win32.OpenFileDialog { Filter = "Αποτέλεσμα Claude (*.json;*.md;*.txt)|*.json;*.md;*.txt|Όλα|*.*", Title = "rules.patch.json (ή πλήρες rules.json)" };
        if (pkg != null && Directory.Exists(pkg)) d.InitialDirectory = pkg;
        if (d.ShowDialog() == true) { paste.Text = File.ReadAllText(d.FileName, Encoding.UTF8); Check(); }
    }

    void Check()
    {
        bApply.IsEnabled = false; last = null;
        if (string.IsNullOrWhiteSpace(paste.Text)) { result.Text = "Επικολλήστε την απάντηση του Claude ή επιλέξτε αρχείο."; return; }
        currentJson = AiUpdate.CurrentRulesJson();
        var r = AiUpdate.ApplyPatch(currentJson, paste.Text, DateTime.Now); last = r;
        var sb = new StringBuilder();
        if (r.Summary != "") sb.AppendLine("ΠΕΡΙΛΗΨΗ: " + r.Summary).AppendLine();
        if (r.Errors.Count > 0) { sb.AppendLine("⛔ ΣΦΑΛΜΑΤΑ – δεν μπορεί να εφαρμοστεί:"); foreach (var e in r.Errors) sb.AppendLine("  • " + e); sb.AppendLine(); }
        if (r.Warnings.Count > 0) { sb.AppendLine("⚠ ΠΡΟΣΟΧΗ:"); foreach (var w in r.Warnings) sb.AppendLine("  • " + w); sb.AppendLine(); }
        sb.AppendLine($"ΑΛΛΑΓΕΣ ({r.Changes.Count}):");
        foreach (var c in r.Changes) { sb.AppendLine($"  {(c.Warn ? "⚠" : "•")} {c.Op.ToUpperInvariant()} {c.Path}  — {c.Note}"); if (c.Old != "") sb.AppendLine("      παλιό: " + c.Old); if (c.New != "") sb.AppendLine("      νέο:   " + c.New); }
        if (r.Ok) sb.AppendLine().AppendLine("Αν οι αλλαγές συμφωνούν με το ΦΕΚ (ελέγξτε ημερομηνίες και ποσά στο πρωτότυπο), πατήστε «Εφαρμογή».");
        if (r.NoChange) sb.AppendLine().AppendLine("ΔΕΝ ΧΡΕΙΑΖΕΤΑΙ ΑΛΛΑΓΗ στους κανόνες. Πατήστε «Σημείωση ως ελεγμένα» (κάτω δεξιά) ώστε τα ΦΕΚ του πακέτου να βγουν από τις εκκρεμότητες και να μην εμφανίζονται ξανά.");
        result.Text = sb.ToString(); bApply.IsEnabled = r.Ok || r.NoChange;
        bApply.Content = r.NoChange ? "✅ Σημείωση ως ελεγμένα" : "✅ Εφαρμογή αλλαγών";
        hint.Text = r.NoChange ? "Καμία αλλαγή: πατήστε «Σημείωση ως ελεγμένα» →" : r.Ok ? "Αν συμφωνούν με το ΦΕΚ → πατήστε «Εφαρμογή» →" : "Δεν μπορεί να εφαρμοστεί: δείτε τα σφάλματα πάνω";
        Ui.Muted(hint);
    }

    (List<string> Alerts, List<string> Docs) Pending()
    {
        var m = AiUpdate.LoadManifest(pkg);
        var ids = m.Alerts.Count > 0 || m.Docs.Count > 0 ? m.Alerts : alerts.Select(a => a.Id).ToList();
        return (ids.Union(alerts.Select(a => a.Id)).Distinct().ToList(), m.Docs);
    }

    void MarkOnly()
    {
        var (ids, docs) = Pending();
        if (Dlg.Show($"Θα σημειωθούν ως ελεγμένα {ids.Count} ειδοποιήσεις και {docs.Count} έγγραφα του πακέτου, χωρίς καμία αλλαγή στους κανόνες. Δεν θα ξαναεμφανιστούν στις εκκρεμότητες.\n\nΈχετε ελέγξει ότι οι κανόνες είναι ενημερωμένοι για αυτά;", "Σημείωση ως ελεγμένα", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        var (na, nd) = AiUpdate.MarkReviewed(ids, docs); onReviewed?.Invoke(ids);
        bApply.IsEnabled = false; status.Text = $"Σημειώθηκαν ως ελεγμένα: {na} ειδοποιήσεις, {nd} έγγραφα. Δεν θα ξαναεμφανιστούν.";
    }

    void PickBackup()
    {
        var d = new Microsoft.Win32.OpenFileDialog { Filter = "Αντίγραφα κανόνων (rules_*.json)|rules_*.json", Title = "Ποιο αντίγραφο κανόνων να επανέλθει;", InitialDirectory = AiUpdate.BackupFolder };
        if (d.ShowDialog(this) != true) return;
        var error = RestoreBackup(d.FileName, q => Dlg.Show(q, "Επαναφορά κανόνων", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes);
        if (error != null) Dlg.Show("Δεν έγινε επαναφορά: " + error, "Επαναφορά κανόνων", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    /// Επαναφέρει το αντίγραφο μόνο αν το «confirm» απαντήσει ναι. Επιστρέφει μήνυμα σφάλματος ή null.
    internal string? RestoreBackup(string path, Func<string, bool> confirm)
    {
        try
        {
            var version = RulesRepository.ValidateRulesJson(File.ReadAllText(path, Encoding.UTF8));
            var now = RulesRepository.Load().Version;
            if (!confirm($"Θα επανέλθουν οι κανόνες της έκδοσης {version} (αντίγραφο της {File.GetLastWriteTime(path):dd/MM/yyyy HH:mm}). Τώρα ισχύει η έκδοση {now}.\n\nΟι τωρινοί κανόνες θα κρατηθούν σε νέο αντίγραφο, ώστε να μπορείτε να αναιρέσετε την επαναφορά. Όσα ΦΕΚ σημειώθηκαν ως ελεγμένα δεν ξαναμπαίνουν στις εκκρεμότητες.\n\nΝα γίνει η επαναφορά;")) return null;
            var (backup, _) = AiUpdate.Rollback(path);
            // Ό,τι είχε ελεγχθεί πάνω στους προηγούμενους κανόνες πρέπει να ξαναελεγχθεί πριν εφαρμοστεί.
            last = null; currentJson = null; bApply.IsEnabled = false; bRestore.IsEnabled = true;
            onInstalled?.Invoke();
            status.Text = $"Επανήλθαν οι κανόνες της έκδοσης {version}. Αντίγραφο των προηγούμενων: {backup}";
            return null;
        }
        catch (Exception ex) { return ex.Message; }
    }

    void Apply()
    {
        if (last == null) return;
        if (last.NoChange) { MarkOnly(); return; }
        if (last.Json == null || currentJson == null) return;
        int warn = last.Changes.Count(c => c.Warn);
        var q = $"Θα εφαρμοστούν {last.Changes.Count} αλλαγές στους κανόνες" + (warn > 0 ? $" (από αυτές {warn} αλλάζουν ΥΠΑΡΧΟΥΣΕΣ τιμές – προσοχή)" : "") + ".\n\nΘα κρατηθεί αντίγραφο ασφαλείας των τωρινών κανόνων. Οι υπολογισμοί θα χρησιμοποιούν τους νέους κανόνες από τώρα.\nΈχετε ελέγξει τις αλλαγές με το πρωτότυπο ΦΕΚ;";
        if (Dlg.Show(q, "Εφαρμογή αλλαγών", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        try
        {
            var (bak, _) = AiUpdate.Install(last.Json, currentJson);
            onInstalled?.Invoke(); bApply.IsEnabled = false; bRestore.IsEnabled = true;
            var (ids, docs) = Pending(); AiUpdate.MarkReviewed(ids, docs); onReviewed?.Invoke(ids);                 // ενσωματώθηκαν → φεύγουν από τις εκκρεμότητες
            status.Text = "Εφαρμόστηκε. Αντίγραφο ασφαλείας: " + bak;
            Dlg.Show("Οι κανόνες ενημερώθηκαν.\n\nΑντίγραφο των προηγούμενων: " + bak + "\nΓια επαναφορά: κουμπί «Επαναφορά κανόνων…» σε αυτό το παράθυρο.", "Ενημέρωση κανόνων", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) { Dlg.Show("Αποτυχία εγγραφής: " + ex.Message, "Ενημέρωση κανόνων", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }
}
