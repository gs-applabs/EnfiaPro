using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using EnfiaPro.Models;
namespace EnfiaPro;

/// Φόρμα καταχώρισης του επιλεγμένου ακινήτου: ομαδοποιημένα πεδία αντί για πλέγμα 40 στηλών.
/// Εμφανίζει μόνο τα πεδία που αφορούν το είδος (κτίσμα / οικόπεδο / γήπεδο)· οι τιμές συνδέονται άμεσα με το ακίνητο.
public class PropertyForm : UserControl
{
    readonly StackPanel root = new() { Margin = new Thickness(10) };
    readonly List<(FrameworkElement El, PropKind[] Kinds)> kindSpecific = new();
    PropertyItem? current;

    public PropertyForm(IReadOnlyDictionary<string, Dictionary<string, string>> choices, EnfiaPro.Services.Rules? rules = null)
    {
        UseLayoutRounding = true; SnapsToDevicePixels = true;
        Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = root };
        root.Children.Add(new TextBlock { Text = "Στοιχεία ακινήτου", FontSize = 16, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6) });
        Section("Γενικά", null);
        Text("Περιγραφή", nameof(PropertyItem.Description)); Combo("Είδος", nameof(PropertyItem.Kind), typeof(PropKind), choices["Kind"]);
        Num("Ποσοστό κυριότητας (%)", nameof(PropertyItem.OwnershipPct)); Check("Κύρια κατοικία", nameof(PropertyItem.IsMainResidence), new[] { PropKind.Building });
        Section("Κτίσμα", new[] { PropKind.Building });
        Num("Εμβαδόν κύριων χώρων (τ.μ.)", nameof(PropertyItem.Area), new[] { PropKind.Building, PropKind.Land }); Num("Βοηθητικοί χώροι (τ.μ.)", nameof(PropertyItem.AuxArea), new[] { PropKind.Building });
        Num("Τιμή ζώνης (€/τ.μ.)", nameof(PropertyItem.ZonePrice), new[] { PropKind.Building }); Num("Έτος κατασκευής", nameof(PropertyItem.BuildYear), new[] { PropKind.Building });
        Combo("Όροφος", nameof(PropertyItem.Floor), typeof(FloorKind), choices["Floor"], new[] { PropKind.Building }); Combo("Πρόσοψη", nameof(PropertyItem.Frontage), typeof(Frontage), choices["Frontage"], new[] { PropKind.Building });
        Check("Ασφαλισμένο (σεισμός/πυρκαγιά/πλημμύρα)", nameof(PropertyItem.Insured), new[] { PropKind.Building }); Check("Ημιτελές", nameof(PropertyItem.Unfinished), new[] { PropKind.Building }); Check("Μεταβατική κατάταξη ζώνης 2022–2024 (την 1.1.2021 ήταν σε φορολογική ζώνη 1 ή 3)", nameof(PropertyItem.ZoneTransition), new[] { PropKind.Building }); Check("Κενό και μη ηλεκτροδοτούμενο όλο το προηγούμενο έτος (μείωση 20%, μόνο ΕΝΦΙΑ 2014–15)", nameof(PropertyItem.VacantUnpowered), new[] { PropKind.Building });
        Check("Ειδικό κτήριο", nameof(PropertyItem.SpecialBuilding), new[] { PropKind.Building }); Check("Ειδικό κτήριο αγροτικής χρήσης (φόρος 0)", nameof(PropertyItem.AgriculturalUse), new[] { PropKind.Building });
        Section("Οικόπεδο", new[] { PropKind.Land });
        Num("Αξία οικοπέδου (€/τ.μ.)", nameof(PropertyItem.UnitValue), new[] { PropKind.Land }); Combo("Κατηγορία γης", nameof(PropertyItem.LandClass), typeof(LandClass), choices["LandClass"], new[] { PropKind.Land });
        Section("Γήπεδο εκτός σχεδίου", new[] { PropKind.Field });
        Num("Εμβαδόν (τ.μ.)", nameof(PropertyItem.Area), new[] { PropKind.Field }); Num("Α.Β.Α. Δημοτικής Ενότητας (€/τ.μ.)", nameof(PropertyItem.FieldBaseValue), new[] { PropKind.Field });
        Combo("Χρήση", nameof(PropertyItem.FieldUsage), typeof(FieldUse), choices["FieldUsage"], new[] { PropKind.Field }); Check("Αρδευόμενο", nameof(PropertyItem.FieldIrrigated), new[] { PropKind.Field });
        Check("Απαλλοτρίωση", nameof(PropertyItem.FieldExpropriated), new[] { PropKind.Field }); Combo("Κατοικία εντός γηπέδου", nameof(PropertyItem.HouseOnField), typeof(FieldHouse), choices["HouseOnField"], new[] { PropKind.Field });
        Section("Αξία και φορολογικά", null);
        Num("Αντικειμενική αξία (€)", nameof(PropertyItem.ObjectiveValue), new[] { PropKind.Building, PropKind.Land }); Num("Εμπορική αξία (€) – εκτός ΑΠΑΑ", nameof(PropertyItem.CommercialValue));
        Check("Οικισμός ≤1.500 κατ. (μικροί οικισμοί)", nameof(PropertyItem.SmallVillage), new[] { PropKind.Building }); Check("Οικισμός 1.501–2.000 κατ. (απαλλαγή από 2027)", nameof(PropertyItem.SmallVillage2027), new[] { PropKind.Building }); Check("Απαλλαγή (άρθρα 10/17 ΚΦΠ)", nameof(PropertyItem.Exempt));
        Combo("Μερική απαγόρευση χρήσης", nameof(PropertyItem.PartialBan), typeof(UseBan), choices["PartialBan"]);
        var progs = new List<KeyValuePair<string, string>> { new("", "— καμία —") };
        if (rules != null) progs.AddRange(rules.EnfiaExemptions.Select(x => new KeyValuePair<string, string>(x.Id, x.Label)));
        StrCombo("Απαλλαγή ΕΝΦΙΑ ανά περιοχή / φυσική καταστροφή", nameof(PropertyItem.ExemptionProgram), progs);
        Num("Έτος καταστροφής (για «κήρυξη έκτακτης ανάγκης από 1.7.2023»)", nameof(PropertyItem.DisasterYear));
        StrCombo("Διατηρητέο / μνημείο (ΕΝΦΙΑ)", nameof(PropertyItem.Heritage), new List<KeyValuePair<string, string>>
        {
            new("", "— όχι —"), new("monument100", "Ιστορικό διατηρητέο μνημείο ή έργο τέχνης – κτίριο παλαιότερο των 100 ετών"),
            new("preserved1940", "Μνημείο ν.4858/2021 ή διατηρητέο (ν.1577/1985, έως 31.12.2021) πριν από το 1940")
        });
        Section("Στοιχεία Ε9", null);
        Text("ΑΤΑΚ", nameof(PropertyItem.Atak)); Text("ΚΑΕΚ", nameof(PropertyItem.Kaek)); Text("Οδός / θέση", nameof(PropertyItem.Street));
        Text("Δήμος", nameof(PropertyItem.Municipality)); Text("Κοινότητα / οικισμός", nameof(PropertyItem.Community));
        DataContextChanged += (_, _) => Attach();
        Attach();
    }

    void Attach()
    {
        if (current != null) current.PropertyChanged -= Item_Changed;
        current = DataContext as PropertyItem;
        if (current != null) current.PropertyChanged += Item_Changed;
        IsEnabled = current != null; Apply();
    }
    void Item_Changed(object? s, PropertyChangedEventArgs e) { if (e.PropertyName == nameof(PropertyItem.Kind)) Apply(); }
    void Apply()
    {
        foreach (var (el, kinds) in kindSpecific) el.Visibility = current == null || kinds.Contains(current.Kind) ? Visibility.Visible : Visibility.Collapsed;
    }

    void Add(FrameworkElement el, PropKind[]? kinds) { root.Children.Add(el); if (kinds != null) kindSpecific.Add((el, kinds)); }
    void Section(string title, PropKind[]? kinds)
    {
        var t = new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
        t.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
        System.Windows.Automation.AutomationProperties.SetHeadingLevel(t, System.Windows.Automation.AutomationHeadingLevel.Level2);
        var section = new Border { Child = t, Margin = new Thickness(0, 14, 0, 6), Padding = new Thickness(10, 7, 10, 7),
            BorderThickness = new Thickness(3, 0, 0, 0), CornerRadius = new CornerRadius(5) };
        section.SetResourceReference(Border.BackgroundProperty, "CardBrush");
        section.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
        Add(section, kinds);
    }
    static Binding B(string prop) => new(prop) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.LostFocus, ValidatesOnExceptions = false };
    StackPanel Row(string label, FrameworkElement input)
    {
        var sp = new StackPanel { Margin = new Thickness(0, 3, 0, 5) };
        var caption = Ui.Muted(new TextBlock { Text = label, FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 3) });
        System.Windows.Automation.AutomationProperties.SetLabeledBy(input, caption);
        System.Windows.Automation.AutomationProperties.SetName(input, label);
        input.MinHeight = 32;
        if (input is ComboBox combo) combo.MaxDropDownHeight = 320;
        sp.Children.Add(caption); sp.Children.Add(input); return sp;
    }
    void Text(string label, string prop, PropKind[]? kinds = null) { var tb = new TextBox(); tb.SetBinding(TextBox.TextProperty, B(prop)); Add(Row(label, tb), kinds); }
    void Num(string label, string prop, PropKind[]? kinds = null) { var tb = new TextBox(); var b = B(prop); b.Converter = Services.GreekNumberConverter.Instance; b.ValidatesOnExceptions = true; tb.SetBinding(TextBox.TextProperty, b); Add(Row(label, tb), kinds); }
    void Check(string label, string prop, PropKind[]? kinds = null) { var cb = new CheckBox { Content = new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap }, Margin = new Thickness(0, 3, 0, 3) }; System.Windows.Automation.AutomationProperties.SetName(cb, label); cb.SetBinding(CheckBox.IsCheckedProperty, B(prop)); Add(cb, kinds); }
    void StrCombo(string label, string prop, List<KeyValuePair<string, string>> items, PropKind[]? kinds = null)
    {
        var cb = new ComboBox { ItemsSource = items, SelectedValuePath = "Key", DisplayMemberPath = "Value" };
        cb.SetBinding(System.Windows.Controls.Primitives.Selector.SelectedValueProperty, new Binding(prop) { Mode = BindingMode.TwoWay }); Add(Row(label, cb), kinds);
    }
    void Combo(string label, string prop, Type enumType, Dictionary<string, string> labels, PropKind[]? kinds = null)
    {
        var items = Enum.GetValues(enumType).Cast<object>().Select(v => new KeyValuePair<object, string>(v, labels.TryGetValue(v.ToString()!, out var l) ? l : v.ToString()!)).ToList();
        var cb = new ComboBox { ItemsSource = items, SelectedValuePath = "Key", DisplayMemberPath = "Value" };
        cb.SetBinding(System.Windows.Controls.Primitives.Selector.SelectedValueProperty, new Binding(prop) { Mode = BindingMode.TwoWay }); Add(Row(label, cb), kinds);
    }
}
