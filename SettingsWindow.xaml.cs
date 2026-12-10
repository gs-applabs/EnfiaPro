using System.Windows;
using EnfiaPro.Services;
using Microsoft.Win32;
namespace EnfiaPro;

public partial class SettingsWindow : Window
{
    readonly AppSettings s;
    public SettingsWindow(AppSettings cfg)
    {
        InitializeComponent(); s = cfg;
        CmbStart.ItemsSource = new Dictionary<string, string> { ["dash"] = "Αρχική", ["props"] = "Ακίνητα (Ε9)", ["enfia"] = "Υπολογισμός ΕΝΦΙΑ", ["inh"] = "Κληρονομιά", ["tx"] = "Μεταβίβαση / Πλειστηριασμός", ["rules"] = "Βάση κανόνων" };
        CmbTheme.ItemsSource = ThemeService.ThemeNames;
        CmbDec.ItemsSource = new[] { 0, 2, 3, 4 };
        CmbAccent.ItemsSource = new Dictionary<string, string> { ["Auto"] = "Αυτόματο (από το θέμα)" }.Concat(ThemeService.AccentNames).ToDictionary(k => k.Key, k => k.Value); CmbAccent.SelectedValue = s.Accent;
        CmbDensity.ItemsSource = new Dictionary<string, string> { ["Compact"] = "Συμπαγής", ["Normal"] = "Κανονική", ["Comfortable"] = "Άνετη" }; CmbDensity.SelectedValue = s.Density;
        CmbOnlineZones.ItemsSource = new Dictionary<string, string> { ["Ask"] = "Να ρωτά κάθε φορά", ["Always"] = "Πάντα (χωρίς ερώτηση)", ["Never"] = "Ποτέ (μόνο τοπικά αρχεία)" }; CmbOnlineZones.SelectedValue = s.OnlineZones;
        CmbStart.SelectedValue = s.StartPage; CmbTheme.SelectedValue = s.Theme; SldFont.Value = s.FontSize; ChkConfirm.IsChecked = s.ConfirmDelete; ChkAutoSave.IsChecked = s.AutoSave; ChkAutoSaveFile.IsChecked = s.AutoSaveToFile; ChkMenu.IsChecked = s.MenuVisible; ChkLaws.IsChecked = s.AutoCheckLaws;
        foreach (var c in new[] { CmbTheme, CmbAccent, CmbDensity }) c.SelectionChanged += (_, _) => Preview();
        SldFont.ValueChanged += (_, _) => Preview(); ready = true;
        TxtYear.Text = s.DefaultYear.ToString(); CmbDec.SelectedItem = s.Decimals; ChkWarn.IsChecked = s.ShowWarnings;
        ChkAuto.IsChecked = s.AutoCheckUpdates; TxtManifest.Text = s.ManifestUrl; TxtAppSource.Text = string.IsNullOrWhiteSpace(s.AppUpdateSource) ? AppUpdateService.OfficialSource : s.AppUpdateSource; ChkAppAuto.IsChecked = s.AppUpdateAuto; TxtZones.Text = s.ZonesFolder; TxtAdmin.Text = s.AdminFolder; TxtCsv.Text = s.CommercialCsv;
    }
    bool ready;
    /// Άμεση εφαρμογή θέματος/χρώματος/πυκνότητας καθώς αλλάζει η επιλογή (χωρίς αποθήκευση)
    void Preview()
    {
        if (!ready || CmbTheme.SelectedValue == null) return;
        ThemeService.Apply(new AppSettings { Theme = (string)CmbTheme.SelectedValue, Accent = (string)(CmbAccent.SelectedValue ?? "Auto"), Density = (string)(CmbDensity.SelectedValue ?? "Normal"), FontSize = SldFont.Value });
    }
    protected override void OnClosing(System.ComponentModel.CancelEventArgs e) { base.OnClosing(e); if (DialogResult != true) ThemeService.Apply(s); }
    void Save_Click(object a, RoutedEventArgs e)
    {
        s.OnlineZones = (string)(CmbOnlineZones.SelectedValue ?? "Ask"); s.StartPage = (string)(CmbStart.SelectedValue ?? "dash"); s.Accent = (string)(CmbAccent.SelectedValue ?? "Aegean"); s.Density = (string)(CmbDensity.SelectedValue ?? "Normal"); s.Theme = (string)(CmbTheme.SelectedValue ?? "Light"); s.FontSize = SldFont.Value; s.ConfirmDelete = ChkConfirm.IsChecked == true; s.AutoSave = ChkAutoSave.IsChecked == true; s.AutoSaveToFile = ChkAutoSaveFile.IsChecked == true; s.MenuVisible = ChkMenu.IsChecked == true; s.AutoCheckLaws = ChkLaws.IsChecked == true;
        s.DefaultYear = int.TryParse(TxtYear.Text, out var y) && y is >= 2000 and <= 2100 ? y : 2026; s.Decimals = CmbDec.SelectedItem is int d ? d : 2; s.ShowWarnings = ChkWarn.IsChecked == true;
        s.AutoCheckUpdates = ChkAuto.IsChecked == true; s.ManifestUrl = TxtManifest.Text.Trim(); s.AppUpdateSource = TxtAppSource.Text.Trim(); s.AppUpdateAuto = ChkAppAuto.IsChecked == true; if (s.AppUpdateSource == "") s.AppUpdateAuto = false; s.ZonesFolder = TxtZones.Text.Trim(); s.AdminFolder = TxtAdmin.Text.Trim(); s.CommercialCsv = TxtCsv.Text.Trim();
        s.Save(); DialogResult = true;
    }
    async void AppCheck_Click(object a, RoutedEventArgs e)
    {
        BtnAppCheck.IsEnabled = false;
        try
        {   // ελέγχει την πηγή που είναι τώρα στο πεδίο (ακόμη και πριν την αποθήκευση)· η εγκατάσταση γίνεται από εδώ με τον ίδιο μηχανισμό
            var main = Owner as MainWindow;
            await UpdateUi.CheckAsync(this, s, true, () => main?.PrepareForUpdateExit() ?? true, () => Application.Current.Shutdown(), TxtAppSource.Text.Trim(), t => TxtAppStatus.Text = t);
        }
        finally { BtnAppCheck.IsEnabled = true; }
    }
    void Cancel_Click(object a, RoutedEventArgs e) => DialogResult = false;
    void BrowseZones(object a, RoutedEventArgs e) { var d = new OpenFolderDialog(); if (d.ShowDialog() == true) TxtZones.Text = d.FolderName; }
    void BrowseAdmin(object a, RoutedEventArgs e) { var d = new OpenFolderDialog(); if (d.ShowDialog() == true) TxtAdmin.Text = d.FolderName; }
    void BrowseCsv(object a, RoutedEventArgs e) { var d = new OpenFileDialog { Filter = "CSV|*.csv" }; if (d.ShowDialog() == true) TxtCsv.Text = d.FileName; }
}
