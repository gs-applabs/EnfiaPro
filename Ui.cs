using System.Windows;
using System.Windows.Controls;
namespace EnfiaPro;

/// Βοηθητικά UI: δευτερεύον κείμενο (περιγραφές) με συμπαγές χρώμα του θέματος αντί για Opacity.
/// Το Opacity < 1 αναγκάζει απόδοση σε ενδιάμεση επιφάνεια χωρίς ClearType → θολά γράμματα στο φωτεινό θέμα.
public static class Ui
{
    /// Προσβασιμότητα: κουμπιά/πεδία με μόνο εικονίδιο παίρνουν όνομα για αναγνώστες οθόνης από το tooltip (π.χ. «💾» → «Αποθήκευση (Ctrl+S)»).
    public static void NameControls(System.Windows.DependencyObject root)
    {
        int n = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < n; i++)
        {
            var c = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
            if (c is System.Windows.FrameworkElement fe && fe.ToolTip is string tip && tip != "" && string.IsNullOrEmpty(System.Windows.Automation.AutomationProperties.GetName(fe)))
                System.Windows.Automation.AutomationProperties.SetName(fe, tip);
            NameControls(c);
        }
    }

    /// Enter σε πεδίο κειμένου εκτελεί τον υπολογισμό (εκτός από κελιά πίνακα, όπου το Enter ολοκληρώνει την επεξεργασία).
    public static void EnterToCalc(UIElement view, Action calc)
        => view.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != System.Windows.Input.Key.Enter || System.Windows.Input.Keyboard.FocusedElement is not TextBox tb || tb.AcceptsReturn || tb.IsReadOnly) return;
            for (DependencyObject? d = tb; d != null; d = System.Windows.Media.VisualTreeHelper.GetParent(d)) if (d is DataGrid) return;
            calc(); e.Handled = true;
        };
    /// Άκυρο πεδίο δεν υπολογίζεται σιωπηλά ως 0: γράφει στο αποτέλεσμα ποιο πεδίο φταίει και δίνει true.
    public static bool RejectInvalidNumbers(TextBox output, params (TextBox Box, string Label, bool Integer)[] fields)
    {
        var bad = fields.Where(f => !Services.GreekNumber.IsValidInput(f.Box.Text, f.Integer)).ToList();
        if (bad.Count == 0) return false;
        output.Text = "⚠ Δεν έγινε υπολογισμός. Διορθώστε:" + string.Concat(bad.Select(f => $"{Environment.NewLine}• {f.Label}: «{f.Box.Text}» ({(f.Integer ? "ακέραιος αριθμός" : "αριθμός, π.χ. 1.250,50")}, όχι αρνητικός)"));
        return true;
    }
    /// Διευθύνσεις από λήψεις (ροές νόμων, χάρτης ζωνών) ανοίγουν μόνο αν είναι ιστοσελίδες· ποτέ τοπικά αρχεία ή άλλα πρωτόκολλα.
    public static bool IsWebLink(string? url, out Uri? link) =>
        Uri.TryCreate(url, UriKind.Absolute, out link) && (link.Scheme == Uri.UriSchemeHttps || link.Scheme == Uri.UriSchemeHttp);
    public static TextBlock Muted(TextBlock t) { t.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush"); return t; }

    /// Κουμπιά «Αντιγραφή / Αποθήκευση .txt / Εκτύπωση» πάνω από ένα πλαίσιο αποτελέσματος (κληρονομιά, δωρεά, ΦΜΑ).
    public static void AddResultButtons(TextBox output, string fileBase)
    {
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 6) };
        Button B(string text, string tip, Action a) { var b = new Button { Content = text, ToolTip = tip, Margin = new Thickness(0, 0, 8, 0) }; b.Click += (_, _) => { if (string.IsNullOrWhiteSpace(output.Text)) { Dlg.Show("Δεν υπάρχει αποτέλεσμα. Πατήστε πρώτα «Υπολογισμός».", "ΕΝΦΙΑ Pro"); return; } a(); }; return b; }
        bar.Children.Add(B("📋 Αντιγραφή", "Αντιγραφή του αποτελέσματος στο πρόχειρο", () => Clipboard.SetText(output.Text)));
        bar.Children.Add(B("💾 Αποθήκευση .txt", "Αποθήκευση του αποτελέσματος σε αρχείο κειμένου", () =>
        {
            var d = new Microsoft.Win32.SaveFileDialog { Filter = "Κείμενο (*.txt)|*.txt", FileName = $"{fileBase}_{DateTime.Now:yyyyMMdd}.txt" };
            if (d.ShowDialog() == true) System.IO.File.WriteAllText(d.FileName, output.Text, System.Text.Encoding.UTF8);
        }));
        bar.Children.Add(B("🖨 Εκτύπωση", "Εκτύπωση του αποτελέσματος", () =>
        {
            var pd = new System.Windows.Controls.PrintDialog(); if (pd.ShowDialog() != true) return;
            var doc = new System.Windows.Documents.FlowDocument(new System.Windows.Documents.Paragraph(new System.Windows.Documents.Run(output.Text))) { FontFamily = new System.Windows.Media.FontFamily("Consolas"), FontSize = 11, PagePadding = new Thickness(50), ColumnWidth = double.MaxValue, PageWidth = pd.PrintableAreaWidth, PageHeight = pd.PrintableAreaHeight };
            pd.PrintDocument(((System.Windows.Documents.IDocumentPaginatorSource)doc).DocumentPaginator, fileBase);
        }));
        switch (output.Parent)
        {
            case DockPanel dp: DockPanel.SetDock(bar, DockPanel.GetDock(output)); dp.Children.Insert(dp.Children.IndexOf(output) + 1, bar); break;
            case Panel p: p.Children.Insert(p.Children.IndexOf(output), bar); break;
        }
    }
}
