using EnfiaPro.Models;
using EnfiaPro.Services;

namespace EnfiaPro.Tests;

// ΣΗΜΕΙΩΣΗ: οι αναμενόμενες τιμές υπολογίστηκαν με το χέρι από τους συντελεστές του Data/rules.json.
// ΔΕΝ προέρχονται από πραγματικά εκκαθαριστικά ΑΑΔΕ (βλ. ENFIA_PROJECT_CONTEXT.md §6.6)· ελέγχουν
// τη συνέπεια κώδικα ↔ κανόνων και την ακρίβεια decimal, όχι τη νομική ορθότητα των συντελεστών.
static class T
{
    public static Rules Rules() => RulesRepository.Load();
    public static string RulesPath => Path.Combine(AppContext.BaseDirectory, "Data", "rules.json");
}

public class MoneyTests
{
    [Theory]
    [InlineData("0.005", "0.01")]
    [InlineData("0.004", "0.00")]
    [InlineData("2.675", "2.68")]   // το double θα έδινε 2.67· το decimal δίνει 2.68
    [InlineData("-0.005", "-0.01")]
    public void Rounding_AwayFromZero(string input, string expected) =>
        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture),
                     Money.R(decimal.Parse(input, System.Globalization.CultureInfo.InvariantCulture)));
}

public class EnfiaTests
{
    [Fact]
    public void Building_Simple_20PctDiscount()
    {
        var p = new PropertyItem { Description = "Α", Area = 100, ZonePrice = 2000, BuildYear = 2000, ObjectiveValue = 200000, OwnershipPct = 100 };
        var r = new EnfiaCalculator(T.Rules()).Calculate(new[] { p }, 2026);
        Assert.Equal(370.00m, r.MainTax);
        Assert.Equal(0m, r.AdditionalTax);
        Assert.Equal(200000m, r.TotalValue);
        Assert.Equal(20m, r.DiscountPct);
        Assert.Equal(296.00m, r.Final);
        Assert.NotNull(r.Steps);
    }

    [Fact]
    public void Building_AllCoefficients_And_Ownership()
    {
        var p = new PropertyItem
        {
            Area = 100, AuxArea = 20, ZonePrice = 3000, BuildYear = 2020, Floor = FloorKind.F2_3,
            Frontage = Frontage.One, OwnershipPct = 50, ObjectiveValue = 120000
        };
        var r = new EnfiaCalculator(T.Rules()).Calculate(new[] { p }, 2026);
        // (100·1,01 + 20·0,1)=103 × 4,50 × 1,20 × 1,01 × 0,5 = 280,881 → 280,88 (η πρόσοψη ΔΕΝ εφαρμόζεται στους βοηθητικούς χώρους)
        Assert.Equal(280.88m, r.Items[0].MainTax);
        Assert.Equal(54000m, r.TotalValue);   // 120.000 × 50% × Σ.Συνιδιοκτησίας 0,90 (άρθρο 6 παρ.9α ΚΦΠ)
        Assert.Equal(30m, r.DiscountPct);
        Assert.Equal(196.62m, r.Final);
    }

    static PropertyItem B(int year = 2000, double objective = 200000) =>
        new() { Area = 100, ZonePrice = 2000, BuildYear = year, ObjectiveValue = objective, OwnershipPct = 100 };
    static EnfiaResult Calc(PropertyItem p, int taxYear = 2026) => new EnfiaCalculator(T.Rules()).Calculate(new[] { p }, taxYear);

    [Theory]
    [InlineData(1920, 222.00)]   // παλαιότητα > 100 ετών → 0,60 (ΦΕΚ Α΄130/2025 άρθρο 11 Α΄ παρ.2β)
    [InlineData(1928, 296.00)]   // πριν το 1930 → 0,8
    [InlineData(1930, 370.00)]   // 1930 και μετά → κανονικός πίνακας (26+ έτη → 1,00)
    public void Age_Pre1930_And_Over100(int year, double expectedMain) =>
        Assert.Equal(Money.D(expectedMain), Calc(B(year)).MainTax);

    [Theory]
    [InlineData(100000, 30)] [InlineData(150000, 25)] [InlineData(200000, 20)] [InlineData(220000, 20)]
    [InlineData(250000, 20)] [InlineData(250001, 15)] [InlineData(300000, 15)] [InlineData(400000, 10)] [InlineData(400001, 0)]
    public void Discount_ByTotalValue_Article13(double value, double pct) =>
        Assert.Equal(Money.D(pct), Calc(B(2000, value)).DiscountPct);

    [Theory]
    [InlineData(100.0, 37.50)]    // μοναδιαία αξία έως 100 €/τ.μ. → συντελεστής 0,0375
    [InlineData(100.01, 75.00)]   // 100,01–150 → 0,0750
    [InlineData(6.0, 3.70)]       // έως 6 → 0,0037
    [InlineData(6000, 9250.00)]   // ≥5000,01 → 9,2500
    public void Land_TaxIsAreaTimesRate(double unitValue, double expected)
    {
        var land = new PropertyItem { Kind = PropKind.Land, Area = 1000, UnitValue = unitValue, ObjectiveValue = 1000 * unitValue };
        Assert.Equal(Money.D(expected), Calc(land).MainTax);
    }

    [Fact]
    public void UnfinishedBuilding_Factor04() { var p = B(); p.Unfinished = true; Assert.Equal(148.00m, Calc(p).MainTax); }

    [Fact]
    public void LargerVillageIsExemptOnlyFrom2027()
    {
        var p = B(); p.IsMainResidence = true; p.SmallVillage2027 = true; p.Region = "Θεσσαλίας";
        var plain = B();
        Assert.Equal(Calc(plain, 2026).Items[0].MainTax, Calc(p, 2026).Items[0].MainTax);
        Assert.Equal(0m, Calc(p, 2027).Items[0].MainTax);
    }

    [Fact]
    public void SmallVillage_2026_Half_2027_Exempt()
    {
        var p = B(); p.IsMainResidence = true; p.SmallVillage = true; p.Region = "Θεσσαλίας";
        Assert.Equal(185.00m, Calc(p, 2026).Items[0].MainTax);
        Assert.Equal(0m, Calc(p, 2027).Items[0].MainTax);
        p.ObjectiveValue = 400001;   // πάνω από το όριο 400.000 € → καμία μείωση
        Assert.Equal(370.00m, Calc(p, 2026).Items[0].MainTax);
        p.ObjectiveValue = 200000; p.Region = "Αττικής";
        Assert.Equal(370.00m, Calc(p, 2026).Items[0].MainTax);
    }

    [Fact]
    public void NoProperties_ZeroTax()
    {
        var r = new EnfiaCalculator(T.Rules()).Calculate(Array.Empty<PropertyItem>(), 2026);
        Assert.Equal(0m, r.Final);
    }

    [Fact]
    public void HighValue_Surcharge_Applies()
    {
        var p = new PropertyItem { Area = 100, ZonePrice = 2000, BuildYear = 2000, ObjectiveValue = 600000 };
        var r = new EnfiaCalculator(T.Rules()).Calculate(new[] { p }, 2026);
        Assert.Equal(5m, r.SurchargePct);
        Assert.True(r.AdditionalTax > 0);
    }
}

public class TransactionTests
{
    [Fact]
    public void Sale_BasisIsMaxOfPriceAndObjective()
    {
        var x = new TransactionTaxService(T.Rules()).Calculate(TxKind.Sale, 100000m, 120000m);
        Assert.Equal(120000m, x.Basis);
        Assert.Equal(3600m, x.Fma);
        Assert.Equal(108m, x.Municipal);
        Assert.Equal(3708m, x.Total);
    }

    [Fact]
    public void Exchange_HalfRate()
    {
        var x = new TransactionTaxService(T.Rules()).Calculate(TxKind.Sale, 120000m, 100000m, "exchangeEqualValue");
        Assert.Equal(1800m, x.Fma);
        Assert.Equal(1854m, x.Total);
    }
}

public class InheritanceTests
{
    static InheritanceResult Run(DateTime death, string cat, decimal other, bool spouse = false, IEnumerable<PropertyItem>? props = null) =>
        new InheritanceCalculator(T.Rules()).Calculate(death, props ?? Array.Empty<PropertyItem>(), 0m, other, 0m,
            new[] { new Heir { Name = "Χ", Category = cat, SharePct = 100, SpouseOrMinorChild = spouse } });

    [Theory]
    [InlineData("A", 500.00)]      // (200.000−150.000)·1%
    [InlineData("B", 13500.00)]    // 70.000·5% + 100.000·10%
    [InlineData("C", 51600.00)]    // 66.000·20% + 128.000·30%
    public void From2010_Scales(string cat, double expected) =>
        Assert.Equal(Money.D(expected), Run(new DateTime(2020, 1, 1), cat, 200000m).TotalTax);

    [Fact]
    public void From2010_SpouseExemption400k() =>
        Assert.Equal(0m, Run(new DateTime(2020, 1, 1), "A", 200000m, spouse: true).TotalTax);

    [Fact]
    public void Regime2008_RealEstate_AutonomousTaxation()
    {
        var prop = new PropertyItem { ObjectiveValue = 300000, OwnershipPct = 100 };
        // Κατηγορία Α: ακίνητα 1% μετά από αφορολόγητο 95.000 → (300.000−95.000)·1% = 2.050
        Assert.Equal(2050m, Run(new DateTime(2009, 6, 1), "A", 0m, props: new[] { prop }).TotalTax);
    }

    [Fact]
    public void Before2002_Throws() =>
        Assert.Throws<InvalidOperationException>(() => Run(new DateTime(1975, 6, 1), "A", 100000m));

    [Fact]
    public void Debts_ReduceOtherFirst()
    {
        var r = new InheritanceCalculator(T.Rules()).Calculate(new DateTime(2020, 1, 1), Array.Empty<PropertyItem>(), 0m, 250000m, 50000m,
            new[] { new Heir { Category = "A", SharePct = 100 } });
        Assert.Equal(200000m, r.Net);
    }
}

public class TopoAndGeoTests
{
    [Fact]
    public void Topo_Square_AreaAndPerimeter()
    {
        var f = Path.GetTempFileName();
        File.WriteAllLines(f, new[] { "0;0", "100;0", "100;100", "0;100" });
        var (pts, area, per) = TopoService.Load(f);
        Assert.Equal(4, pts.Count); Assert.Equal(10000, area, 6); Assert.Equal(400, per, 6);
        File.Delete(f);
    }

    [Fact]
    public void Topo_DecimalComma_And_Spaces()
    {
        var f = Path.GetTempFileName();
        File.WriteAllLines(f, new[] { "0 0", "10,5 0", "10,5 10", "0 10" });
        Assert.Equal(105, TopoService.Load(f).area, 6);
        File.Delete(f);
    }

    // Έλεγχος εύλογου αποτελέσματος (ΟΧΙ επίσημο σημείο ελέγχου): Αθήνα ≈ 23,7° Α, 38,0° Β.
    [Fact]
    public void Egsa87_Athens_IsPlausible()
    {
        var (lon, lat) = Geo.Egsa87ToWgs84(476000, 4203000);
        Assert.InRange(lon, 23.5, 24.0); Assert.InRange(lat, 37.8, 38.2);
    }

    [Fact]
    public void Egsa87_CentralMeridian_NearLon24()
    {
        var (lon, _) = Geo.Egsa87ToWgs84(500000, 4200000);
        Assert.InRange(lon, 23.99, 24.01);
    }
}

public class ProjectFileTests
{
    [Fact]
    public void RoundTrip_PreservesEverything()
    {
        var d = new ProjectData { Owner = "Δοκιμή", Afm = "123456789", TaxYear = 2025 };
        d.Properties.Add(new PropertyItem
        {
            Description = "Διαμέρισμα", Kind = PropKind.Building, Floor = FloorKind.F4_5, Frontage = Frontage.TwoPlus,
            Area = 85.5, ZonePrice = 2100, OwnershipPct = 50, TopoVertices = new() { (1, 2), (3, 4), (5, 6) }
        });
        var back = ProjectFile.Deserialize(ProjectFile.Serialize(d));
        var p = back.Properties[0];
        Assert.Equal("Δοκιμή", back.Owner); Assert.Equal(2025, back.TaxYear);
        Assert.Equal(FloorKind.F4_5, p.Floor); Assert.Equal(Frontage.TwoPlus, p.Frontage);
        Assert.Equal(85.5, p.Area); Assert.Equal(3, p.TopoVertices.Count); Assert.Equal((5.0, 6.0), p.TopoVertices[2]);
    }

    [Fact]
    public void NewerSchema_IsRejected() =>
        Assert.Throws<InvalidDataException>(() => ProjectFile.Deserialize("{\"schemaVersion\":99,\"properties\":[]}"));
}

public class UsufructTests
{
    [Theory]
    [InlineData(20, 0.8)]    // «έως 20 ετών»
    [InlineData(21, 0.7)]
    [InlineData(30, 0.7)]
    [InlineData(31, 0.6)]
    [InlineData(65, 0.3)]
    [InlineData(80, 0.2)]
    [InlineData(81, 0.1)]
    public void LifeUsufruct_ByAge(int age, double fraction)
    {
        var v = new UsufructService(T.Rules()).Life(100000m, age);
        Assert.Equal(Money.D(fraction) * 100000m, v.Usufruct);
        Assert.Equal(100000m - v.Usufruct, v.BareOwnership);
    }

    [Theory]
    [InlineData(5, 0.25)]
    [InlineData(16, 0.8)]
    [InlineData(40, 0.8)]   // ανώτατο όριο 8/10
    public void TermUsufruct_CappedAt80Pct(int years, double fraction) =>
        Assert.Equal(Money.D(fraction), new UsufructService(T.Rules()).Term(1000m, years).Fraction);
}

public class LawWatchTests
{
    [Fact]
    public void ParseAmendedBy_SplitsFekList() =>
        Assert.Equal(new[] { "Α 228/2025", "Β 5/2026" }, LawWatchService.ParseAmendedBy("---\ntitle: \"x\"\namended_by: \"Α 228/2025,Β 5/2026\"\namended_by_count: \"2\"\n---"));

    [Fact]
    public void ParseAmendedBy_Missing_Empty() => Assert.Empty(LawWatchService.ParseAmendedBy("title: \"x\""));

    [Fact]
    public void Snippet_FindsKeyword_CaseInsensitive()
    {
        var s = LawWatchService.Snippet("γραμμή 1\nΣτο άρθρο 10 του Κώδικα Φορολογίας Περιουσίας (ν. 5219/2025)\nγραμμή 3", new[] { "κώδικα φορολογίας περιουσίας" });
        Assert.NotNull(s); Assert.Contains("ν. 5219/2025", s);
        Assert.Null(LawWatchService.Snippet("τίποτα", new[] { "ΕΝΦΙΑ" }));
    }

    [Fact]
    public void RulesJson_WatchesTheCode_AndDoesNotRegressOnReviewedAmendments()
    {
        var w = T.Rules().LawWatch;
        Assert.Contains(w.Laws, l => l.FekNumber == 130 && l.Year == 2025);
        Assert.Contains("Α 47/2026", w.Laws[0].ReviewedAmendments);   // βρέθηκε μόνο με σάρωση κειμένου – δεν ήταν στο amended_by
        Assert.NotEmpty(w.Keywords);
    }

    // Δοκιμή με δίκτυο: τρέχει μόνο αν οριστεί η μεταβλητή περιβάλλοντος ENFIA_NET_TESTS=1
    [Fact]
    public async Task Live_Check_Runs_AndReviewedItemsAreNotReported()
    {
        if (Environment.GetEnvironmentVariable("ENFIA_NET_TESTS") != "1") return;
        var rep = await new LawWatchService(T.Rules()).CheckAsync();
        Assert.DoesNotContain(rep.Alerts, a => a.Id is "amend:Α 130/2025:Α 228/2025" or "scan:Α 47/2026" or "scan:Α 57/2026");
        File.WriteAllText(Path.Combine(Path.GetTempPath(), "lawwatch_out.txt"), rep.RepoStatus + Environment.NewLine + string.Join(Environment.NewLine, rep.Alerts.Select(a => $"{a.Id} | {a.Title} | {a.Detail}")));
    }
}

public class FirstHomeExemptionTests
{
    static decimal Tax(Heir h, decimal estate = 750000m) =>
        new InheritanceCalculator(T.Rules()).Calculate(new DateTime(2025, 6, 1), Array.Empty<PropertyItem>(), 0m, estate, 0m, new[] { h }).TotalTax;
    static Heir A(Action<Heir>? f = null) { var h = new Heir { Category = "A", SharePct = 100 }; f?.Invoke(h); return h; }

    [Fact] public void NoExemption_Baseline() => Assert.Equal(31500m, Tax(A()));   // 1.500 + 15.000 + 15.000

    [Fact] public void Single_House_Cap200k() =>
        Assert.Equal(14000m, Tax(A(h => { h.FirstHome = true; h.HomeValue = 250000; })));   // φορολογητέο 550.000

    [Fact] public void Married_TwoChildren_Cap300k() =>
        Assert.Equal(11500m, Tax(A(h => { h.FirstHome = true; h.HomeValue = 250000; h.Married = true; h.Children = 2; })));

    [Fact] public void ChildBonus_NotGiven_WhenShareOfHouse() =>
        Assert.Equal(new InheritanceCalculator(T.Rules()).FirstHomeCap(A(h => { h.Married = true; h.Children = 3; h.WholeFullOwnership = false; })), 250000m);

    [Theory]
    [InlineData(0, 250000)] [InlineData(1, 275000)] [InlineData(2, 300000)] [InlineData(3, 330000)] [InlineData(4, 360000)]
    public void Cap_ChildBonuses(int children, double cap) =>
        Assert.Equal(Money.D(cap), new InheritanceCalculator(T.Rules()).FirstHomeCap(A(h => { h.Married = true; h.Children = children; })));

    [Fact] public void Plot_Single_Cap50k() =>
        Assert.Equal(50000m, new InheritanceCalculator(T.Rules()).FirstHomeCap(A(h => h.HomeIsPlot = true)));

    [Fact] public void Disability_10PctReduction() =>
        Assert.Equal(28350m, Tax(A(h => h.Disabled67 = true)));

    [Fact] public void Disability_And_Exemption_TakesLowerTax() =>
        Assert.Equal(14000m, Tax(A(h => { h.Disabled67 = true; h.FirstHome = true; h.HomeValue = 250000; })));
}

public class LowIncomeTests
{
    static PropertyItem Home(double area = 80, double objective = 100000) => new() { Area = area, ZonePrice = 2000, BuildYear = 2000, ObjectiveValue = objective, OwnershipPct = 100 };
    static EnfiaResult Calc(HouseholdInfo? h, PropertyItem? p = null) => new EnfiaCalculator(T.Rules()).Calculate(new[] { p ?? Home() }, 2026, h);
    static HouseholdInfo Hh(Action<HouseholdInfo> f) { var h = new HouseholdInfo { Provided = true }; f(h); return h; }

    [Fact] public void NotProvided_NoReduction() { Assert.Equal(0m, Calc(null).LowIncomePct); Assert.Equal(0m, Calc(new HouseholdInfo()).LowIncomePct); }

    [Fact] public void Single_Income9000_Gets50()
    {
        var r = Calc(Hh(h => h.FamilyIncome = 9000), Home(80, 80000));
        Assert.Equal(50m, r.LowIncomePct);
        // βασικός φόρος 80·3,70=296 → έκπτωση 30% → 207,20 → −50% = 103,60
        Assert.Equal(103.60m, r.Final);
    }

    [Fact] public void Single_Income9001_NoReduction() => Assert.Equal(0m, Calc(Hh(h => h.FamilyIncome = 9001), Home(80, 80000)).LowIncomePct);

    [Fact] public void IncomeLimit_IncreasesPerMember() =>
        Assert.Equal(50m, Calc(Hh(h => { h.Married = true; h.Children = 1; h.FamilyIncome = 11000; })).LowIncomePct);   // 9.000 + 1.000 + 1.000

    [Fact] public void Area_Over150_NoReduction() => Assert.Equal(0m, Calc(Hh(h => h.FamilyIncome = 5000), Home(151)).LowIncomePct);

    [Fact] public void ValueCap_Single_85k() => Assert.Equal(0m, Calc(Hh(h => h.FamilyIncome = 5000), Home(80, 85001)).LowIncomePct);

    [Fact] public void ThreeChildren_Income12000plus_Gets100()
    {
        var r = Calc(Hh(h => { h.Married = true; h.Children = 3; h.FamilyIncome = 16000; }), Home(100, 300000));   // 12.000 + 4·1.000
        Assert.Equal(100m, r.LowIncomePct); Assert.Equal(0m, r.Final);
    }

    [Fact] public void Disability80_Gets100() => Assert.Equal(100m, Calc(Hh(h => { h.Disability80 = true; h.FamilyIncome = 12000; })).LowIncomePct);

    [Fact] public void NotTaxResident_NoReduction() => Assert.Equal(0m, Calc(Hh(h => { h.FamilyIncome = 100; h.TaxResident = false; })).LowIncomePct);

    [Fact] public void ProjectFile_PreservesHousehold()
    {
        var d = new ProjectData { Household = new HouseholdInfo { Provided = true, FamilyIncome = 8000, Children = 2 } };
        var back = ProjectFile.Deserialize(ProjectFile.Serialize(d));
        Assert.True(back.Household.Provided); Assert.Equal(8000m, back.Household.FamilyIncome); Assert.Equal(2, back.Household.Children);
    }
}

// Αντιπαραβολή με δημοσιευμένα παραδείγματα (skai.gr «Μειώσεις στον ΕΝΦΙΑ – αναλυτικά παραδείγματα», έτος φορολογίας 2022):
// διαμερίσματα 20 ετών στον 1ο όροφο. Ο κύριος φόρος ταυτίζεται σε όλα. Η έκπτωση ανά αξία ταυτίζεται όταν η αξία = τ.μ. × τιμή ζώνης,
// εκτός από δύο παραδείγματα (143.000 και 150.000 € → 20% αντί 25%): το δημοσίευμα δεν δίνει την αντικειμενική αξία, η οποία κατά το άρθρο 6 παρ.8.1 ΚΦΠ
// υπολογίζεται με συντελεστές (πρόσοψη, όροφος, επιφάνεια, παλαιότητα…) και όχι ως τ.μ. × τιμή ζώνης.
public class PublishedExamplesTests
{
    static EnfiaResult Run(double area, double zone, double objective)
    {
        var p = new PropertyItem { Area = area, ZonePrice = zone, BuildYear = 2002, Floor = FloorKind.Ground1, ObjectiveValue = objective, OwnershipPct = 100 };
        return new EnfiaCalculator(T.Rules()).Calculate(new[] { p }, 2022);
    }

    [Theory]
    [InlineData(120, 1500, 180000, 352.80, 282.24)]   // Νέα Φιλαδέλφεια
    [InlineData(100, 750, 75000, 210.00, 147.00)]     // Ξάνθη
    [InlineData(100, 1350, 135000, 294.00, 220.50)]   // Καισαριανή
    [InlineData(100, 1300, 130000, 294.00, 220.50)]   // Αιγάλεω
    [InlineData(150, 1350, 202500, 441.00, 352.80)]   // Θεσσαλονίκη (202.500 € → 20%: επιβεβαιώνει το όριο 250.000 €)
    public void MatchesPublishedExamples(double area, double zone, double objective, double main, double final)
    {
        var r = Run(area, zone, objective);
        Assert.Equal(Money.D(main), r.MainTax);
        Assert.Equal(Money.D(final), r.Final);
    }

    [Theory]
    [InlineData(100, 1500, 294.00)]    // Νέα Σμύρνη: κύριος φόρος 294 (το δημοσίευμα δίνει 235,20 μετά από έκπτωση 20%)
    [InlineData(110, 1300, 323.40)]    // Λαύριο: 323,40 → δημοσίευμα 258,72 (20%)
    public void MainTax_MatchesPublishedExamples_DiscountDependsOnOfficialValue(double area, double zone, double main) =>
        Assert.Equal(Money.D(main), Run(area, zone, area * zone).MainTax);
}

public class E9PenaltyTests
{
    static E9AuditService S() => new(T.Rules());

    [Theory]
    [InlineData("094014201", true)]    // ΑΦΜ δοκιμής με έγκυρο ψηφίο ελέγχου (mod 11)
    [InlineData("094014202", false)]
    [InlineData("12345678", false)] [InlineData("000000000", false)] [InlineData("abcdefghi", false)]
    public void Afm_Validation(string afm, bool ok) => Assert.Equal(ok, E9AuditService.ValidAfm(afm));

    [Fact] public void Deadline_Is_31Jan_NextYear() => Assert.Equal(new DateTime(2027, 1, 31), S().Deadline(2026));

    [Fact]
    public void OnTime_NoFine()
    {
        var r = S().Penalties(new PenaltyInput { ChangeYear = 2025, SubmittedOn = new DateTime(2026, 1, 31), Today = new DateTime(2026, 6, 1) });
        Assert.False(r.Late); Assert.Equal(0m, r.Total);
    }

    [Fact]
    public void Late_Submission_100Eur()
    {
        var r = S().Penalties(new PenaltyInput { ChangeYear = 2025, SubmittedOn = new DateTime(2026, 2, 1), Today = new DateTime(2026, 6, 1) });
        Assert.True(r.Late); Assert.Equal(100m, r.E9Fine);
    }

    [Fact]
    public void NotSubmitted_AfterDeadline_100Eur() =>
        Assert.Equal(100m, S().Penalties(new PenaltyInput { ChangeYear = 2024, SubmittedOn = null, Today = new DateTime(2026, 3, 1) }).E9Fine);

    [Fact]
    public void NotSubmitted_BeforeDeadline_NoFine() =>
        Assert.Equal(0m, S().Penalties(new PenaltyInput { ChangeYear = 2025, SubmittedOn = null, Today = new DateTime(2026, 1, 10) }).E9Fine);

    [Theory]
    [InlineData(200, 1000, 0)]       // 4% < 5% → μόνο το πάγιο 100 €
    [InlineData(100, 1000, 10)]      // 10% της διαφοράς: 100×10% = 10
    [InlineData(200, 1000, 20)]      // ακριβώς 20% → κλιμάκιο 5–20% → 10%
    [InlineData(300, 1000, 75)]      // 30% → 25% × 300 = 75
    [InlineData(600, 1000, 300)]     // 60% → 50% × 600 = 300
    public void Inaccurate_PercentScale(double diff, double tax, double expectedPct)
    {
        // 200/1000 = 20% (κλιμάκιο 10%) ⇒ 20· ο πρώτος έλεγχος (4%) δίνεται με άλλο ζεύγος παρακάτω
        var r = S().Penalties(new PenaltyInput { ChangeYear = 2025, SubmittedOn = new DateTime(2026, 1, 5), Inaccurate = true, TaxPerDeclaration = Money.D(tax), TaxDifference = Money.D(diff) });
        Assert.Equal(100m, r.E9Fine);
        if (diff == 200 && tax == 1000) Assert.Equal(20m, r.DifferenceFine); else Assert.Equal(Money.D(expectedPct), r.DifferenceFine);
    }

    [Fact]
    public void Inaccurate_Under5Pct_NoPercentFine() =>
        Assert.Equal(0m, S().Penalties(new PenaltyInput { ChangeYear = 2025, SubmittedOn = new DateTime(2026, 1, 5), Inaccurate = true, TaxPerDeclaration = 1000, TaxDifference = 40 }).DifferenceFine);

    [Theory]
    [InlineData("2026-02-01", "2026-02-28", 1)]   // ακριβώς ένας μήνας
    [InlineData("2026-02-01", "2026-03-01", 2)]   // ένας μήνας και κλάσμα → 2
    [InlineData("2026-02-01", "2026-02-02", 1)]
    [InlineData("2026-02-01", "2026-07-31", 6)]
    public void Interest_MonthsOrFraction(string a, string b, int months) =>
        Assert.Equal(months, E9AuditService.MonthsOrFraction(DateTime.Parse(a), DateTime.Parse(b)));

    [Fact]
    public void Interest_073PerMonth()
    {
        var r = S().Penalties(new PenaltyInput { ChangeYear = 2025, SubmittedOn = new DateTime(2026, 1, 5), UnpaidTax = 1000, EnfiaIssuedOn = new DateTime(2026, 1, 31), PaidOn = new DateTime(2026, 2, 28) });
        Assert.Equal(1, r.MonthsLate); Assert.Equal(7.30m, r.Interest);   // 1000 × 0,73% × 1
    }
}

public class E9ExcelTests
{
    static string Tmp() => Path.Combine(Path.GetTempPath(), "e9test_" + Guid.NewGuid().ToString("N") + ".xlsx");

    [Theory]
    [InlineData("Παπαδόπουλος", "ΠΑΠΑΔΟΠΟΥΛΟΣ")] [InlineData("Αθήνα", "ΑΘΗΝΑ")] [InlineData("Ελευθέριος Βενιζέλου 12", "ΕΛΕΥΘΕΡΙΟΣ ΒΕΝΙΖΕΛΟΥ 12")] [InlineData("Άγιος Ιωάννης", "ΑΓΙΟΣ ΙΩΑΝΝΗΣ")]
    public void Caps_RemovesAccents(string input, string expected) => Assert.Equal(expected, E9Excel.Caps(input));

    [Fact]
    public void Table1_Has40Columns_And_Table2_32() { Assert.Equal(40, E9Excel.Table1.Length); Assert.Equal(32, E9Excel.Table2.Length); }

    [Fact]
    public void Table1_ColumnOrder_MatchesOfficialForm()
    {
        var no = E9Excel.Table1.Select(c => c.No).ToArray();
        Assert.Equal(new[] { "1", "27", "3", "4", "4α", "5", "25" }, no.Take(7));
        Assert.Equal(new[] { "28", "8", "26", "9", "10", "11" }, no.Skip(14).Take(6));
        Assert.Equal(new[] { "22", "30", "31", "32", "33", "24" }, no.Skip(34));
    }

    [Fact]
    public void BuildingRow_MapsColumns()
    {
        var p = new PropertyItem { Atak = "123456", Unit = "ΑΤΤΙΚΗΣ", Municipality = "ΑΘΗΝΑΙΩΝ", Street = "ΣΟΛΩΝΟΣ 5", PostalCode = "10672", Frontage = Frontage.One,
            Area = 85.5, AuxArea = 10, BuildYear = 1998, Floor = FloorKind.F2_3, OwnershipPct = 50 };
        var r = E9Excel.Row1(p);
        Assert.Equal("123456", r[0]); Assert.Equal("Χ", r[7]); Assert.Equal("1", r[14]);
        Assert.Equal("1", r[17]);                 // κατηγορία: κατοικία
        Assert.Equal("2", r[19]);                 // όροφος 2ος
        Assert.Equal("85,50", r[20]); Assert.Equal("10,00", r[21]); Assert.Equal("1998", r[23]);
        Assert.Equal("1", r[24]); Assert.Equal("50,00000", r[25]); Assert.Equal("ΟΧΙ", r[35]); Assert.Equal("1", r[38]); Assert.Equal("1", r[39]);
        Assert.Equal("", r[28]);                  // τα στοιχεία οικοπέδου μένουν κενά
    }

    [Fact]
    public void PlotRow_UsesPlotColumns_AndCategory4()
    {
        var r = E9Excel.Row1(new PropertyItem { Kind = PropKind.Land, Area = 300, OwnershipPct = 100, ApaaCode = "1" });
        Assert.Equal("4", r[17]); Assert.Equal("300,00", r[28]); Assert.Equal("100,00000", r[31]); Assert.Equal("1", r[16]); Assert.Equal("", r[20]);
    }

    [Fact]
    public void FieldRow_PutsAreaInChosenColumn()
    {
        var r = E9Excel.Row2(new PropertyItem { Kind = PropKind.Field, Area = 5000, FieldAreaType = "11", OwnershipPct = 100 });
        Assert.Equal("5000,00", r[12]);   // στήλη (11) ελιές → δεύτερη στήλη επιφάνειας
        Assert.Equal("", r[11]);
    }

    [Fact]
    public void Export_CreatesWorkbook_WithFourSheets_AndHeaders()
    {
        var path = Tmp();
        var props = new[]
        {
            new PropertyItem { Description = "Α", Atak = "111", Area = 70, OwnershipPct = 100, BuildYear = 2000, Unit = "ΑΤΤΙΚΗΣ", Municipality = "ΑΘΗΝΑΙΩΝ" },
            new PropertyItem { Description = "Β", Kind = PropKind.Field, Area = 1000, FieldAreaType = "10", OwnershipPct = 100 }
        };
        E9Excel.Export(path, props, "Παπαδόπουλος", "094014201", new E9Header { Year = "2025", Doy = "Α΄ ΑΘΗΝΩΝ", Kind = "Τροποποιητική", Name = "Γεώργιος", Patronymic = "Ιωάννης" });
        using var wb = new ClosedXML.Excel.XLWorkbook(path);
        Assert.Equal(new[] { "Ε9 - Σελίδα 1", "Πίνακας 1", "Πίνακας 2", "Οδηγίες - Κωδικοί" }, wb.Worksheets.Select(w => w.Name).ToArray());
        var p1 = wb.Worksheet("Ε9 - Σελίδα 1");
        Assert.Contains("ΔΗΛΩΣΗ ΣΤΟΙΧΕΙΩΝ ΑΚΙΝΗΤΩΝ", p1.Cell("C1").GetString());
        Assert.Equal("Χ", p1.Cell("E10").GetString());                 // Τροποποιητική
        Assert.Equal("ΠΑΠΑΔΟΠΟΥΛΟΣ", p1.Cell("B14").GetString());
        var t1 = wb.Worksheet("Πίνακας 1");
        Assert.Equal("(1)", t1.Cell(5, 1).GetString()); Assert.Equal("(24)", t1.Cell(5, 40).GetString());
        Assert.Equal("111", t1.Cell(6, 1).GetString());
        Assert.Equal("", t1.Cell(7, 1).GetString());                    // το γήπεδο ΔΕΝ μπαίνει στον Πίνακα 1
        var t2 = wb.Worksheet("Πίνακας 2");
        Assert.Equal("(22)", t2.Cell(5, 32).GetString()); Assert.Equal("1000,00", t2.Cell(6, 12).GetString());
        File.Delete(path);
    }
}

public class E9SampleExport
{
    // Παράγει δείγμα αρχείου για οπτικό έλεγχο: ENFIA_E9_SAMPLE=<διαδρομή .xlsx>
    [Fact]
    public void WriteSample()
    {
        var path = Environment.GetEnvironmentVariable("ENFIA_E9_SAMPLE"); if (string.IsNullOrEmpty(path)) return;
        var props = new[]
        {
            new PropertyItem { Description = "Διαμέρισμα", Atak = "12345678", Kaek = "050123456789", Unit = "Αττικής", Municipality = "Αθηναίων", Community = "Κουκάκι", Street = "Δημητρακοπούλου 12", PostalCode = "11741",
                Frontage = Frontage.TwoPlus, Street2 = "Βcéας 3", BlockNumber = "45", Floor = FloorKind.F2_3, Area = 78.5, AuxArea = 6, BuildYear = 1992, OwnershipPct = 50, Electrified = true, PowerSupplyNo = "0123456" },
            new PropertyItem { Description = "Οικόπεδο", Kind = PropKind.Land, Atak = "87654321", Unit = "Βοιωτίας", Municipality = "Θηβαίων", Street = "Θέση Άγιος Γεώργιος", Area = 450, OwnershipPct = 100, ApaaCode = "2" },
            new PropertyItem { Description = "Αγροτεμάχιο", Kind = PropKind.Field, Atak = "11112222", Unit = "Βοιωτίας", Municipality = "Θηβαίων", Street = "Θέση Λάκκα", Area = 5200, FieldAreaType = "11", FieldRoadCode = "3", OwnershipPct = 100, FieldIrrigated = true }
        };
        E9Excel.Export(path, props, "Παπαδόπουλος", "094014201", new E9Header { Year = "2025", Doy = "Α΄ Αθηνών", Kind = "Αρχική", Name = "Γεώργιος", Patronymic = "Ιωάννης", Notes = "Δοκιμαστικό δείγμα" });
    }
}

public class FekUrlTests
{
    [Theory]
    [InlineData("Α 130/2025", "https://ia37rg02wpsa01.blob.core.windows.net/fek/01/2025/20250100130.pdf")]
    [InlineData("Β 6492/2024", "https://ia37rg02wpsa01.blob.core.windows.net/fek/02/2024/20240206492.pdf")]
    [InlineData("Γ 1925/2024", "https://ia37rg02wpsa01.blob.core.windows.net/fek/03/2024/20240301925.pdf")]
    [InlineData("Β 519/2025", "https://ia37rg02wpsa01.blob.core.windows.net/fek/02/2025/20250200519.pdf")]
    [InlineData("Δ.Δ.Σ. 1/2013", "")]
    public void FekUrl_MatchesNationalPrintingOfficePattern(string label, string expected) => Assert.Equal(expected, LawWatchService.FekUrl(label));
}

public class Decision2026Tests
{
    static EnfiaResult Calc(IEnumerable<PropertyItem> ps, int year = 2026) => new EnfiaCalculator(T.Rules()).Calculate(ps, year);

    [Fact]
    public void DigitalFee_On_E9Fine()
    {
        var r = new E9AuditService(T.Rules()).Penalties(new PenaltyInput { ChangeYear = 2025, SubmittedOn = new DateTime(2026, 3, 1), Today = new DateTime(2026, 6, 1) });
        Assert.Equal(100m, r.E9Fine); Assert.Equal(2.40m, r.DigitalFee); Assert.Equal(102.40m, r.Total);
    }

    static PropertyItem Res(double value, string cat = "") => new()
    {
        Area = 100, ZonePrice = 2000, BuildYear = 2000, ObjectiveValue = value, OwnershipPct = 100, IsMainResidence = true, SmallVillage = true, Region = "Ηπείρου", CategoryCode = cat
    };

    [Fact]
    public void SmallVillage_Value_IsSummedAcrossAtak_OfTheResidence()
    {
        // κατοικία από δύο ΑΤΑΚ: 250.000 + 200.000 = 450.000 > 400.000 → ΧΩΡΙΣ μείωση (Α.1063/2026)
        var two = Calc(new[] { Res(250000), Res(200000) });
        Assert.All(two.Items, i => Assert.DoesNotContain(i.Notes, n => n.Contains("Μείωση")));
        var ok = Calc(new[] { Res(150000), Res(100000) });          // 250.000 ≤ 400.000 → μείωση 50% και στους δύο
        Assert.All(ok.Items, i => Assert.Contains(i.Notes, n => n.Contains("Μείωση 50%")));
    }

    [Fact]
    public void SmallVillage_Only_Category1or2() =>
        Assert.DoesNotContain(Calc(new[] { Res(100000, "3") }).Items[0].Notes, n => n.Contains("Μείωση"));   // επαγγελματική στέγη ≠ κατοικία
}

public class EtGrApiTests
{
    [Theory]
    [InlineData("Α 130/2025", 1, 130, 2025)] [InlineData("Β 6492/2024", 2, 6492, 2024)] [InlineData("Γ 1925/2024", 3, 1925, 2024)]
    public void ParseFekLabel_Works(string label, int issue, int num, int year) => Assert.Equal((issue, num, year), LawWatchService.ParseFekLabel(label));

    [Fact] public void ParseFekLabel_Invalid_Null() => Assert.Null(LawWatchService.ParseFekLabel("Δ.Δ.Σ. 1/2013"));

    [Fact]
    public void UnwrapEt_DecodesDoubleWrappedJson()
    {
        // μορφή απάντησης του searchetv99: το «data» είναι JSON μέσα σε string
        var body = "{\"status\":\"ok\",\"message\":\"\",\"data\":\"[{\\\"timeline_Direction\\\":\\\"-1\\\",\\\"timeline_PrimaryLabel\\\":\\\"Β 2661/2026\\\"}]\"}";
        using var doc = LawWatchService.UnwrapEt(body)!;
        var e = doc.RootElement[0];
        Assert.Equal("-1", LawWatchService.JStr(e, "timeline_Direction")); Assert.Equal("Β 2661/2026", LawWatchService.JStr(e, "timeline_PrimaryLabel"));
    }

    [Fact] public void UnwrapEt_ErrorStatus_Null() => Assert.Null(LawWatchService.UnwrapEt("{\"status\":\"error\",\"data\":\"\"}"));

    [Theory]
    [InlineData("09/23/2026 00:00:00", 2026, 9, 23)] [InlineData("01/02/2026", 2026, 1, 2)]
    public void EtDate_Parses_UsFormat(string s, int y, int m, int d) => Assert.Equal(new DateTime(y, m, d), LawWatchService.EtDate(s));

    [Fact]
    public void RulesJson_Has_EtSearchConfig()
    {
        var w = T.Rules().LawWatch;
        Assert.True(w.SearchQueries.Count >= 3); Assert.Matches(@"^\d{4}-\d{2}-\d{2}$", w.ReviewedThroughDate);
        Assert.Contains("Β 2661/2026", w.Laws.First(l => l.FekNumber == 130).ReviewedAmendments);
    }

    // Δοκιμή με δίκτυο (ENFIA_NET_TESTS=1): ο γράφος τροποποιήσεων του ET.gr για το ν.5219/2025 πρέπει να είναι προσβάσιμος και να μην δίνει εκκρεμότητες
    [Fact]
    public async Task Live_Check_UsesEtGr_AndHasNoPendingAfterReview()
    {
        if (Environment.GetEnvironmentVariable("ENFIA_NET_TESTS") != "1") return;
        var rep = await new LawWatchService(T.Rules()).CheckAsync();
        File.WriteAllText(Path.Combine(Path.GetTempPath(), "lawwatch_et.txt"), rep.RepoStatus + Environment.NewLine + string.Join(Environment.NewLine, rep.Alerts.Select(a => $"{a.Source} | {a.Id} | {a.Title}")));
        Assert.DoesNotContain(rep.Alerts, a => a.Source.StartsWith("ET.gr") && a.Id.StartsWith("ettl:Α 130/2025"));
    }
}

public class E9YearsTests
{
    static PropertyItem Apt(string atak, double area = 80, double pct = 100) => new()
    {
        Atak = atak, Unit = "Αττικής", Municipality = "Αθηναίων", Street = "Σόλωνος 5", Area = area, OwnershipPct = pct, BuildYear = 1995,
        Floor = FloorKind.F2_3, Frontage = Frontage.One, Electrified = true, PowerSupplyNo = "123456"
    };

    [Fact]
    public void RoundTrip_Export_Then_Import_PreservesData()
    {
        var path = Path.Combine(Path.GetTempPath(), "e9rt_" + Guid.NewGuid().ToString("N") + ".xlsx");
        var props = new[]
        {
            Apt("111", 85.5, 50),
            new PropertyItem { Kind = PropKind.Land, Atak = "222", Unit = "Βοιωτίας", Municipality = "Θηβαίων", Street = "Θέση Χ", Area = 450, OwnershipPct = 100, ApaaCode = "2" },
            new PropertyItem { Kind = PropKind.Field, Atak = "333", Unit = "Βοιωτίας", Municipality = "Θηβαίων", Area = 5200, FieldAreaType = "11", FieldRoadCode = "3", OwnershipPct = 100, FieldIrrigated = true }
        };
        E9Excel.Export(path, props, "Παπαδόπουλος", "094014201", new E9Header { Year = "2025", Kind = "Τροποποιητική", Name = "Γεώργιος", Patronymic = "Ιωάννης", Notes = "σημείωση" });
        var r = E9Import.FromExcel(path); File.Delete(path);
        var d = r.Declaration;
        Assert.Equal(2025, d.Year); Assert.Equal("Τροποποιητική", d.Kind); Assert.Equal("ΠΑΠΑΔΟΠΟΥΛΟΣ", d.Surname); Assert.Equal("094014201", d.Afm); Assert.Equal("ΓΕΩΡΓΙΟΣ", d.Name);
        Assert.Equal(3, d.Properties.Count); Assert.Empty(r.Warnings);
        var a = d.Properties[0];
        Assert.Equal("111", a.Atak); Assert.Equal(PropKind.Building, a.Kind); Assert.Equal(85.5, a.Area); Assert.Equal(50, a.OwnershipPct); Assert.Equal(1995, a.BuildYear);
        Assert.Equal(FloorKind.F2_3, a.Floor); Assert.Equal(Frontage.One, a.Frontage); Assert.True(a.Electrified); Assert.Equal("123456", a.PowerSupplyNo); Assert.Equal("ΣΟΛΩΝΟΣ 5", a.Street);
        var l = d.Properties[1]; Assert.Equal(PropKind.Land, l.Kind); Assert.Equal(450, l.Area); Assert.Equal("2", l.ApaaCode); Assert.Equal("4", l.CategoryCode);
        var f = d.Properties[2]; Assert.Equal(PropKind.Field, f.Kind); Assert.Equal(5200, f.Area); Assert.Equal("11", f.FieldAreaType); Assert.True(f.FieldIrrigated); Assert.Equal("3", f.FieldRoadCode);
    }

    [Fact]
    public void Import_UnknownLayout_WarnsAndSkips()
    {
        var path = Path.Combine(Path.GetTempPath(), "e9bad_" + Guid.NewGuid().ToString("N") + ".xlsx");
        using (var wb = new ClosedXML.Excel.XLWorkbook())
        {
            var ws = wb.AddWorksheet("Χ"); for (int i = 0; i < 9; i++) ws.Cell(1, i + 1).Value = $"({i + 1})"; ws.Cell(2, 1).Value = "x"; wb.SaveAs(path);
        }
        var r = E9Import.FromExcel(path); File.Delete(path);
        Assert.Empty(r.Declaration.Properties); Assert.NotEmpty(r.Warnings);
    }

    [Theory]
    [InlineData("85,50", 85.5)] [InlineData("85.5", 85.5)] [InlineData("1.234,50", 1234.5)] [InlineData("50,00000", 50)] [InlineData("", 0)]
    public void ParseNum_GreekAndInvariant(string s, double v) => Assert.Equal(v, E9Rows.ParseNum(s), 6);

    [Fact]
    public void Compare_DetectsNew_Changed_Deleted()
    {
        var prev = new[] { Apt("1"), Apt("2"), Apt("3") };
        var cur = new[] { Apt("1"), Apt("2", area: 90), Apt("4") };
        var ch = E9Tools.Compare(prev, cur);
        Assert.Equal(3, ch.Count);
        Assert.Equal("1", ch.Single(c => c.Key == "ATAK:4").Code);
        var changed = ch.Single(c => c.Key == "ATAK:2"); Assert.Equal("2", changed.Code); Assert.Equal("(12) ΚΤΙΣΜΑ - ΕΠΙΦΑΝΕΙΑ (τ.μ.) ΚΥΡΙΟΙ ΧΩΡΟΙ: 80,00 → 90,00", Assert.Single(changed.Fields));
        Assert.Equal("3", ch.Single(c => c.Key == "ATAK:3").Code);
    }

    [Fact]
    public void Compare_Identical_NoChanges() => Assert.Empty(E9Tools.Compare(new[] { Apt("1") }, new[] { Apt("1") }));

    [Fact]
    public void ChangeDeclaration_SetsCodes_AndKeepsDeletedFromPrevious()
    {
        var ch = E9Tools.Compare(new[] { Apt("1"), Apt("3", 60) }, new[] { Apt("1", 99) });
        var list = E9Tools.ChangeDeclaration(ch);
        Assert.Equal(2, list.Count);
        Assert.Equal(("1", "2"), (list.First(p => p.Atak == "1").Atak, list.First(p => p.Atak == "1").ChangeCode));
        var del = list.First(p => p.Atak == "3"); Assert.Equal("3", del.ChangeCode); Assert.Equal(60, del.Area);
    }

    [Fact]
    public void Compare_WithoutAtak_UsesAddressKey()
    {
        PropertyItem N(double a) => new() { Unit = "Αττικής", Municipality = "Αθηναίων", Street = "Σόλωνος 5", Area = a, OwnershipPct = 100 };
        Assert.Single(E9Tools.Compare(new[] { N(50) }, new[] { N(60) }), c => c.Code == "2");
    }

    [Fact]
    public void Transfer_Fields_InFormOrder_OnlyFilled()
    {
        var f = E9Tools.Fields(Apt("111"));
        Assert.Equal("1", f[0].No); Assert.Equal("111", f[0].Value);
        Assert.Contains(f, x => x.No == "9" && x.Value == "1");
        Assert.DoesNotContain(f, x => x.Value == "");
        var idx = f.Select(x => x.No).ToList(); Assert.True(idx.IndexOf("3") < idx.IndexOf("5") && idx.IndexOf("5") < idx.IndexOf("12"));
    }

    [Fact]
    public void Tsv_Header_And_Row_Have_Equal_Column_Count()
    {
        var lines = E9Tools.Tsv(new[] { Apt("1") }, fields: false).Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, lines.Length); Assert.Equal(40, lines[0].Split('\t').Length); Assert.Equal(40, lines[1].Split('\t').Length);
    }

    [Fact]
    public void ProjectFile_Preserves_E9Declarations()
    {
        var d = new ProjectData(); d.E9Declarations.Add(new E9Declaration { Year = 2024, Kind = "Αρχική", Properties = { Apt("9") } });
        var back = ProjectFile.Deserialize(ProjectFile.Serialize(d));
        Assert.Single(back.E9Declarations); Assert.Equal(2024, back.E9Declarations[0].Year); Assert.Equal("9", back.E9Declarations[0].Properties[0].Atak);
    }
}

public class LawWatchFilterTests
{
    [Theory]
    [InlineData("Α 130/2025", true)]
    [InlineData("Β 4326/2025", true)]
    [InlineData("Γ 3201/2026", false)]
    [InlineData("Δ 100/2026", false)]
    public void OnlyAandBIssuesCanChangeRules(string label, bool expected) => Assert.Equal(expected, EnfiaPro.Services.LawWatchService.IsRuleIssue(label));
}

public class FirstHomeTests
{
    static TransactionTaxService Svc() => new(T.Rules());

    [Fact]
    public void Single_Within200k_FullyExempt()
    {
        var x = Svc().Calculate(TxKind.Sale, 180000m, 150000m, "", new FirstHomeInput(FamilyStatus.Single, 0, false, false));
        Assert.Equal(0m, x.Total);
    }

    [Fact]
    public void Married_TwoKids_Above_TaxOnlyExcess()
    {
        // όριο 250.000 + 2×25.000 = 300.000· αξία 320.000 → φόρος στις 20.000: 3% = 600, εισφορά 3% = 18
        var x = Svc().Calculate(TxKind.Sale, 320000m, 100000m, "", new FirstHomeInput(FamilyStatus.Married, 2, false, false));
        Assert.Equal(600m, x.Fma); Assert.Equal(18m, x.Municipal); Assert.Equal(618m, x.Total);
    }

    [Fact]
    public void ThirdChild_Adds30k_AndDisabledMarried275k()
    {
        var r = Svc().FirstHome(new FirstHomeInput(FamilyStatus.Married, 3, true, false), 1m);
        Assert.Equal(275000m + 25000m + 25000m + 30000m, r.Cap);
    }

    [Fact]
    public void SingleDisabled_GetsMarriedCap250k()
        => Assert.Equal(250000m, Svc().FirstHome(new FirstHomeInput(FamilyStatus.Single, 0, true, false), 1m).Cap);

    [Fact]
    public void Plot_Caps()
    {
        Assert.Equal(50000m, Svc().FirstHome(new FirstHomeInput(FamilyStatus.Single, 0, false, true), 1m).Cap);
        Assert.Equal(100000m + 10000m + 10000m + 15000m, Svc().FirstHome(new FirstHomeInput(FamilyStatus.Married, 3, false, true), 1m).Cap);
    }

    [Fact]
    public void OwnedAreaAboveLimit_NoExemption()
    {
        // 70 + 25 (1 τέκνο) = 95 τ.μ. όριο· 120 τ.μ. ιδιόκτητα → χωρίς απαλλαγή
        var r = Svc().FirstHome(new FirstHomeInput(FamilyStatus.Married, 1, false, false, 120), 200000m);
        Assert.False(r.AreaOk); Assert.Equal(200000m, r.Taxable);
    }
}

public class UseBanTests
{
    static PropertyItem B(UseBan ban) => new() { Kind = PropKind.Building, Area = 100, ZonePrice = 1500, BuildYear = 2000, ObjectiveValue = 150000, OwnershipPct = 100, PartialBan = ban };
    [Fact]
    public void PartialBan_ReducesMainTax()
    {
        var c = new EnfiaCalculator(T.Rules());
        decimal full = c.Calculate(new[] { B(UseBan.None) }, 2026).Items[0].MainTax;
        Assert.Equal(Money.R(full * 0.7m), c.Calculate(new[] { B(UseBan.PartialOutsidePlan) }, 2026).Items[0].MainTax);
        Assert.Equal(Money.R(full * 0.4m), c.Calculate(new[] { B(UseBan.PartialInsidePlan) }, 2026).Items[0].MainTax);
    }
}

public class DonationTests
{
    static DonationCalculator C() => new(T.Rules());
    static readonly DateTime D = new(2026, 6, 1);

    [Fact] public void CatA_RealEstate_800kExempt_10pctAbove()
        => Assert.Equal(20000m, C().Calculate(D, "A", DonationAsset.RealEstate, 1000000m).Tax);

    [Fact] public void CatA_Under800k_NoTax()
        => Assert.Equal(0m, C().Calculate(D, "A", DonationAsset.MoneyViaBank, 500000m).Tax);

    [Fact] public void CatA_PriorDonation_Counts()
        => Assert.Equal(10000m, C().Calculate(D, "A", DonationAsset.RealEstate, 100000m, 800000m).Tax);

    [Fact] public void CatA_CashOutsideBank_Flat10()
        => Assert.Equal(10000m, C().Calculate(D, "A", DonationAsset.MoneyOther, 100000m).Tax);

    [Fact] public void CatC_Money_40pct()
        => Assert.Equal(40000m, C().Calculate(D, "C", DonationAsset.MoneyViaBank, 100000m).Tax);

    [Fact] public void CatB_RealEstate_UsesScale()
        => Assert.Equal(5500m, C().Calculate(D, "B", DonationAsset.RealEstate, 120000m).Tax);

    [Fact] public void FirstHomeParentalGrant_ReducesBase()
    {
        var r = C().Calculate(D, "B", DonationAsset.RealEstate, 250000m, 0m, new Heir { FirstHome = true, HomeValue = 250000m });
        Assert.Equal(200000m, r.FirstHomeExempt); Assert.Equal(50000m, r.TaxableBase);
    }
}

public class InheritanceFullExemptionTests
{
    [Fact]
    public void FullyExemptHeir_PaysNothing()
    {
        var r = new InheritanceCalculator(T.Rules()).Calculate(new DateTime(2026, 3, 1), new List<PropertyItem>(), 0m, 500000m, 0m, new[] { new Heir { Name = "Χ", Category = "C", FullyExempt = true } });
        Assert.Equal(0m, r.TotalTax);
    }
}

public class ThraceAgriTests
{
    static TransactionTaxService Svc() => new(T.Rules());
    [Fact] public void Agricultural_FullyExempt()
        => Assert.Equal(0m, Svc().Calculate(TxKind.Sale, 50000m, 40000m, "", null, true).Total);
    [Fact] public void Thrace_IgnoresOwnedArea()
    {
        var r = Svc().FirstHome(new FirstHomeInput(FamilyStatus.Single, 0, false, false, 500, true), 150000m);
        Assert.True(r.AreaOk); Assert.Equal(0m, r.Taxable);
    }
}

public class InstalmentTests
{
    [Fact]
    public void IssueBefore15th_FirstDueEndOfSameMonth_LastFebruary()
    {
        var s = EnfiaInstalments.Schedule(1100m, new DateTime(2026, 4, 10));
        Assert.Equal(new DateTime(2026, 4, 30), s[0].Due);
        Assert.Equal(11, s.Count);                       // Απρ→Φεβ
        Assert.Equal(new DateTime(2027, 2, 26), s[^1].Due);   // 28/2/2027 = Κυριακή → Παρασκευή 26
        Assert.Equal(1100m, s.Sum(x => x.Amount));
    }

    [Fact] public void IssueAfter15th_StartsNextMonth()
        => Assert.Equal(new DateTime(2026, 5, 29), EnfiaInstalments.Schedule(600m, new DateTime(2026, 4, 20))[0].Due);

    [Fact] public void MinInstalment10Eur_ReducesCount()
        => Assert.Equal(3, EnfiaInstalments.Schedule(35m, new DateTime(2026, 4, 10)).Count);

    [Fact] public void TaxUpTo1Eur_NotDue()
        => Assert.Empty(EnfiaInstalments.Schedule(1m, new DateTime(2026, 4, 10)));
}

public class FieldTaxTests
{
    static PropertyItem F(double area, double aba, FieldUse use, FieldHouse house = FieldHouse.None, bool irr = false) =>
        new() { Kind = PropKind.Field, Area = area, FieldBaseValue = aba, FieldUsage = use, HouseOnField = house, FieldIrrigated = irr, OwnershipPct = 100 };
    static decimal Tax(PropertyItem p) => new EnfiaCalculator(T.Rules()).FieldTax(p, new List<string>());

    [Fact] public void Cultivation_10000sqm_ABA1_5()
        => Assert.Equal(Money.R(10000m * 0.001m * 1.5m * 2m), Tax(F(10000, 4, FieldUse.Cultivation)));   // Α.Β.Α. 4 → Σ.Θ. 1,5 · Σ.Χ. 2 → 30 €

    [Fact] public void Forest_LowABA() => Assert.Equal(1m, Tax(F(10000, 0.3, FieldUse.Forest)));          // 10000×0,001×1,0×0,1

    [Fact] public void Irrigated_Adds10pct() => Assert.Equal(33m, Tax(F(10000, 4, FieldUse.Cultivation, FieldHouse.None, true)));

    [Fact] public void House_x5_UpTo10000sqm()
        => Assert.Equal(Money.R((10000m * 5m + 5000m) * 0.001m * 1.5m * 2m), Tax(F(15000, 4, FieldUse.Cultivation, FieldHouse.WithHouse)));
}

public class SpecialBuildingTests
{
    [Fact]
    public void SpecialBuilding_AreaReducedPerBracket()
    {
        var c = new EnfiaCalculator(T.Rules());
        var norm = new PropertyItem { Kind = PropKind.Building, Area = 2000, ZonePrice = 1000, BuildYear = 2000, Floor = FloorKind.Ground1, Frontage = Frontage.None, ObjectiveValue = 1000000, OwnershipPct = 100 };
        var spec = new PropertyItem { Kind = PropKind.Building, Area = 2000, ZonePrice = 1000, BuildYear = 2000, Frontage = Frontage.None, ObjectiveValue = 1000000, OwnershipPct = 100, SpecialBuilding = true };
        // 500×1 + 1000×0,8 + 500×0,75 = 1675 τ.μ. × 0,5 = 837,5
        decimal ratio = c.Calculate(new[] { spec }, 2026).Items[0].MainTax / c.Calculate(new[] { norm }, 2026).Items[0].MainTax;
        Assert.InRange(ratio, 0.41m, 0.42m);   // 837,5/2000 = 0,41875 (το Ισόγειο έχει συντελεστή 1,00 και πρόσοψη 0 → 1,00)
    }
}

public class ClawbackTests
{
    [Fact]
    public void Clawback_UsesLargerOfThenAndNow()
    {
        var s = new TransactionTaxService(T.Rules());
        Assert.Equal(7500m, s.Clawback(200000m, 200000m, 250000m).Fma);   // 3% × 250.000
        Assert.Equal(6000m, s.Clawback(200000m, 200000m, 150000m).Fma);                    // τότε μεγαλύτερο: 3% × 200.000
    }
    [Fact] public void Clawback_Proportional()
        => Assert.Equal(3000m, new TransactionTaxService(T.Rules()).Clawback(100000m, 200000m, 180000m).Fma);   // ratio 0,5 → 90.000 < 100.000 → 3% × 100.000
}

public class ResidenceValueTests
{
    static ResidenceValueService S() => new(T.Rules());
    [Fact]
    public void BasicApartment_2ndFloor_NewBuilding()
    {
        // 1.500 €/τ.μ. × 80 τ.μ. × πρόσοψη 1,00 × όροφος 2ος (Σ.Ε.<1,5 → 1,05) × επιφάνεια 1,00 × παλαιότητα 0 έτη 1,00 = 126.000
        var r = S().Calculate(new ResidenceInput(1500m, 80m, 0m, 2, 1.0, Frontage.One, 0));
        Assert.Equal(126000m, r.Value);
    }
    [Fact]
    public void OldApartment_AgeAndAreaCoefs()
    {
        // 2.000 × 120 × πρόσοψη 1,05 × ισόγειο (Σ.Ε. 2 → 1,20) × επιφάνεια 1,05 × παλαιότητα 30 έτη 0,60 = 190.512
        var r = S().Calculate(new ResidenceInput(2000m, 120m, 0m, 0, 2.0, Frontage.TwoPlus, 30));
        Assert.Equal(190512m, r.Value);
    }
    [Fact] public void AuxAreaCounts20pct()
        => Assert.Equal(Money.R(1000m * 110m * 1.0m * 0.9m * 1.0m * 0.8m), S().Calculate(new ResidenceInput(1000m, 100m, 50m, 0, 1.0, Frontage.One, 8)).Value);   // 100 + 20% × 50 = 110 τ.μ.
    [Fact] public void CoOwnership_Applies090_AndShare()
        => Assert.Equal(Money.R(1000m * 100m * 1.0m * 0.9m * 1.0m * 1.0m * 0.9m * 0.5m), S().Calculate(new ResidenceInput(1000m, 100m, 0m, 0, 1.0, Frontage.One, 0, false, false, false, 50)).Value);
}

public class CreditSurchargeTests
{
    static PropertyItem B(bool credit, bool leased = false, string cat = "1") => new() { Kind = PropKind.Building, CategoryCode = cat, Area = 100, ZonePrice = 1500, BuildYear = 2000, ObjectiveValue = 150000, OwnershipPct = 100, CreditSurcharge = credit, LeasedSixMonths = leased };
    static decimal Main(PropertyItem p, int y = 2026) => new EnfiaCalculator(T.Rules()).Calculate(new[] { p }, y).Items[0].MainTax;
    [Fact] public void Residence_Doubled() => Assert.Equal(Money.R(Main(B(false)) * 2m), Main(B(true)));
    [Fact] public void Leased_Excluded() => Assert.Equal(Main(B(false)), Main(B(true, true)));
    [Fact] public void OutsideYears_NoSurcharge() => Assert.Equal(Main(B(false), 2029), Main(B(true), 2029));
    [Fact] public void AgriSpecial_ZeroTax()
        => Assert.Equal(0m, Main(new PropertyItem { Kind = PropKind.Building, SpecialBuilding = true, AgriculturalUse = true, Area = 800, ZonePrice = 1000, BuildYear = 2000, ObjectiveValue = 100000, OwnershipPct = 100 }));
}

public class PlotValueTests
{
    static ResidenceValueService S() => new(T.Rules());
    [Fact] public void EmptyPlot_Basic()   // 1 × 200 € × 1,00 × 300 τ.μ. = 60.000
        => Assert.Equal(60000m, S().Plot(new PlotInput(1.0, 200m, 300m, Frontage.One, PlotCondition.Normal, 0.8, 0m)).Value);
    [Fact] public void ResidualPlot_UsesSpao()   // κτισμένα 120 / (300×0,8=240) → Σ.Π.Α.Ο. 0,5 → 30.000
        => Assert.Equal(30000m, S().Plot(new PlotInput(1.0, 200m, 300m, Frontage.One, PlotCondition.Normal, 0.8, 120m)).Value);
    [Fact] public void ExhaustedSao_NoValue()
        => Assert.Equal(0m, S().Plot(new PlotInput(1.0, 200m, 300m, Frontage.One, PlotCondition.Normal, 0.8, 240m)).Value);
    [Fact] public void NotBuildableNoFix_060()
        => Assert.Equal(36000m, S().Plot(new PlotInput(1.0, 200m, 300m, Frontage.One, PlotCondition.NotBuildableNoFix, 0.8, 0m)).Value);
}

public class LegalEntityTests
{
    static PropertyItem B(bool biz = false, bool ex = false) => new() { Kind = PropKind.Building, Area = 100, ZonePrice = 1500, BuildYear = 2000, ObjectiveValue = 200000, OwnershipPct = 100, BusinessOwnUse = biz, Exempt = ex };
    static EnfiaResult Calc(PropertyItem p, int kind) => new EnfiaCalculator(T.Rules()).Calculate(new[] { p }, 2026, new HouseholdInfo { EntityKind = kind });
    [Fact] public void LegalEntity_Supplementary55permille() { var r = Calc(B(), 1); Assert.Equal(1100m, r.AdditionalTax); Assert.Equal(r.MainTax + 1100m, r.Final); }
    [Fact] public void BusinessUse_1permille() => Assert.Equal(200m, Calc(B(true), 1).AdditionalTax);
    [Fact] public void NonProfit_35permille() => Assert.Equal(700m, Calc(B(), 2).AdditionalTax);
    [Fact] public void Exempt_NoSupplementary() => Assert.Equal(0m, Calc(B(false, true), 1).AdditionalTax);
}

public class StorageValueTests
{
    static ResidenceValueService S() => new(T.Rules());
    [Fact] public void Storage_Ground_UsesSeTimes030()   // 1000 × 20 × (1,0×0,30) × 1,0 = 6.000
        => Assert.Equal(6000m, S().Storage(new ResidenceInput(1000m, 20m, 0m, 0, 1.0, Frontage.One, 0)).Value);
    [Fact] public void Storage_Basement_Se2() => Assert.Equal(Money.R(1000m * 10m * (2.0m * 0.15m) * 0.9m), S().Storage(new ResidenceInput(1000m, 10m, 0m, -1, 2.0, Frontage.One, 8)).Value);
    [Fact] public void Storage_FirstFloor_Se4_AgeAndUnfinished()
        => Assert.Equal(Money.R(500m * 30m * 1.15m * 0.75m * 0.8m), S().Storage(new ResidenceInput(500m, 30m, 0m, 1, 4.0, Frontage.One, 22, false, false, true)).Value);
}


public class HistoricalInheritanceTests
{
    static InheritanceResult Run(DateTime death, Heir h, decimal other = 0m, decimal unlisted = 0m, decimal shares = 0m, IEnumerable<PropertyItem>? re = null)
    {
        h.SharePct = 100;
        return new InheritanceCalculator(T.Rules()).Calculate(death, re ?? Array.Empty<PropertyItem>(), shares, other, 0m, new[] { h }, 0, unlisted);
    }
    static PropertyItem Estate(double v) => new() { Kind = PropKind.Building, ObjectiveValue = v, OwnershipPct = 100 };

    [Fact] public void Y2003_CatA_Scale20_60_220() => Assert.Equal(6000m, Run(new DateTime(2005, 3, 1), new Heir { Category = "A" }, 100000m).TotalTax);
    [Fact] public void Y2003_CatB_Scale() => Assert.Equal(12500m, Run(new DateTime(2006, 3, 1), new Heir { Category = "B" }, 100000m).TotalTax);
    [Fact] public void Y2003_Spouse_300kExempt() => Assert.Equal(10000m, Run(new DateTime(2007, 3, 1), new Heir { Category = "A", SpouseOrMinorChild = true }, 350000m).TotalTax);
    [Fact] public void Y2002_CatA_UsesEuroScale2948()   // ν.2948/2001: Α΄ 20.000@0, έως 53.000@5% → (50.000−20.000)×5%
        => Assert.Equal(1500m, Run(new DateTime(2002, 6, 1), new Heir { Category = "A" }, 50000m).TotalTax);
    [Fact] public void Y2002_CatC_MapsToDelta() // 2002 Δ΄ = «Γ»: 1.200.000 δρχ. αφορολόγητο
        => Assert.Equal(2240m, Run(new DateTime(2002, 6, 1), new Heir { Category = "C" }, 10000m).TotalTax);   // Δ΄: (10.000 − 3.600) × 35%
    [Fact] public void Y2009_RealEstate_1pct_After95k() =>
        Assert.Equal(1050m, Run(new DateTime(2009, 3, 1), new Heir { Category = "A" }, 0m, 0m, 0m, new[] { Estate(200000) }).TotalTax);
    [Fact] public void Y2009_ExemptionCascadesToOtherAssets() =>   // 50.000 λοιπά: αφορολόγητο 95.000 απορροφά τα πρώτα 50.000 → 0
        Assert.Equal(0m, Run(new DateTime(2009, 3, 1), new Heir { Category = "A" }, 50000m).TotalTax);
    [Fact] public void Y2009_UnlistedShares_12pct() =>
        Assert.Equal(1200m + 1050m, Run(new DateTime(2009, 3, 1), new Heir { Category = "A" }, 0m, 100000m, 0m, new[] { Estate(200000) }).TotalTax);
    [Fact] public void Y2009_Disability_Minus2000() =>
        Assert.Equal(50m, Run(new DateTime(2009, 3, 1), new Heir { Category = "A", Disabled67 = true }, 0m, 0m, 0m, new[] { Estate(300000) }).TotalTax);   // (300.000−95.000)×1% = 2.050 − 2.000 = 50
    [Fact] public void Y2012_StillCurrentScale() => Assert.Equal(1500m, Run(new DateTime(2012, 5, 1), new Heir { Category = "A" }, 300000m).TotalTax);
}

public class DonationHistoryTests
{
    static DonationCalculator C() => new(T.Rules());
    [Fact] public void Y2023_CatA_800kRule()
        => Assert.Equal(20000m, C().Calculate(new DateTime(2023, 5, 1), "A", DonationAsset.RealEstate, 1000000m).Tax);
    [Fact] public void Sep2021_StillScaleRegime()
        => Assert.Equal(1500m, C().Calculate(new DateTime(2021, 9, 30), "A", DonationAsset.RealEstate, 300000m).Tax);
    [Fact] public void Before2002_Throws()
        => Assert.Throws<InvalidOperationException>(() => C().Calculate(new DateTime(1975, 5, 1), "A", DonationAsset.RealEstate, 100000m));
    [Fact] public void Y2005_Donation_UsesInheritanceScale3091() => Assert.Equal(6000m, C().Calculate(new DateTime(2005, 5, 1), "A", DonationAsset.RealEstate, 100000m).Tax);
    [Fact] public void Y2009_CatA_Scale() => Assert.Equal(9250m, C().Calculate(new DateTime(2009, 5, 1), "A", DonationAsset.RealEstate, 200000m).Tax);
    [Fact] public void Y2015_CatB_UsesInheritanceScale() => Assert.Equal(5500m, C().Calculate(new DateTime(2015, 5, 1), "B", DonationAsset.RealEstate, 120000m).Tax);
    [Fact] public void Y2015_Money_CatC_40pct() => Assert.Equal(4000m, C().Calculate(new DateTime(2015, 5, 1), "C", DonationAsset.MoneyViaBank, 10000m).Tax);
}

public class HistoricalWarningTests
{
    [Fact] public void Enfia_PreKfpYear_Warns()
    {
        var r = new EnfiaCalculator(T.Rules()).Calculate(new[] { new PropertyItem { Kind = PropKind.Building, Area = 80, ZonePrice = 1000, BuildYear = 1990, ObjectiveValue = 90000, OwnershipPct = 100 } }, 2019);
        Assert.Contains(r.Warnings, w => w.Contains("ν.4223/2013"));
    }
    [Fact] public void Transaction_PreKfpDate_Warns()
    {
        var x = new TransactionTaxService(T.Rules()).Calculate(TxKind.Sale, 100000m, 90000m, "", null, false, new DateTime(2019, 1, 1));
        Assert.Contains(x.Notes, n => n.Contains("2019"));
    }
}

public class AppXamlSmokeTests
{
    // Διπλός ορισμός implicit Style (π.χ. 2× TargetType="TabItem") προκαλεί XamlParseException και η εφαρμογή δεν ανοίγει (σφάλμα 2.2.0–2.2.2)
    [Fact]
    public void AppXaml_HasNoDuplicateImplicitStyles()
    {
        var dir = AppContext.BaseDirectory; string? f = null;
        for (var d = new DirectoryInfo(dir); d != null; d = d.Parent) if (File.Exists(Path.Combine(d.FullName, "App.xaml"))) { f = Path.Combine(d.FullName, "App.xaml"); break; }
        Assert.NotNull(f);
        var doc = System.Xml.Linq.XDocument.Load(f!);
        System.Xml.Linq.XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var keys = doc.Descendants().Where(e => e.Name.LocalName == "Style" && e.Attribute(x + "Key") == null && e.Attribute("TargetType") != null).Select(e => e.Attribute("TargetType")!.Value).ToList();
        Assert.Equal(keys.Count, keys.Distinct().Count());
    }
}

public class IntestateInfoTests
{
    [Fact] public void InheritanceRegimeInfo_NewLawNotInTaxRules() => Assert.NotNull(new InheritanceCalculator(T.Rules()).RegimeFor(new DateTime(2026, 10, 1)).Law);
}

public class KinshipTests
{
    static decimal Tax(DateTime d, string rel, decimal v = 100000m)
        => new InheritanceCalculator(T.Rules()).Calculate(d, Array.Empty<PropertyItem>(), 0m, v, 0m, new[] { new Heir { Relation = rel, SharePct = 100 } }).TotalTax;
    [Fact] public void Grandchild_IsA_From2006_ButBefore_B() { Assert.Equal(0m, Tax(new DateTime(2012, 1, 1), "grandchild")); Assert.Equal(1000m, Tax(new DateTime(2006, 1, 1), "grandchild")); Assert.Equal(12500m, Tax(new DateTime(2005, 12, 31), "grandchild")); }
    [Fact] public void Sibling_IsB() => Assert.Equal(3500m, Tax(new DateTime(2020, 1, 1), "sibling"));
    [Fact] public void Stranger_IsC() => Assert.Equal(21600m, Tax(new DateTime(2020, 1, 1), "other"));
    [Fact] public void Spouse_Gets400kExemption() => Assert.Equal(0m, Tax(new DateTime(2020, 1, 1), "spouse", 380000m));
    [Fact] public void AdultChild_NoSpecialExemption() => Assert.Equal(1500m, Tax(new DateTime(2020, 1, 1), "child", 300000m));
}

public class RelativeTransferTests
{
    [Fact] public void FirstHome_NotGranted_BetweenCloseRelatives()
    {
        var r = new TransactionTaxService(T.Rules()).FirstHome(new FirstHomeInput(FamilyStatus.Single, 0, false, false, 0, false, true), 100000m);
        Assert.Equal(100000m, r.Taxable);
    }
}

public class ReducedRateTests
{
    [Theory]
    [InlineData("distributionAmongCoOwners", 750)]
    [InlineData("companyDissolution", 750)]
    [InlineData("expropriation", 1500)]
    [InlineData("merger", 1500)]
    public void ReducedFactorApplies(string key, int expectedFma)
        => Assert.Equal(Money.D(expectedFma), new TransactionTaxService(T.Rules()).Calculate(TxKind.Sale, 100000m, 100000m, key).Fma);
}

public class TransactionHistoryTests
{
    static TransactionTaxService S() => new(T.Rules());
    [Fact] public void BeforeTaxActOct1950_Throws() => Assert.Throws<InvalidOperationException>(() => S().Calculate(TxKind.Sale, 100000m, 90000m, "", null, false, new DateTime(1950, 6, 1)));
    [Fact] public void Y2009_7pctTo15k_9pctAbove() => Assert.Equal(1050m + 7650m, S().Calculate(TxKind.Sale, 100000m, 90000m, "", null, false, new DateTime(2009, 6, 1)).Fma);   // 15.000×7% + 85.000×9%
    [Fact] public void Y1995_9pct_11pct() { decimal d4 = 4000000m / 340.75m; Assert.InRange(S().Calculate(TxKind.Sale, 100000m, 90000m, "", null, false, new DateTime(1995, 6, 1)).Fma, d4 * 0.09m + (100000m - d4) * 0.11m - 1m, d4 * 0.09m + (100000m - d4) * 0.11m + 1m); }
    [Fact] public void Y2012_8pctTo20k_10pctAbove()   // 20.000×8% + 80.000×10% = 9.600
        => Assert.Equal(9600m, S().Calculate(TxKind.Sale, 100000m, 90000m, "", null, false, new DateTime(2012, 6, 1)).Fma);
    [Fact] public void Y2012_MunicipalLevy3pct() => Assert.Equal(288m, S().Calculate(TxKind.Sale, 100000m, 90000m, "", null, false, new DateTime(2012, 6, 1)).Municipal);
    [Fact] public void Y2016_Rate3pct() => Assert.Equal(3000m, S().Calculate(TxKind.Sale, 100000m, 90000m, "", null, false, new DateTime(2016, 6, 1)).Fma);
    [Fact] public void FirstHome_2008_MarriedCap138k() => Assert.Equal(138000m, S().FirstHome(new FirstHomeInput(FamilyStatus.Married, 0, false, false), 200000m, new DateTime(2008, 6, 1)).Cap);
    [Fact] public void FirstHome_2008_TwoKids_Plus56k() => Assert.Equal(194000m, S().FirstHome(new FirstHomeInput(FamilyStatus.Married, 2, false, false), 200000m, new DateTime(2008, 6, 1)).Cap);
    [Fact] public void FirstHome_2006_MarriedCap115k_Until_2007_02_28() { Assert.Equal(115000m, S().FirstHome(new FirstHomeInput(FamilyStatus.Married, 0, false, false), 200000m, new DateTime(2007, 2, 28)).Cap); Assert.Equal(138000m, S().FirstHome(new FirstHomeInput(FamilyStatus.Married, 0, false, false), 200000m, new DateTime(2007, 3, 1)).Cap); }
    [Fact] public void FirstHome_2012_Cap250k() => Assert.Equal(250000m, S().FirstHome(new FirstHomeInput(FamilyStatus.Married, 0, false, false), 300000m, new DateTime(2012, 6, 1)).Cap);
    [Fact] public void FirstHome_2004_Cap65k_Law3091_Art10() => Assert.Equal(65000m, S().FirstHome(new FirstHomeInput(FamilyStatus.Single, 0, false, false), 1m, new DateTime(2004, 1, 1)).Cap);
    [Fact] public void FirstHome_2002_Cap62k_Law2948() => Assert.Equal(62000m, S().FirstHome(new FirstHomeInput(FamilyStatus.Single, 0, false, false), 1m, new DateTime(2002, 6, 1)).Cap);
    [Fact] public void FirstHome_2004_MarriedTwoKids_100k_Plus40000() => Assert.Equal(140000m, S().FirstHome(new FirstHomeInput(FamilyStatus.Married, 2, false, false), 1m, new DateTime(2004, 1, 1)).Cap);
    [Fact] public void FirstHome_1999_NoEra_Throws() => Assert.Throws<InvalidOperationException>(() => S().FirstHome(new FirstHomeInput(FamilyStatus.Single, 0, false, false), 1m, new DateTime(1979, 1, 1)));
}
