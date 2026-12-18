using Xunit;
namespace EnfiaPro.Tests;

/// Κάθε σελίδα (UserControl) πρέπει να δημιουργείται χωρίς σφάλμα: ένα σφάλμα στον constructor αφήνει κενή σελίδα (έτσι «χάθηκε» η σελίδα Δωρεάς).
public class ViewConstructionTests
{
    static void Build(Func<object> make)
    {
        Exception? ex = null;
        var t = new Thread(() => { try { make(); } catch (Exception e) { ex = e; } }); t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join();
        Assert.True(ex == null, ex?.ToString());
    }
    [Fact] public void DonationView_Constructs() => Build(() => new EnfiaPro.DonationView(T.Rules()));
    [Fact] public void InheritanceView_Constructs() => Build(() => new EnfiaPro.InheritanceView(T.Rules(), new System.Collections.ObjectModel.ObservableCollection<EnfiaPro.Models.PropertyItem>()));
    [Fact] public void InheritanceWizard_Constructs() => Build(() => new EnfiaPro.InheritanceWizard("01/01/2026"));
    [Fact] public void PropertyForm_WithExemptionPrograms_ConstructsAndBinds() => Build(() => { var f = new EnfiaPro.PropertyForm(new[] { "Kind", "Floor", "Frontage", "LandClass", "FieldUsage", "HouseOnField", "PartialBan" }.ToDictionary(k => k, k => new Dictionary<string, string>()), T.Rules()); f.DataContext = new EnfiaPro.Models.PropertyItem { ExemptionProgram = "soufli", Heritage = "monument100" }; return f; });
    [Fact] public void CommandPalette_Constructs() => Build(() => new EnfiaPro.CommandPalette(new List<(string, string, Action)> { ("Δοκιμή", "Ctrl+K", () => { }) }));
    [Fact] public void DashboardView_Constructs() => Build(() => new EnfiaPro.DashboardView(new List<EnfiaPro.Models.PropertyItem> { new() { Description = "Δοκιμή", Kind = EnfiaPro.Models.PropKind.Building, Area = 80, ZonePrice = 1000, BuildYear = 1990, ObjectiveValue = 80000, OwnershipPct = 100 } },
        T.Rules(), 2026, new EnfiaPro.Models.HouseholdInfo(), new System.Collections.ObjectModel.ObservableCollection<EnfiaPro.Services.E9Declaration>(), null, _ => { }, () => { }, () => { }, new List<string> { "a.enfia" }, _ => { }));
    [Fact] public void E9YearsView_Constructs() => Build(() => new EnfiaPro.E9YearsView(new System.Collections.ObjectModel.ObservableCollection<EnfiaPro.Services.E9Declaration>(), () => new List<EnfiaPro.Models.PropertyItem>(), (_, _) => { }, () => new EnfiaPro.Services.E9Header(), () => "", () => "", () => { }, _ => { }));
    [Fact] public void SettingsWindow_WithUpdateSection_Constructs() => Build(() => new EnfiaPro.SettingsWindow(new EnfiaPro.Services.AppSettings { AppUpdateSource = "https://example.invalid/m.json" }));
    [Fact] public void SourcesWindow_Constructs() => Build(() => new EnfiaPro.SourcesWindow());
    [Fact] public void AiUpdateWindow_Constructs() => Build(() => new EnfiaPro.AiUpdateWindow());
    [Fact] public void TransactionView_Constructs() => Build(() => new EnfiaPro.TransactionView(T.Rules(), 0));
    [Fact] public void E9YearsControlsHaveAutomationNamesAndMaskedIdentity() => Build(() =>
    {
        var years=new System.Collections.ObjectModel.ObservableCollection<EnfiaPro.Services.E9Declaration>();
        var view=new EnfiaPro.E9YearsView(years,()=>new List<EnfiaPro.Models.PropertyItem>(),(_,_)=>{},()=>new EnfiaPro.Services.E9Header(),()=>"",()=>"",()=>{},_=>{});
        IEnumerable<System.Windows.DependencyObject> Walk(System.Windows.DependencyObject root)
        {
            yield return root;
            foreach(var child in System.Windows.LogicalTreeHelper.GetChildren(root).OfType<System.Windows.DependencyObject>())
                foreach(var item in Walk(child))yield return item;
        }
        var elements=Walk(view).ToList();
        var selector=Assert.Single(elements.OfType<System.Windows.Controls.ComboBox>());
        var grid=Assert.Single(elements.OfType<System.Windows.Controls.DataGrid>());
        Assert.False(string.IsNullOrWhiteSpace(System.Windows.Automation.AutomationProperties.GetName(selector)));
        Assert.False(string.IsNullOrWhiteSpace(System.Windows.Automation.AutomationProperties.GetName(grid)));
        Assert.Equal("•••••••78",EnfiaPro.E9YearsView.MaskAfm("012345678"));
        Assert.Equal("•••••••••",EnfiaPro.E9YearsView.MaskAfm("unexpected"));
        return view;
    });
}
