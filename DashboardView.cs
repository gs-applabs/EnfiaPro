using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using EnfiaPro.Models;
using EnfiaPro.Services;
namespace EnfiaPro;

/// Αρχική σελίδα: σύνοψη του φακέλου πελάτη με κάρτες και γρήγορες ενέργειες.
public class DashboardView : UserControl
{
    public DashboardView(IList<PropertyItem> props, Rules rules, int year, HouseholdInfo household, ObservableCollection<E9Declaration> e9, string? file,
                         Action<string> go, Action e9Check, Action lawCheck, IReadOnlyList<string>? recent = null, Action<string>? openRecent = null)
    {
        var root = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        int h = DateTime.Now.Hour; string hello = h < 12 ? "Καλημέρα" : h < 18 ? "Καλό απόγευμα" : "Καλησπέρα";
        root.Children.Add(new TextBlock { Text = hello + "!", FontSize = 22, FontWeight = FontWeights.SemiBold });
        root.Children.Add(Ui.Muted(new TextBlock { Text = file == null ? "Φάκελος χωρίς τίτλο – αποθηκεύστε τον με Ctrl+S." : "Φάκελος: " + Path.GetFileName(file), Margin = new Thickness(0, 2, 0, 14) }));

        var law = LawWatchService.LoadState(); int pend = law.PendingCount;
        if (pend > 0 || (DateTime.Now - law.LastRun).TotalDays > 30)
        {
            var b = new Border { Padding = new Thickness(12), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 0, 14), Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(40, 230, 150, 0)), BorderThickness = new Thickness(1), BorderBrush = System.Windows.Media.Brushes.Orange };
            b.Child = new TextBlock { TextWrapping = TextWrapping.Wrap, Text = pend > 0 ? $"⚠ {pend} μη ελεγμένες αλλαγές νομοθεσίας – τα αποτελέσματα μπορεί να είναι ανακριβή. Ανοίξτε «Βάση κανόνων → Έλεγχος τροποποιήσεων»." : "⚠ Δεν έχει γίνει έλεγχος τροποποιήσεων νομοθεσίας τις τελευταίες 30 ημέρες." };
            root.Children.Add(b);
        }

        var cards = new WrapPanel();
        int b1 = props.Count(p => p.Kind == PropKind.Building), l1 = props.Count(p => p.Kind == PropKind.Land), f1 = props.Count(p => p.Kind == PropKind.Field);
        cards.Children.Add(Card("🏠", "Ακίνητα", props.Count.ToString(), $"{b1} κτίσματα · {l1} οικόπεδα · {f1} γήπεδα", () => go("props")));
        decimal value = props.Where(p => p.Kind != PropKind.Field).Sum(p => Money.D(p.ObjectiveValue) * Money.D(p.OwnershipPct) / 100m);
        cards.Children.Add(Card("💶", "Αντικειμενική αξία (με ποσοστά)", value.ToString("N0") + " €", "άθροισμα όσων έχουν συμπληρωθεί", () => go("props")));
        string enfia = "—", enfiaSub = "δεν υπάρχουν ακίνητα";
        if (props.Count > 0)
            try
            {
                var r = new EnfiaCalculator(rules).Calculate(props, year, household);
                enfia = r.Final.ToString("N2") + " €"; enfiaSub = $"έτος {year} · έκπτωση {r.DiscountPct}% · προσαύξηση {r.SurchargePct}%" + (r.LowIncomePct > 0 ? $" · μείωση {r.LowIncomePct}%" : "");
            }
            catch (Exception ex) { enfiaSub = "σφάλμα: " + ex.Message; }
        cards.Children.Add(Card("🧮", $"ΕΝΦΙΑ {year} (ενδεικτικά)", enfia, enfiaSub, () => go("enfia")));
        cards.Children.Add(Card("📅", "Δηλώσεις Ε9 ανά έτος", e9.Count.ToString(), e9.Count == 0 ? "καμία τοπική εικόνα" : string.Join(", ", e9.Select(x => x.Year).Distinct().OrderByDescending(x => x)), () => go("e9y")));
        cards.Children.Add(Card("⚖", "Νομοθεσία", pend == 0 ? "ΟΚ" : pend + " εκκρεμούν", law.LastRun == default ? "δεν έχει γίνει έλεγχος" : "τελευταίος έλεγχος " + law.LastRun.ToString("dd/MM/yyyy HH:mm"), () => go("rules")));
        var audit = new E9AuditService(rules); var warns = props.SelectMany(p => audit.Completeness(p, year)).Concat(audit.FolderChecks(props)).ToList();
        cards.Children.Add(Card("✅", "Πληρότητα στοιχείων Ε9", warns.Count == 0 ? (props.Count == 0 ? "—" : "ΟΚ") : warns.Count + " ελλείψεις", warns.Count == 0 ? "δεν βρέθηκαν ελλείψεις" : warns[0], () => e9Check()));
        root.Children.Add(cards);

        if (recent is { Count: > 0 } && openRecent != null)
        {
            root.Children.Add(new TextBlock { Text = "Πρόσφατοι φάκελοι πελατών", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 4) });
            var rp = new WrapPanel();
            foreach (var f in recent.Take(6)) { var path = f; rp.Children.Add(Tile("📂", Path.GetFileNameWithoutExtension(path), Path.GetDirectoryName(path) ?? "", () => openRecent(path))); }
            root.Children.Add(rp);
        }
        root.Children.Add(new TextBlock { Text = "Γρήγορες ενέργειες", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 10, 0, 4) });
        var acts = new WrapPanel();
        acts.Children.Add(Tile("＋", "Νέο ακίνητο", "Καταχώριση κτίσματος, οικοπέδου ή γηπέδου", () => go("props:new")));
        acts.Children.Add(Tile("📥", "Εισαγωγή Ε9", "Δηλώσεις Ε9 ανά έτος από αρχείο", () => go("e9y")));
        acts.Children.Add(Tile("🧮", "Υπολογισμός ΕΝΦΙΑ", "Ανάλυση βημάτων και σύγκριση ετών 2014–2026", () => go("enfia")));
        acts.Children.Add(Tile("📊", "Ε9 → Excel", "Έντυπο ΑΑΔΕ για αντιπαραβολή με το myAADE", () => go("cmd:e9excel")));
        acts.Children.Add(Tile("📄", "Αναφορά πελάτη", "HTML/PDF με ακίνητα, ΕΝΦΙΑ και σύγκριση ετών", () => go("cmd:report")));
        acts.Children.Add(Tile("🖨", "Εκτύπωση Ε9", "Στη διάταξη του εντύπου (Α4/Α3)", () => go("cmd:e9print")));
        acts.Children.Add(Tile("🔎", "Έλεγχος Ε9", "Πληρότητα, ΕΝΦΙΑ, πρόστιμα και τόκοι", e9Check));
        acts.Children.Add(Tile("⚖", "Έλεγχος νόμων", "Νέες τροποποιήσεις και εγκύκλιοι", lawCheck));
        acts.Children.Add(Tile("📜", "Κληρονομιά", "Φόρος αποδοχής με τον νόμο της ημερομηνίας θανάτου (από 1995)", () => go("inh")));
        acts.Children.Add(Tile("🎁", "Δωρεά / Γονική παροχή", "Κλίμακες ανά εποχή, μισός φόρος γονικής παροχής", () => go("don")));
        acts.Children.Add(Tile("🤝", "Μεταβίβαση", "ΦΜΑ, πλειστηριασμός, απαλλαγή πρώτης κατοικίας", () => go("tx")));
        acts.Children.Add(Tile("⌨", "Παλέτα εντολών", "Αναζήτηση οποιασδήποτε λειτουργίας (Ctrl+K)", () => go("cmd:palette")));
        root.Children.Add(acts);
        Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = root };
    }

    /// Πλακίδιο γρήγορης ενέργειας: μεγάλο εικονίδιο, τίτλος και σύντομη περιγραφή.
    static Border Tile(string icon, string title, string desc, Action click)
    {
        var sp = new StackPanel();
        var ic = new TextBlock { Text = icon, FontSize = 38, Margin = new Thickness(0, 0, 0, 6) }; ic.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
        sp.Children.Add(ic); sp.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        sp.Children.Add(Ui.Muted(new TextBlock { Text = desc, FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) }));
        var b = new Border { Width = 200, MinHeight = 150, Margin = new Thickness(0, 0, 12, 12), Padding = new Thickness(14), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1), Cursor = System.Windows.Input.Cursors.Hand, Child = sp, ToolTip = desc };
        b.SetResourceReference(Border.BackgroundProperty, "CardBrush"); b.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
        b.MouseLeftButtonUp += (_, _) => click();
        b.MouseEnter += (_, _) => b.SetResourceReference(Border.BorderBrushProperty, "AccentBrush"); b.MouseLeave += (_, _) => b.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
        return b;
    }

    static Border Card(string icon, string title, string big, string sub, Action click)
    {
        var sp = new StackPanel();
        var top = new StackPanel { Orientation = Orientation.Horizontal };
        top.Children.Add(new TextBlock { Text = icon, FontSize = 18, Margin = new Thickness(0, 0, 8, 0) }); top.Children.Add(Ui.Muted(new TextBlock { Text = title, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap }));
        sp.Children.Add(top); sp.Children.Add(new TextBlock { Text = big, FontSize = 26, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 2) });
        sp.Children.Add(Ui.Muted(new TextBlock { Text = sub, FontSize = 12, TextWrapping = TextWrapping.Wrap }));
        var b = new Border { Width = 285, MinHeight = 118, Margin = new Thickness(0, 0, 12, 12), Padding = new Thickness(14), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1), Cursor = System.Windows.Input.Cursors.Hand, Child = sp };
        b.SetResourceReference(Border.BackgroundProperty, "CardBrush"); b.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
        b.MouseLeftButtonUp += (_, _) => click();
        b.MouseEnter += (_, _) => b.SetResourceReference(Border.BorderBrushProperty, "AccentBrush"); b.MouseLeave += (_, _) => b.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
        return b;
    }
}
