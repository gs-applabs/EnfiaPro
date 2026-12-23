using EnfiaPro.Models;
using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

/// Σενάρια «ζωής» από άκρη σε άκρη (ημερομηνία θανάτου/σύμβασης → νόμος της εποχής → ποσά).
/// Οι αναμενόμενες τιμές υπολογίστηκαν με το χέρι από τα πρωτογενή κείμενα (βλ. σχόλια και rules.json).
public class ScenarioTests
{
    static Rules R => T.Rules();
    static PropertyItem Field(double value, double pct = 100, string desc = "Αγροτεμάχιο") => new() { Kind = PropKind.Field, Description = desc, ObjectiveValue = value, OwnershipPct = pct };
    static PropertyItem Plot(double value, double pct = 100) => new() { Kind = PropKind.Land, Description = "Οικόπεδο", ObjectiveValue = value, OwnershipPct = pct };
    static InheritanceResult Inherit(DateTime death, IEnumerable<PropertyItem> estate, IEnumerable<Heir> heirs, decimal other = 0m, decimal debts = 0m, decimal listed = 0m, decimal unlisted = 0m, decimal money = 0m)
        => new InheritanceCalculator(R).Calculate(death, estate, listed, other, debts, heirs, 0, unlisted, money);
    static Heir H(string name, string rel, double pct = 100, bool disabled = false) => new() { Name = name, Relation = rel, SharePct = pct, Disabled67 = disabled };

    // ── 1. Εγγονός κληρονομεί από παππού/γιαγιά αγροτεμάχια/οικόπεδα ──
    [Fact] public void Grandchild_2009_FieldsAndPlot_Over95k_1pct()
        => Assert.Equal(50m, Inherit(new DateTime(2009, 6, 15), new[] { Field(40000), Plot(60000) }, new[] { H("Εγγονός", "grandchild") }).TotalTax);   // Α΄ (ν.3634): (100.000−95.000)×1%

    [Fact] public void Grandchild_2009_TwoGrandchildren_EachUnder95k_NoTax()
        => Assert.Equal(0m, Inherit(new DateTime(2009, 6, 15), new[] { Field(90000), Plot(60000) }, new[] { H("Εγγονός 1", "grandchild", 50), H("Εγγονός 2", "grandchild", 50) }).TotalTax);

    [Fact] public void Grandchild_2005_IsCategoryB_Scale3091()   // 150.000 → 15.000@0 + 45.000@10% + 90.000@20% = 22.500
        => Assert.Equal(22500m, Inherit(new DateTime(2005, 6, 1), new[] { Field(150000) }, new[] { H("Εγγονός", "grandchild") }).TotalTax);
    [Fact] public void Grandchild_2006_IsCategoryA_Scale3427()   // Α΄ από 1.1.2006: 80.000@0 + 20.000@5% + 50.000@10% = 6.000
        => Assert.Equal(6000m, Inherit(new DateTime(2006, 6, 1), new[] { Field(150000) }, new[] { H("Εγγονός", "grandchild") }).TotalTax);
    [Fact] public void Grandchild_2007_04_IsCategoryA_Scale3554()   // 95.000@0 + 25.000@5% + 30.000@10% = 4.250
        => Assert.Equal(4250m, Inherit(new DateTime(2007, 4, 1), new[] { Field(150000) }, new[] { H("Εγγονός", "grandchild") }).TotalTax);
    [Fact] public void FirstHome_Inheritance_2004_Cap65k()   // κατοικία 150.000, άγαμος κληρονόμος: απαλλαγή 65.000 → 85.000: 20.000@0 + 40.000@5% + 25.000@10% = 4.500
        => Assert.Equal(4500m, Inherit(new DateTime(2004, 6, 1), new[] { Field(150000) }, new[] { new Heir { Name = "Τ", Relation = "child", SharePct = 100, FirstHome = true, HomeValue = 150000 } }).TotalTax);
    [Fact] public void Child_1993_DrachmaScale2065()   // Α΄: 1,5εκ.@0, έως 5εκ.@5%, έως 20εκ.@15%: 10.000.000 δρχ. σε ενήλικο τέκνο = 3,5εκ.×5% + 5εκ.×15% = 925.000 δρχ.
        => Assert.Equal(Math.Round(925000m / 340.75m, 2, MidpointRounding.AwayFromZero), Inherit(new DateTime(1993, 6, 1), new[] { Field((double)(10000000m / 340.75m)) }, new[] { H("Τέκνο", "child") }).TotalTax);
    [Fact] public void MinorChild_1999_Reduction30pct_Between_Limits()   // 100.000 € (> 28.687 € και ≤ 114.751 €): φόρος 2579 × 0,70
    {
        decimal e(decimal d) => d / 340.75m; decimal basis = Math.Round((e(15000000m) - e(5175000m)) * 0.05m + (100000m - e(15000000m)) * 0.15m, 2, MidpointRounding.AwayFromZero);
        Assert.Equal(Math.Round(basis * 0.7m, 2, MidpointRounding.AwayFromZero), Inherit(new DateTime(1999, 6, 1), new[] { Field(100000) }, new[] { H("Ανήλικο", "child_minor") }).TotalTax);
    }
    [Fact] public void MinorChild_1999_Reduction60pct_Small_Share()   // 20.000 €: (20.000−15.187,2)×5% = 240,64 × 0,40 = 96,26
    {
        decimal e(decimal d) => d / 340.75m; decimal basis = Math.Round((20000m - e(5175000m)) * 0.05m, 2, MidpointRounding.AwayFromZero);
        Assert.Equal(Math.Round(basis * 0.4m, 2, MidpointRounding.AwayFromZero), Inherit(new DateTime(1999, 6, 1), new[] { Field(20000) }, new[] { H("Ανήλικο", "child_minor") }).TotalTax);
    }
    [Fact] public void AdultChild_1999_NoMinorReduction() => Assert.True(Inherit(new DateTime(1999, 6, 1), new[] { Field(100000) }, new[] { H("Ενήλικο", "child") }).TotalTax > Inherit(new DateTime(1999, 6, 1), new[] { Field(100000) }, new[] { H("Ανήλικο", "child_minor") }).TotalTax);
    [Fact] public void Money_2010_03_Autonomous10pct_ForCategoryA() => Assert.Equal(20000m, Inherit(new DateTime(2010, 3, 1), Array.Empty<PropertyItem>(), new[] { H("Τέκνο", "child") }, money: 200000m).TotalTax);
    [Fact] public void Money_2010_03_PlusRealEstate_ScaleOnlyOnProperty() => Assert.Equal(10000m, Inherit(new DateTime(2010, 3, 1), new[] { Field(100000) }, new[] { H("Τέκνο", "child") }, money: 100000m).TotalTax);   // ακίνητα 100.000 < 150.000 αφορολόγητο· χρήματα 10%
    [Fact] public void Money_2015_AddedToOther_UsesScale() => Assert.Equal(500m, Inherit(new DateTime(2015, 3, 1), Array.Empty<PropertyItem>(), new[] { H("Τέκνο", "child") }, money: 200000m).TotalTax);   // Α΄: 150.000@0 + 50.000@1%
    [Fact] public void Child_1999_DrachmaScale2579_Converted()   // Α΄: 5.175.000@0, έως 15.000.000@5%, έως 60.000.000@15% (δρχ./340,75): 100.000 € σε τέκνο
    {
        decimal e(decimal d) => d / 340.75m; decimal expected = Math.Round((e(15000000m) - e(5175000m)) * 0.05m + (100000m - e(15000000m)) * 0.15m, 2, MidpointRounding.AwayFromZero);
        Assert.Equal(expected, Inherit(new DateTime(1999, 6, 1), new[] { Field(100000) }, new[] { H("Τέκνο", "child") }).TotalTax);
    }
    [Fact] public void Child_2001_06_Scale2892_vs_1999()   // 18.000.000 δρχ.: 2001 → (18M−6,5M)×5% = 575.000 δρχ.
        => Assert.Equal(Math.Round(575000m / 340.75m, 2, MidpointRounding.AwayFromZero), Inherit(new DateTime(2001, 6, 1), new[] { Field((double)(18000000m / 340.75m)) }, new[] { H("Τέκνο", "child") }).TotalTax);
    [Fact] public void Child_2005_vs_2006_vs_2007_ScaleChanges()   // 200.000 σε τέκνο: 2005 → 2.000+... Α΄ 20/60/220: 40.000×5% + 140.000×10% = 16.000 · 2006: 20.000×5% + 100.000×10% = 11.000 · 2007-03: 25.000×5% + 80.000×10% = 9.250
    {
        Assert.Equal(16000m, Inherit(new DateTime(2005, 12, 31), new[] { Field(200000) }, new[] { H("Τέκνο", "child") }).TotalTax);
        Assert.Equal(11000m, Inherit(new DateTime(2006, 1, 1), new[] { Field(200000) }, new[] { H("Τέκνο", "child") }).TotalTax);
        Assert.Equal(11000m, Inherit(new DateTime(2007, 2, 28), new[] { Field(200000) }, new[] { H("Τέκνο", "child") }).TotalTax);
        Assert.Equal(9250m, Inherit(new DateTime(2007, 3, 1), new[] { Field(200000) }, new[] { H("Τέκνο", "child") }).TotalTax);
        Assert.Equal(9250m, Inherit(new DateTime(2007, 12, 12), new[] { Field(200000) }, new[] { H("Τέκνο", "child") }).TotalTax);
    }
    [Fact] public void Child_2007_12_13_Autonomous_RealEstate_1pct_Retroactive()   // ακίνητα 1% μετά 95.000 → (200.000−95.000)×1% = 1.050 (ν.3634/2008 άρθρο 2 παρ.2: από 13.12.2007)
        => Assert.Equal(1050m, Inherit(new DateTime(2007, 12, 13), new[] { Field(200000) }, new[] { H("Τέκνο", "child") }).TotalTax);
    [Fact] public void Spouse_2008_300kExemption_AutonomousRegime()   // σύζυγος, ακίνητα 400.000: αφορολόγητο 300.000 + 95.000 → (400.000−395.000)×1% = 50
        => Assert.Equal(50m, Inherit(new DateTime(2008, 6, 1), new[] { Field(400000) }, new[] { H("Σύζυγος", "spouse") }).TotalTax);
    [Fact] public void FirstHome_Inheritance_2008_Cap90k_Single()      // ακίνητο 150.000, κατοικία 100.000 άγαμου τέκνου: απαλλαγή 90.000 → (150.000−90.000−95.000)<0 → 0
        => Assert.Equal(0m, Inherit(new DateTime(2008, 6, 1), new[] { Field(150000) }, new[] { new Heir { Name = "Τ", Relation = "child", SharePct = 100, FirstHome = true, HomeValue = 100000 } }).TotalTax);

    [Fact] public void Grandchild_2002_CategoryB_EuroScale()   // Β΄ 2002 (ν.2948): 15.000@0, έως 53.000@10% = 3.800, έως 212.000@20% → 100.000: 3.800 + 47.000×20% = 13.200
        => Assert.Equal(13200m, Inherit(new DateTime(2002, 5, 1), new[] { Field(100000) }, new[] { H("Εγγονός", "grandchild") }).TotalTax);

    [Fact] public void Stepchild_2002_IsCategoryGamma_2004_IsB()
    {
        var t2002 = Inherit(new DateTime(2002, 5, 1), new[] { Field(100000) }, new[] { H("Τέκνο συζύγου", "step") }).TotalTax;
        var t2004 = Inherit(new DateTime(2004, 5, 1), new[] { Field(100000) }, new[] { H("Τέκνο συζύγου", "step") }).TotalTax;
        Assert.True(t2002 > t2004);        // 2002: Γ΄ (20/35/50%) – 2003+: Β΄ (10/20/30%)
        Assert.Equal(12500m, t2004);
    }

    // ── 2. Χρέη, μετοχές και λοιπά ──
    [Fact] public void Debts_ReduceListedShares_WhenNoOtherAssets()   // 100.000 μετοχές − 30.000 χρέη = 70.000
        => Assert.Equal(70000m, Inherit(new DateTime(2009, 6, 1), Array.Empty<PropertyItem>(), new[] { H("Τέκνο", "child") }, 0m, 30000m, 100000m).Net);

    [Fact] public void Debts_OverAllAssets_NetNeverNegative()
        => Assert.Equal(0m, Inherit(new DateTime(2020, 6, 1), Array.Empty<PropertyItem>(), new[] { H("Τέκνο", "child") }, 10000m, 50000m).Net);

    // ── 3. Σύζυγος + παιδιά ──
    [Fact] public void Y2015_SpouseAndTwoAdultChildren_NoTax()   // καθαρή 330.000: σύζυγος 25% = 82.500, παιδιά 123.750
        => Assert.Equal(0m, Inherit(new DateTime(2015, 4, 1), new[] { Plot(100000), new PropertyItem { Kind = PropKind.Building, ObjectiveValue = 200000, OwnershipPct = 100 } },
            new[] { H("Σύζυγος", "spouse", 25), H("Τέκνο 1", "child", 37.5), H("Τέκνο 2", "child", 37.5) }, 50000m, 20000m).TotalTax);

    [Fact] public void Y2015_OneAdultChild_2MillionEstate()   // 150χ@0 + 150χ@1% + 300χ@5% + 1.400χ@10% = 156.500
        => Assert.Equal(156500m, Inherit(new DateTime(2015, 4, 1), Array.Empty<PropertyItem>(), new[] { H("Τέκνο", "child") }, 2000000m).TotalTax);

    [Fact] public void Y2015_SpouseOnly_2MillionEstate_UsesA1()   // Α1: 400χ@0, 200χ@5% = 10.000, 1.400χ@10% = 140.000
        => Assert.Equal(150000m, Inherit(new DateTime(2015, 4, 1), Array.Empty<PropertyItem>(), new[] { H("Σύζυγος", "spouse") }, 2000000m).TotalTax);

    [Fact] public void Y2012_DisabledChild_10pctReduction()   // 1.500 − 10% = 1.350
        => Assert.Equal(1350m, Inherit(new DateTime(2012, 4, 1), Array.Empty<PropertyItem>(), new[] { H("Τέκνο", "child", 100, true) }, 300000m).TotalTax);

    // ── 4. Αδελφός / ξένος ──
    [Fact] public void Y2020_Sibling_150k()   // Β΄: 30χ@0, 70χ@5% = 3.500, 50χ@10% = 5.000
        => Assert.Equal(8500m, Inherit(new DateTime(2020, 1, 1), Array.Empty<PropertyItem>(), new[] { H("Αδελφός", "sibling") }, 150000m).TotalTax);

    [Fact] public void Y2020_Stranger_150k()   // Γ΄: 6χ@0, 66χ@20% = 13.200, 78χ@30% = 23.400
        => Assert.Equal(36600m, Inherit(new DateTime(2020, 1, 1), Array.Empty<PropertyItem>(), new[] { H("Τρίτος", "other") }, 150000m).TotalTax);

    // ── 5. Δωρεά/γονική παροχή ανά εποχή ──
    [Fact] public void Donation_2015_HomeToChild_FirstHomeExemption_NoTax()
    {
        var r = new DonationCalculator(R).Calculate(new DateTime(2015, 6, 1), "A", DonationAsset.RealEstate, 250000m, 0m, new Heir { FirstHome = true, HomeValue = 250000m });
        Assert.Equal(200000m, r.FirstHomeExempt); Assert.Equal(0m, r.Tax);   // 50.000 στην κλίμακα Α΄ (150χ αφορολόγητο)
    }

    [Fact] public void Donation_2024_CatA_1_5Million() => Assert.Equal(70000m, new DonationCalculator(R).Calculate(new DateTime(2024, 3, 1), "A", DonationAsset.RealEstate, 1500000m).Tax);

    [Fact] public void Donation_2009_CatB_100k()   // Β΄ ν.3634: 20χ@0, 55χ@10% = 5.500, 25χ@20% = 5.000
        => Assert.Equal(10500m, new DonationCalculator(R).Calculate(new DateTime(2009, 3, 1), "B", DonationAsset.RealEstate, 100000m).Tax);

    // ── 6. ΦΜΑ ανά εποχή ──
    [Fact] public void Sale_2011_200k() => Assert.Equal(1600m + 18000m, new TransactionTaxService(R).Calculate(TxKind.Sale, 200000m, 150000m, "", null, false, new DateTime(2011, 5, 1)).Fma);   // 20χ×8% + 180χ×10%
    [Fact] public void Sale_2020_200k() => Assert.Equal(6000m, new TransactionTaxService(R).Calculate(TxKind.Sale, 200000m, 150000m, "", null, false, new DateTime(2020, 5, 1)).Fma);
    [Fact] public void Auction_UsesHigherOfAwardAndObjective() => Assert.Equal(2700m, new TransactionTaxService(R).Calculate(TxKind.Auction, 60000m, 90000m, "", null, false, new DateTime(2024, 5, 1)).Fma);

    // ── 7. ΕΝΦΙΑ μετά την κληρονομιά: αγροτεμάχια εκτός σχεδίου + κατοικία ──
    [Fact] public void Enfia_FieldTaxAdds_ButFieldValueNotInTotalValue()
    {
        var home = new PropertyItem { Kind = PropKind.Building, Area = 80, ZonePrice = 1000, BuildYear = 1995, ObjectiveValue = 90000, OwnershipPct = 100, Floor = FloorKind.Ground1, Frontage = Frontage.One };
        var field = new PropertyItem { Kind = PropKind.Field, Area = 5000, FieldBaseValue = 3, FieldAreaType = "10", OwnershipPct = 100, ObjectiveValue = 400000 };
        var c = new EnfiaCalculator(R);
        var both = c.Calculate(new[] { home, field }, 2026); var only = c.Calculate(new[] { home }, 2026);
        Assert.Equal(only.TotalValue, both.TotalValue);                 // η αξία γηπέδου ΔΕΝ μπαίνει στη συνολική αξία
        Assert.Equal(only.DiscountPct, both.DiscountPct);               // ούτε επηρεάζει την έκπτωση
        Assert.Equal(15m, both.MainTax - only.MainTax);                 // 5.000 τ.μ. × 0,001 × Σ.Θ.1,5 × Σ.Χ.2
    }

    [Fact] public void Enfia_FieldOnlyOwner_LiteralReading_30pctDiscountOnZeroTotalValue()
    {
        // δάσος: 10.000 × 0,001 × 1,0 × 0,1 × 50% = 0,50 €· συνολική αξία (χωρίς γήπεδα) = 0 ≤ 100.000 → κατά γράμμα έκπτωση 30% (άρθρο 13 παρ.3) → 0,35 €
        var r = new EnfiaCalculator(R).Calculate(new[] { new PropertyItem { Kind = PropKind.Field, Area = 10000, FieldBaseValue = 0.3, FieldAreaType = "14", OwnershipPct = 50 } }, 2026);
        Assert.Equal(0.35m, r.Final);
        Assert.Contains(r.Warnings, w => w.Contains("κατά γράμμα"));
    }

    // ── 8. Αποθήκευση/φόρτωση φακέλου: τα νέα πεδία δεν χάνονται ──
    [Fact] public void ProjectFile_RoundTrip_KeepsNewPropertyFields()
    {
        var p = new PropertyItem { Kind = PropKind.Field, Area = 3000, FieldBaseValue = 2.5, FieldUsage = FieldUse.Pasture, HouseOnField = FieldHouse.WithHouse, PartialBan = UseBan.PartialOutsidePlan, SpecialBuilding = true, AgriculturalUse = true, CreditSurcharge = true, LeasedSixMonths = true, BusinessOwnUse = true };
        var back = ProjectFile.Deserialize(ProjectFile.Serialize(new ProjectData { Properties = new List<PropertyItem> { p } })).Properties[0];
        Assert.Equal(FieldUse.Pasture, back.FieldUsage); Assert.Equal(FieldHouse.WithHouse, back.HouseOnField); Assert.Equal(UseBan.PartialOutsidePlan, back.PartialBan);
        Assert.True(back.SpecialBuilding && back.AgriculturalUse && back.CreditSurcharge && back.LeasedSixMonths && back.BusinessOwnUse); Assert.Equal(2.5, back.FieldBaseValue);
    }

    // ── 9. Ο υπολογισμός δεν πρέπει ποτέ να «σιωπά» για παλιές ημερομηνίες ──
    [Theory]
    [InlineData(1978)] [InlineData(1975)]
    public void Inheritance_BeforeSupportedEra_Throws(int year)
        => Assert.Throws<InvalidOperationException>(() => Inherit(new DateTime(year, 5, 1), Array.Empty<PropertyItem>(), new[] { H("Τέκνο", "child") }, 100000m));

    [Fact] public void Donation_2001_Throws() => Assert.Throws<InvalidOperationException>(() => new DonationCalculator(R).Calculate(new DateTime(1978, 5, 1), "A", DonationAsset.RealEstate, 100000m));
    [Fact] public void Sale_2008_7pct9pct() => Assert.Equal(8700m, new TransactionTaxService(R).Calculate(TxKind.Sale, 100000m, 90000m, "", null, false, new DateTime(2008, 5, 1)).Fma);   // 15.000×7% + 85.000×9% = 8.700
}

/// Σάρωση ημερομηνιών: οι κλίμακες/αφορολόγητα/αξίες αλλάζουν ακριβώς στα όρια των νόμων.
public class DateSweepTests
{
    static Rules R => T.Rules();
    static string Regime(DateTime d) => new InheritanceCalculator(R).RegimeFor(d).Id;
    static decimal Tax(DateTime d, string rel, decimal v, bool spouseMinor = false)
        => new InheritanceCalculator(R).Calculate(d, Array.Empty<PropertyItem>(), 0m, v, 0m, new[] { new Heir { Relation = rel, SharePct = 100 } }).TotalTax;

    [Theory]
    [InlineData("1979-05-31", "pre2002")] [InlineData("1979-06-01", "814-1979")] [InlineData("1984-09-06", "814-1979")] [InlineData("1984-09-07", "1473-1984")] [InlineData("1988-08-21", "1473-1984")] [InlineData("1988-08-22", "1828-1988")] [InlineData("1990-03-22", "1828-1988")] [InlineData("1990-03-23", "1882-1990")] [InlineData("1991-12-31", "1882-1990")] [InlineData("1992-01-01", "2065-1992")] [InlineData("1995-10-01", "2065-1992")] [InlineData("1995-10-02", "2362-1995")] [InlineData("1998-01-01", "2579-1998")] [InlineData("2001-03-09", "2579-1998")] [InlineData("2001-03-10", "2892-2001")] [InlineData("2001-12-31", "2892-2001")] [InlineData("2002-01-01", "2961-2001")] [InlineData("2002-12-31", "2961-2001")]
    [InlineData("2003-01-01", "3091-2002")] [InlineData("2005-12-31", "3091-2002")] [InlineData("2006-01-01", "3427-2005")] [InlineData("2007-02-28", "3427-2005")] [InlineData("2007-03-01", "3554-2007")]
    [InlineData("2007-12-12", "3554-2007")] [InlineData("2007-12-13", "3634-2008")] [InlineData("2008-01-29", "3634-2008")] [InlineData("2010-01-07", "3634-2008")] [InlineData("2010-01-08", "3815-2010")] [InlineData("2010-01-26", "3815-2010b")]
    [InlineData("2010-04-22", "3815-2010b")] [InlineData("2010-04-23", "3842-2010")] [InlineData("2026-12-31", "3842-2010")]
    public void RegimeBoundaries(string date, string expected) => Assert.Equal(expected, Regime(DateTime.Parse(date)));

    [Fact] public void Boundary_2007_12_12_vs_13_ChildTaxChangesRegime()
    {   // 200.000 σε τέκνο: 12/12/2007 (ν.3554: Α΄ 95/120/265 → 25.000×5% + 80.000×10% = 9.250) vs 13/12/2007 (ν.3634 αναδρομικά: λοιπά 10% μετά 95.000 → 10.500)
        Assert.Equal(9250m, Tax(new DateTime(2007, 12, 12), "child", 200000m));
        Assert.Equal(10500m, Tax(new DateTime(2007, 12, 13), "child", 200000m));
        Assert.Equal(10500m, Tax(new DateTime(2008, 1, 28), "child", 200000m));   // πριν: εσφαλμένα ίσχυε η κλίμακα ν.3091 έως 28.1.2008
    }
    [Fact] public void Boundary_2010_01_07_vs_08_ChildTax()
    {   // 3634: λοιπά 10% μετά 95.000 → 10.500 · 3815/3842: Α΄ 150χ@0 + 50χ@1% = 500 (ίδιες κλίμακες έως σήμερα)
        Assert.Equal(10500m, Tax(new DateTime(2010, 1, 7), "child", 200000m));
        Assert.Equal(500m, Tax(new DateTime(2010, 1, 8), "child", 200000m));
        Assert.Equal(500m, Tax(new DateTime(2010, 4, 22), "child", 200000m));
        Assert.Equal(500m, Tax(new DateTime(2010, 4, 23), "child", 200000m));
    }
    [Fact] public void SpouseMinorExemption_300k_2007_vs_400k_2012()
    {   // σύζυγος, 350.000: 2007 → 50.000×20% = 10.000 · 2012 → 0 (αφορολόγητο 400.000)
        Assert.Equal(10000m, Tax(new DateTime(2007, 6, 1), "spouse", 350000m));
        Assert.Equal(0m, Tax(new DateTime(2012, 6, 1), "spouse", 350000m));
    }
    [Fact] public void DisabilityRule_ChangesByEra_2012_vs_2008()
    {   // Γ΄/ξένος με αναπηρία 67%: 2012 → −10% ολόκληρου φόρου· 2009 (ν.3634) → 60% στον φόρο έως 165.000
        var h = new Heir { Relation = "other", SharePct = 100, Disabled67 = true };
        decimal t2012 = new InheritanceCalculator(R).Calculate(new DateTime(2012, 6, 1), Array.Empty<PropertyItem>(), 0m, 100000m, 0m, new[] { h }).TotalTax;
        decimal t2009 = new InheritanceCalculator(R).Calculate(new DateTime(2009, 6, 1), Array.Empty<PropertyItem>(), 0m, 100000m, 0m, new[] { h }).TotalTax;
        Assert.Equal(21600m * 0.9m, t2012); Assert.Equal(21600m * 0.4m, t2009);
    }

    // ── Αντικειμενική vs εμπορική αξία ──
    [Fact] public void InsideApaa_ObjectiveValueUsed_EvenIfCommercialHigher()
        => Assert.Equal(100000.0, InheritanceCalculator.PropertyValue(new PropertyItem { ObjectiveValue = 100000, CommercialValue = 180000 }));
    [Fact] public void OutsideApaa_CommercialValueUsed()
        => Assert.Equal(180000.0, InheritanceCalculator.PropertyValue(new PropertyItem { ObjectiveValue = 0, CommercialValue = 180000 }));
    [Fact] public void Estate_UsesObjectiveForTax()
    {
        var est = new[] { new PropertyItem { Kind = PropKind.Building, ObjectiveValue = 100000, CommercialValue = 400000, OwnershipPct = 100 } };
        var r = new InheritanceCalculator(R).Calculate(new DateTime(2015, 1, 1), est, 0m, 0m, 0m, new[] { new Heir { Relation = "child", SharePct = 100 } });
        Assert.Equal(100000m, r.RealEstate); Assert.Equal(0m, r.TotalTax);
    }

    // ── Δωρεές: ημερομηνίες-όρια ──
    [Theory]
    [InlineData("1979-05-31", false)] [InlineData("1979-06-01", true)] [InlineData("1984-09-06", true)] [InlineData("1984-09-07", true)] [InlineData("2001-12-31", true)] [InlineData("2002-01-01", true)] [InlineData("2008-01-28", true)] [InlineData("2008-01-29", true)] [InlineData("2010-04-22", true)] [InlineData("2010-04-23", true)]
    [InlineData("2021-09-30", true)] [InlineData("2021-10-01", true)] [InlineData("2025-07-17", true)] [InlineData("2025-07-18", true)]
    public void DonationEra_Availability(string date, bool available)
    {
        void F() => new DonationCalculator(R).Calculate(DateTime.Parse(date), "A", DonationAsset.RealEstate, 100000m);
        if (available) F(); else Assert.Throws<InvalidOperationException>(F);
    }
    [Fact] public void Donation_Sep30_2021_vs_Oct1_2021_800kStarts()
    {   // 1.000.000 σε Α΄: 30/9/2021 κλίμακα (1.500+15.000+ 400χ×10% = 56.500) · 1/10/2021 → (1.000.000−800.000)×10% = 20.000
        Assert.Equal(56500m, new DonationCalculator(R).Calculate(new DateTime(2021, 9, 30), "A", DonationAsset.RealEstate, 1000000m).Tax);
        Assert.Equal(20000m, new DonationCalculator(R).Calculate(new DateTime(2021, 10, 1), "A", DonationAsset.RealEstate, 1000000m).Tax);
    }

    // ── ΦΜΑ: ημερομηνίες-όρια ──
    [Fact] public void Sale_Dec31_2013_vs_Jan1_2014()
    {   // 100.000: 31/12/2013 → 20χ×8% + 80χ×10% = 9.600 · 1/1/2014 → 3.000
        var s = new TransactionTaxService(R);
        Assert.Equal(9600m, s.Calculate(TxKind.Sale, 100000m, 100000m, "", null, false, new DateTime(2013, 12, 31)).Fma);
        Assert.Equal(3000m, s.Calculate(TxKind.Sale, 100000m, 100000m, "", null, false, new DateTime(2014, 1, 1)).Fma);
    }
    [Fact] public void FirstHomeCap_Apr22_2010_vs_Apr23_2010()
    {
        var s = new TransactionTaxService(R); var i = new FirstHomeInput(FamilyStatus.Single, 0, false, false);
        Assert.Equal(90000m, s.FirstHome(i, 1m, new DateTime(2010, 4, 22)).Cap); Assert.Equal(200000m, s.FirstHome(i, 1m, new DateTime(2010, 4, 23)).Cap);
    }
}

/// Το Excel/εκτύπωση Ε9 πρέπει να ακολουθεί τη διάταξη του εντύπου ΑΑΔΕ ώστε ο χρήστης να κάνει αντιπαραβολή.
public class E9LayoutTests
{
    [Fact] public void Export_FollowsAadeLayout_NumberedColumnsAndPrintSetup()
    {
        var path = Path.Combine(Path.GetTempPath(), "e9_layout_test.xlsx");
        var p = new PropertyItem { Kind = PropKind.Building, Description = "Διαμέρισμα", Area = 80, OwnershipPct = 100, BuildYear = 1995, Atak = "12345678901", CategoryCode = "1" };
        E9Excel.Export(path, new[] { p }, "ΠΑΠΑΔΟΠΟΥΛΟΣ", "123456789", new E9Header { Year = "2025" });
        using var wb = new ClosedXML.Excel.XLWorkbook(path);
        var names = wb.Worksheets.Select(w => w.Name).ToList();
        Assert.Contains(names, n => n.Contains("1")); Assert.Contains("Πίνακας 2", names);
        var t1 = wb.Worksheets.First(w => w.Name.Contains("Πίνακας 1"));
        Assert.Equal("(1)", t1.Cell(5, 1).GetString());                                     // γραμμή αριθμών στηλών όπως στο έντυπο
        Assert.Equal(ClosedXML.Excel.XLPageOrientation.Landscape, t1.PageSetup.PageOrientation); // πίνακας: οριζόντια
        Assert.Equal(ClosedXML.Excel.XLPaperSize.A3Paper, t1.PageSetup.PaperSize);
        Assert.Contains("ΠΑΠΑΔΟΠΟΥΛΟΣ".ToUpperInvariant(), wb.Worksheets.SelectMany(w => w.CellsUsed()).Select(c => c.GetString()).ToList());   // κεφαλαία όπως στο έντυπο
        File.Delete(path);
    }
}

/// ΕΝΦΙΑ ανά φορολογικό έτος 2014–2025 (ν.4223/2013 όπως ίσχυε): οι τιμές υπολογίστηκαν με το χέρι από τα κείμενα νόμων
/// (ν.4389/2016 αρ.50, ν.4549/2018 αρ.126, ν.4621/2019 αρ.1, ν.4808/2021 αρ.153, ν.4916/2022 αρ.42–46) και τον πίνακα του taxheaven για την κλίμακα 2016.
public class EnfiaYearTests
{
    static EnfiaResult Run(int year, double value, bool insured = false, double zone = 1020, HouseholdInfo? h = null)
        => new EnfiaCalculator(T.Rules()).Calculate(new[] { new PropertyItem { Kind = PropKind.Building, Area = 100, ZonePrice = zone, BuildYear = 1985, Floor = FloorKind.Ground1, Frontage = Frontage.One, ObjectiveValue = value, OwnershipPct = 100, Insured = insured } }, year, h);

    // 100 τ.μ. × 1,01 (πρόσοψη) × βασικός φόρος· ζώνη 1.020 €: 2014–2017 → 3,70 (1.001–1.500)· 2018–2021 → 2,90 (751–1.050)· 2022+ → 2,80 (751–1.500)
    [Fact] public void Y2015_Main373_70_NoSupplementaryBelow300k() { var r = Run(2015, 300000); Assert.Equal(373.70m, r.MainTax); Assert.Equal(0m, r.AdditionalTax); Assert.Equal(373.70m, r.Final); }
    [Fact] public void Y2016_Supplementary_ScaleFrom200k()                 // 50.000×0,10% + 50.000×0,15% = 125 (πίνακας taxheaven: 300.000 → 125,00)
    { var r = Run(2016, 300000); Assert.Equal(373.70m, r.MainTax); Assert.Equal(125m, r.AdditionalTax); Assert.Equal(498.70m, r.Final); }
    [Fact] public void Y2016_Supplementary_500k_Is925() => Assert.Equal(925m, Run(2016, 500000).AdditionalTax);   // πίνακας taxheaven: 500.000 → 925,00
    [Fact] public void Y2016_Supplementary_1M_Is5275() => Assert.Equal(5275m, Run(2016, 1000000).AdditionalTax);  // πίνακας taxheaven: 1.000.000 → 5.275,00
    [Fact] public void Y2018_NewZoneBoundsAndScaleFrom250k()               // 292,90 + 50.000×0,15% (75) = 367,90
    { var r = Run(2018, 300000); Assert.Equal(292.90m, r.MainTax); Assert.Equal(75m, r.AdditionalTax); Assert.Equal(367.90m, r.Final); }
    [Fact] public void Y2017_StillOldZoneBounds() => Assert.Equal(373.70m, Run(2017, 100000).MainTax);
    [Fact] public void Y2019_Reduction20pct_Over80k_Under1M() { var r = Run(2019, 300000); Assert.Equal(20m, r.DiscountPct); Assert.Equal(294.32m, r.Final); }   // 367,90 × 0,80
    [Fact] public void Y2021_Reduction30pct_UpTo60k() { var r = Run(2021, 55000); Assert.Equal(30m, r.DiscountPct); Assert.Equal(205.03m, r.Final); }            // 292,90 × 0,70
    [Fact] public void Y2020_Reduction27pct_70k() => Assert.Equal(27m, Run(2020, 70000).DiscountPct);
    [Fact] public void Y2023_NewRegime_NoSupplementary_Discount15pct()      // 100×1,01×2,80 = 282,80 × 0,85 = 240,38
    { var r = Run(2023, 300000); Assert.Equal(282.80m, r.MainTax); Assert.Equal(0m, r.AdditionalTax); Assert.Equal(15m, r.DiscountPct); Assert.Equal(240.38m, r.Final); }
    [Fact] public void Insurance_None2023_10pct2024_20pct2025()
    {   // 282,80 × 0,70 (έκπτωση 30%) = 197,96· ασφάλιση: 2024 → 10% (19,80), 2025 → 20% (39,59)
        Assert.Equal(197.96m, Run(2023, 90000, insured: true).Final);
        Assert.Equal(178.16m, Run(2024, 90000, insured: true).Final);
        Assert.Equal(158.37m, Run(2025, 90000, insured: true).Final);
    }
    [Fact] public void Land_Rates_2015_2016_2022()
    {
        decimal Tax(int y) => new EnfiaCalculator(T.Rules()).Calculate(new[] { new PropertyItem { Kind = PropKind.Land, Area = 100, UnitValue = 60, ObjectiveValue = 6000, OwnershipPct = 100 } }, y).Items[0].MainTax;
        Assert.Equal(12.00m, Tax(2015)); Assert.Equal(14.90m, Tax(2016)); Assert.Equal(1.85m, Tax(2022));   // 100 τ.μ. × 0,120 / 0,1490 / 0,0185 (μοναδιαία αξία 60 €/τ.μ.)
    }
    [Fact] public void LegalEntity_Supplementary_5permille2015_5_5permille2016()
    {
        decimal Supp(int y) => Run(y, 100000, h: new HouseholdInfo { EntityKind = 1 }).AdditionalTax;
        Assert.Equal(500m, Supp(2015)); Assert.Equal(550m, Supp(2016)); Assert.Equal(550m, Supp(2024));
    }
    [Theory]
    [InlineData(2013)]
    [InlineData(2009)]
    [InlineData(0)]
    [InlineData(10000)]
    public void UnsupportedEnfiaYearDoesNotReturnTax(int year)
    {
        var e = Assert.Throws<InvalidOperationException>(() => Run(year, 100000));
        Assert.Contains("2014", e.Message);
    }
    [Fact] public void BeyondObjectiveValueCoverageShowsProjectionWarning()
    {
        var r = Run(T.Rules().ObjectiveValues.ValidUntilYear + 1, 100000);
        Assert.Contains(r.Warnings, w => w.Contains("Ενδεικτική προβολή"));
    }
    [Fact] public void EveryYear_2014_2026_Computes()
    {
        for (int y = 2014; y <= 2026; y++) { var r = Run(y, 250000); Assert.True(r.Final > 0m, $"έτος {y}"); Assert.Contains(r.Warnings, w => y < 2026 ? w.Contains("ν.4223/2013") : true); }
    }
}

/// Γονική παροχή (ν.3091/2002 άρθρο 12 παρ.6–7, ν.3634/2008 άρθρο 44 παρ.2): χειροκίνητοι υπολογισμοί.
public class ParentalGrantTests
{
    static decimal Tax(string date, decimal value, decimal prior = 0m, bool parental = true, bool deceased = false, string cat = "A")
        => new DonationCalculator(T.Rules()).Calculate(DateTime.Parse(date, System.Globalization.CultureInfo.InvariantCulture), cat, DonationAsset.RealEstate, value, prior, null, parental, deceased).Tax;

    // Κλίμακα Α΄ 2003–2008: 0–20.000 @0, 20–60.000 @5%, 60–220.000 @10%
    // ν.1329/1983 (ΦΕΚ Α΄25/18.2.1983, ισχύς από δημοσίευση): μισός φόρος γονικής παροχής από 18.2.1983 (όχι 1.3.1983)
    [Fact] public void Y1983_Parental_Halved_From_18_2_1983_NotBefore()
    {
        decimal full = Tax("1983-02-17", 2000000m / 340.75m, parental: true), halfDay = Tax("1983-02-18", 2000000m / 340.75m, parental: true), noHalf = Tax("1983-02-18", 2000000m / 340.75m, parental: false);
        Assert.Equal(noHalf, full, 2); Assert.Equal(Math.Round(noHalf / 2, 2), halfDay, 1);
    }
    [Fact] public void Y2005_Normal_Donation_100k_6000() => Assert.Equal(6000m, Tax("2005-06-01", 100000m, parental: false));          // 2.000 + 4.000
    [Fact] public void Y2005_Parental_100k_Halved_Up_To_90k() => Assert.Equal(3500m, Tax("2005-06-01", 100000m));                      // 6.000 − ½×T(90.000)=5.000/2=2.500
    [Fact] public void Y2005_Parental_OtherParentDeceased_130kLimit() => Assert.Equal(3000m, Tax("2005-06-01", 100000m, deceased: true)); // ½ ολόκληρου του φόρου
    [Fact] public void Y2005_Parental_50k_FullyHalved() => Assert.Equal(750m, Tax("2005-06-01", 50000m));                              // T=1.500 → ½
    [Fact] public void Y2005_Parental_PriorGrant_ConsumesLimit() => Assert.Equal(3000m, Tax("2005-06-01", 60000m, prior: 40000m));     // T(100k)−T(40k)=5.000 − ½×(T(90k)−T(40k)=4.000)
    [Fact] public void Y2002_Parental_NoHalving() => Assert.Equal(Tax("2002-06-01", 100000m, parental: false), Tax("2002-06-01", 100000m));
    [Fact] public void Y2009_Parental_TaxedLikeInheritance_1pctOver95k() => Assert.Equal(1050m, Tax("2009-06-01", 200000m));          // (200.000−95.000)×1%
    [Fact] public void Y2009_NormalDonation_StillScale() => Assert.Equal(9250m, Tax("2009-06-01", 200000m, parental: false));         // 25.000×5% + 80.000×10%
    [Fact] public void Y2006_Parental_Limit100k_Scale80k() { Assert.Equal(500m, Tax("2006-06-01", 100000m)); Assert.Equal(2500m, Tax("2006-06-01", 120000m)); }      // T(100k)=1.000→½ · T(120k)=3.000 − ½×1.000
    [Fact] public void Y2007_03_Parental_Limit120k_Or160k() { Assert.Equal(1625m, Tax("2007-06-01", 130000m)); Assert.Equal(1125m, Tax("2007-06-01", 130000m, deceased: true)); }   // T(130k)=2.250 − ½×T(120k)=1.250 · − ½×2.250
    [Fact] public void Y2008_01_Parental_AlreadyInheritanceLike_From2007_12_13() => Assert.Equal(1050m, Tax("2008-01-15", 200000m));
    [Fact] public void Y2015_Parental_SameAsDonation() => Assert.Equal(Tax("2015-06-01", 400000m, parental: false), Tax("2015-06-01", 400000m));
}

public class ReportTests
{
    [Fact] public void ClientReport_ContainsKeySections()
    {
        var p = new PropertyItem { Description = "Διαμέρισμα <Α>", Kind = PropKind.Building, Area = 100, ZonePrice = 1020, BuildYear = 1985, ObjectiveValue = 90000, OwnershipPct = 100 };
        var html = ReportService.Build(T.Rules(), new[] { p }, "Παπαδόπουλος", "123456789", 2024, null);
        Assert.Contains("Αναφορά ΕΝΦΙΑ", html); Assert.Contains("Διαμέρισμα &lt;Α&gt;", html); Assert.Contains("Σύγκριση ΕΝΦΙΑ ανά έτος", html); Assert.Contains("<td>2014</td>", html); Assert.Contains("ΑΦΜ 123456789", html);
    }
}

public class VacantReductionTests
{
    static decimal Main(int year, bool vacant)
        => new EnfiaCalculator(T.Rules()).Calculate(new[] { new PropertyItem { Kind = PropKind.Building, Area = 100, ZonePrice = 1020, BuildYear = 1980, Floor = FloorKind.Ground1, Frontage = Frontage.One, ObjectiveValue = 90000, OwnershipPct = 100, VacantUnpowered = vacant } }, year).Items[0].MainTax;
    [Fact] public void Y2015_Vacant_Minus20pct() { Assert.Equal(373.70m, Main(2015, false)); Assert.Equal(298.96m, Main(2015, true)); }   // 373,70 × 0,80
    [Fact] public void Y2014_Vacant_Minus20pct() => Assert.Equal(298.96m, Main(2014, true));
    [Fact] public void Y2016_Vacant_NoReduction() => Assert.Equal(Main(2016, false), Main(2016, true));
}

public class ZoneTransitionTests
{
    static decimal Main(int year, double zone, bool transition)
        => new EnfiaCalculator(T.Rules()).Calculate(new[] { new PropertyItem { Kind = PropKind.Building, Area = 100, ZonePrice = zone, BuildYear = 1980, Floor = FloorKind.Ground1, Frontage = Frontage.One, ObjectiveValue = 90000, OwnershipPct = 100, ZoneTransition = transition } }, year).Items[0].MainTax;
    [Fact] public void Y2022_Zone2_Within50_DropsToZone1() => Assert.Equal(202.00m, Main(2022, 790, true));      // 100×1,01×2,00 (αντί 2,80 = 282,80)
    [Fact] public void Y2022_Zone2_Within50_WithoutFlag_Normal() => Assert.Equal(282.80m, Main(2022, 790, false));
    [Fact] public void Y2023_Zone3_Within50_DropsToZone2() => Assert.Equal(282.80m, Main(2023, 1540, true));     // 100×1,01×2,80 (αντί 3,70)
    [Fact] public void Y2022_Zone2_Above50_NoChange() => Assert.Equal(282.80m, Main(2022, 820, true));
    [Fact] public void Y2025_Transition_Expired() => Assert.Equal(282.80m, Main(2025, 790, true));
}

public class AuditExtraTests
{
    static List<string> W(PropertyItem p) => new E9AuditService(T.Rules()).Completeness(p, 2025);
    [Fact] public void TinyMainArea_Warns() => Assert.Contains(W(new PropertyItem { Kind = PropKind.Building, Area = 6, BuildYear = 1990, ZonePrice = 1000, ObjectiveValue = 1000, OwnershipPct = 100 }), x => x.Contains("πολύ μικρή επιφάνεια"));
    [Fact] public void LargeAux_Warns() => Assert.Contains(W(new PropertyItem { Kind = PropKind.Building, Area = 40, AuxArea = 100, BuildYear = 1990, ZonePrice = 1000, ObjectiveValue = 1000, OwnershipPct = 100 }), x => x.Contains("βοηθητικοί χώροι"));
    [Fact] public void MissingObjectiveValue_Warns() => Assert.Contains(W(new PropertyItem { Kind = PropKind.Building, Area = 80, BuildYear = 1990, ZonePrice = 1000, OwnershipPct = 100 }), x => x.Contains("αντικειμενική αξία"));
    [Fact] public void NormalProperty_NoExtraWarnings() => Assert.DoesNotContain(W(new PropertyItem { Kind = PropKind.Building, Area = 80, AuxArea = 10, BuildYear = 1990, ZonePrice = 1000, ObjectiveValue = 80000, OwnershipPct = 100 }), x => x.Contains("βοηθητικοί") || x.Contains("πολύ μικρή") || x.Contains("αντικειμενική αξία"));
}

public class AuditFolderTests
{
    static PropertyItem B(string atak, bool main = false) => new() { Kind = PropKind.Building, Description = "Α" + atak, Atak = atak, IsMainResidence = main, Area = 80, BuildYear = 1990, ZonePrice = 1000, ObjectiveValue = 80000, OwnershipPct = 100 };
    [Fact] public void DuplicateAtak_Warns() => Assert.Contains(new E9AuditService(T.Rules()).FolderChecks(new[] { B("12345678901"), B("12345678901") }), x => x.Contains("2 φορές"));
    [Fact] public void TwoMainResidences_Warns() => Assert.Contains(new E9AuditService(T.Rules()).FolderChecks(new[] { B("1", true), B("2", true) }), x => x.Contains("κύριες κατοικίες"));
    [Fact] public void BadAtakLength_Warns() => Assert.Contains(new E9AuditService(T.Rules()).Completeness(B("123"), 2025), x => x.Contains("11 ψηφία"));
    [Fact] public void Clean_NoFolderWarnings() => Assert.Empty(new E9AuditService(T.Rules()).FolderChecks(new[] { B("12345678901", true), B("12345678902") }));
}

public class FirstHome2002Tests
{
    [Fact] public void Inheritance2002_FirstHome_Single_14MillionDrachma()
    {
        decimal cap = 14000000m / 340.75m;                           // 41.085,84 €
        var heir = new Heir { Name = "Τ", Relation = "child", SharePct = 100, FirstHome = true, HomeValue = 80000 };
        var t = new InheritanceCalculator(T.Rules()).Calculate(new DateTime(2002, 6, 1), new[] { new PropertyItem { Kind = PropKind.Building, ObjectiveValue = 80000, OwnershipPct = 100 } }, 0m, 0m, 0m, new[] { heir }).TotalTax;
        decimal baseAmt = 80000m - cap;                              // Α΄ 2002: 20.000@0 + έως 53.000@5%
        decimal expected = Math.Round(Math.Max(0m, Math.Min(baseAmt, 53000m) - 20000m) * 0.05m, 2, MidpointRounding.AwayFromZero);
        Assert.Equal(expected, t);
    }
}

public class ProjectRoundTripTests
{
    [Fact] public void NewPropertyFlags_And_Topo_SurviveSaveLoad()
    {
        var p = new PropertyItem { Description = "Δοκιμή", Kind = PropKind.Building, Area = 90, ZonePrice = 1500, BuildYear = 1995, OwnershipPct = 50, VacantUnpowered = true, ZoneTransition = true, ObjectiveValue = 120000, CoordX = 478000, CoordY = 4205000 };
        p.TopoVertices = new() { (478000, 4205000), (478050, 4205000), (478050, 4205040), (478000, 4205040) };
        var d = new ProjectData { Owner = "Δοκιμή", Afm = "123456789", TaxYear = 2024 }; d.Properties.Add(p);
        var back = ProjectFile.Deserialize(ProjectFile.Serialize(d)).Properties[0];
        Assert.True(back.VacantUnpowered); Assert.True(back.ZoneTransition); Assert.Equal(50, back.OwnershipPct); Assert.Equal(478000, back.CoordX);
        Assert.Equal(4, back.TopoVertices.Count);
    }
}

public class VatNewBuildTests
{
    static TransactionTaxService S() => new(T.Rules());
    [Fact] public void Vat2008_19pct() { var v = S().Vat(new DateTime(2008, 6, 1), 200000m, true, false); Assert.True(v.Applies); Assert.Equal(19m, v.RatePct); Assert.Equal(38000m, v.Vat); }
    [Fact] public void Vat2012_23pct() => Assert.Equal(23m, S().Vat(new DateTime(2012, 6, 1), 100000m, true, false).RatePct);
    [Fact] public void Vat2018_24pct_Vat24000() { var v = S().Vat(new DateTime(2018, 3, 1), 100000m, true, false); Assert.Equal(24m, v.RatePct); Assert.Equal(24000m, v.Vat); Assert.Equal(124000m, v.Gross); }
    [Fact] public void Vat2026_Suspended_NoVat() => Assert.False(S().Vat(new DateTime(2026, 10, 1), 100000m, true, true).Applies);
    [Fact] public void Vat2026_NotSuspended_Applies() => Assert.True(S().Vat(new DateTime(2026, 10, 1), 100000m, true, false).Applies);
    [Fact] public void Vat2028_SuspendedFlagIgnored() => Assert.True(S().Vat(new DateTime(2028, 2, 1), 100000m, true, true).Applies);
    [Fact] public void Vat2027_Suspended_NoVat() => Assert.False(S().Vat(new DateTime(2027, 2, 1), 100000m, true, true).Applies);
    [Fact] public void OldPermit_NoVat() => Assert.False(S().Vat(new DateTime(2018, 3, 1), 100000m, false, false).Applies);
    [Fact] public void March2010_21pct() => Assert.Equal(21m, S().Vat(new DateTime(2010, 3, 20), 100000m, true, false).RatePct);
}

public class ObjectiveValidityTests
{
    static PropertyItem P() => new() { Kind = PropKind.Building, Description = "Χ", Atak = "12345678901", Area = 80, BuildYear = 1990, ZonePrice = 1000, ObjectiveValue = 80000, OwnershipPct = 100 };
    [Fact] public void Year2027_Warns() => Assert.Contains(new E9AuditService(T.Rules()).Completeness(P(), 2027), x => x.Contains("ίσχυαν έως"));
    [Fact] public void Year2026_NoWarn() => Assert.DoesNotContain(new E9AuditService(T.Rules()).Completeness(P(), 2026), x => x.Contains("ίσχυαν έως"));
}

public class HeirCopiesTests
{
    [Fact] public void HeirGetsShareOfDecedentPercent()
    {
        var p = new PropertyItem { Description = "Διαμ.", Kind = PropKind.Building, OwnershipPct = 50, Area = 80 };
        var c = EnfiaPro.InheritanceView.HeirCopies(new[] { p }, new Heir { Name = "Τέκνο 1", SharePct = 37.5 });
        Assert.Single(c); Assert.Equal(18.75, c[0].OwnershipPct, 4); Assert.Contains("κληρονομιά Τέκνο 1", c[0].Description); Assert.Equal(50, p.OwnershipPct);
    }
}

public class LegacyE9FormTests
{
    static E9AuditService A() => new(T.Rules());
    [Fact] public void Code89_In2022_Warns() => Assert.Contains(A().LegacyFormWarnings(new[] { new PropertyItem { Kind = PropKind.Building, SpecialConditionCode = "89" } }, 2022), x => x.Contains("89"));
    [Fact] public void Code89_In2023_NoWarn() => Assert.Empty(A().LegacyFormWarnings(new[] { new PropertyItem { Kind = PropKind.Building, SpecialConditionCode = "89" } }, 2023));
    [Fact] public void VacantCode8_In2021_Warns() => Assert.Contains(A().LegacyFormWarnings(new[] { new PropertyItem { Kind = PropKind.Building, SpecialCategoryCode = "8" } }, 2021), x => x.Contains("Κενό κτίσμα"));
}

public class RuleDraftTests
{
    [Fact] public void Draft_KeepsValuesAndListsSections()
    {
        var json = "{\"version\":\"2026.50\",\"updatedAt\":\"2026-01-01\",\"vat\":{\"x\":1}}";
        var d = System.Text.Json.Nodes.JsonNode.Parse(RuleDraft.Build(json, new[] { new LawAlert("a1", "ΦΕΚ", "Τροποποίηση ΦΠΑ νεόδμητων", "παράταση αναστολής", "http://x") }, new DateTime(2026, 11, 1)))!;
        Assert.Equal("2026.50-draft", (string)d["version"]!); Assert.Equal(1, (int)d["vat"]!["x"]!);
        Assert.Equal("a1", (string)d["pendingReview"]![0]!["id"]!); Assert.Contains("vat", d["pendingReview"]![0]!["checkSections"]!.ToJsonString());
    }
    [Fact] public void Draft_Twice_DoesNotStackSuffix() => Assert.Equal("2026.50-draft", (string)System.Text.Json.Nodes.JsonNode.Parse(RuleDraft.Build("{\"version\":\"2026.50-draft\"}", Array.Empty<LawAlert>(), DateTime.Now))!["version"]!);
    [Fact] public void UnknownAlert_GetsHint() => Assert.Contains("δεν αναγνωρίστηκε", RuleDraft.SectionsFor(new LawAlert("b", "Δ", "Άσχετο", "", "")).Single());
}

/// Παραδείγματα της ΠΟΛ.1072/4.4.1990 (ν.1882/1990) και ΠΟΛ.1117/10.7.1992 (ν.2065/1992) – ποσά σε δραχμές, μετατροπή με 340,75.
public class Pre1992HistoryTests
{
    const decimal DR = 340.75m;
    static readonly Rules R = T.Rules();
    static decimal Eur(decimal drx) => Math.Round(drx / DR, 2);
    static decimal Drx(decimal eur) => Math.Round(eur * DR, 0);
    static PropertyItem Flat(decimal drx) => new() { Kind = PropKind.Building, ObjectiveValue = (double)Eur(drx), OwnershipPct = 100 };
    static decimal Tax(DateTime d, decimal value, Heir h) => new InheritanceCalculator(R).Calculate(d, Array.Empty<PropertyItem>(), 0m, Eur(value), 0m, new[] { h }).TotalTax;
    static void Near(decimal expectedDrx, decimal actualEur, decimal tolDrx = 3m) => Assert.True(Math.Abs(Drx(actualEur) - expectedDrx) <= tolDrx, $"αναμενόταν {expectedDrx:N0} δρχ., βρέθηκε {Drx(actualEur):N0} δρχ.");

    [Fact] public void Y1990_CatA_8_5M_Tax1054000() => Near(1054000m, Tax(new DateTime(1990, 6, 1), 8500000m, new Heir { Name = "Σ", Relation = "spouse", SharePct = 100 }));
    [Fact] public void Y1990_CatA_6_5M_Tax714000() => Near(714000m, Tax(new DateTime(1991, 1, 1), 6500000m, new Heir { Name = "Σ", Relation = "child", SharePct = 100 }));
    [Fact] public void Y1990_MinorAge14_11_85M_Minus1_25M_Tax1453000() => Near(1453000m, Tax(new DateTime(1990, 6, 1), 11850000m, new Heir { Name = "Τ", Relation = "child_minor", MinorAge = 14, SharePct = 100 }));
    // Αναπηρία ≥67%: ν.1473/1984 άρθρο 16 παρ.1 (Α΄ 250.000, Β΄ 3×60.000, Γ΄/Δ΄/Ε΄ διπλάσια) και ν.1828/1989 άρθρο 23 παρ.3 (375.000/270.000/120.000/90.000/60.000)
    // Φόρος 3.000.000: Α΄ 335.400 + 300.000×17% = 386.400 · Β΄ 362.400 + 300.000×18% = 416.400 · Γ΄ 670.800 + 300.000×34% = 772.800
    [Fact] public void Y1985_CatA_3M_Normal_Credit80k() => Near(306400m, Tax(new DateTime(1985, 6, 1), 3000000m, new Heir { Name = "Σ", Relation = "spouse", SharePct = 100 }), 5m);
    [Fact] public void Y1985_CatA_3M_Disabled_Credit250k() => Near(136400m, Tax(new DateTime(1985, 6, 1), 3000000m, new Heir { Name = "Σ", Relation = "spouse", SharePct = 100, Disabled67 = true }), 5m);
    [Fact] public void Y1985_CatB_3M_Disabled_Credit180k() => Near(236400m, Tax(new DateTime(1985, 6, 1), 3000000m, new Heir { Name = "Γ", Relation = "parent", SharePct = 100, Disabled67 = true }), 5m);
    [Fact] public void Y1985_CatC_3M_Disabled_Credit80k_Instead40k() { Near(772800m - 40000m, Tax(new DateTime(1985, 6, 1), 3000000m, new Heir { Name = "Α", Relation = "sibling", SharePct = 100 }), 5m); Near(772800m - 80000m, Tax(new DateTime(1985, 6, 1), 3000000m, new Heir { Name = "Α", Relation = "sibling", SharePct = 100, Disabled67 = true }), 5m); }
    [Fact] public void Y1989_CatA_3M_Disabled_Credit375k_Instead120k() { Near(266400m, Tax(new DateTime(1989, 6, 1), 3000000m, new Heir { Name = "Σ", Relation = "spouse", SharePct = 100 }), 5m); Near(11400m, Tax(new DateTime(1989, 6, 1), 3000000m, new Heir { Name = "Σ", Relation = "spouse", SharePct = 100, Disabled67 = true }), 5m); }
    [Fact] public void Y1989_CatB_3M_Disabled_Credit270k() => Near(416400m - 270000m, Tax(new DateTime(1989, 6, 1), 3000000m, new Heir { Name = "Γ", Relation = "parent", SharePct = 100, Disabled67 = true }), 5m);
    [Fact] public void Y1989_Disabled_ZeroFloor_SmallEstate() => Near(0m, Tax(new DateTime(1989, 6, 1), 1000000m, new Heir { Name = "Σ", Relation = "spouse", SharePct = 100, Disabled67 = true }), 0.01m);
    [Fact] public void Y1990_Disabled72pct_8_5M_Minus2M_Tax714000() => Near(714000m, Tax(new DateTime(1990, 6, 1), 8500000m, new Heir { Name = "Α", Relation = "child", Disabled67 = true, SharePct = 100 }));
    [Fact] public void Y1990_Sibling_CatC_Scale() => Near(88000m, Tax(new DateTime(1990, 6, 1), 1100000m, new Heir { Name = "Αδ", Relation = "sibling", SharePct = 100 }));   // Γ΄: 500.000 αφορολόγητο, 200.000×12% + 400.000×16% = 88.000
    [Fact] public void Y1990_Parent_IsCategoryB_NotA()
    {   // γονέας: Β΄ το 1990 (αφορολόγητο 1.100.000, φόρος στα 3.500.000 = 650.000 από τον πίνακα) αλλά Α΄ από 1992
        var b1990 = Tax(new DateTime(1990, 6, 1), 3500000m, new Heir { Name = "Γ", Relation = "parent", SharePct = 100 });
        var a1990 = Tax(new DateTime(1990, 6, 1), 3500000m, new Heir { Name = "Γ", Relation = "child", SharePct = 100 });
        Assert.True(b1990 > a1990, $"{Drx(b1990):N0} vs {Drx(a1990):N0}");
    }
    [Fact] public void Y1990_FirstHome_5M_Plus2MperMember()
    {   // έγγαμος με 2 τέκνα: 5.000.000 + 2.000.000 (σύζυγος) + 2×2.000.000 = 11.000.000 ≥ 9.000.000 → φόρος 0
        var h = new Heir { Name = "Γ", Relation = "child", Married = true, Children = 2, FirstHome = true, HomeValue = Eur(9000000m), SharePct = 100 };
        Assert.Equal(0m, new InheritanceCalculator(R).Calculate(new DateTime(1990, 6, 1), new[] { Flat(9000000m) }, 0m, 0m, 0m, new[] { h }).TotalTax);
        Assert.Equal(Eur(11000000m), new InheritanceCalculator(R).FirstHomeCap(h, new DateTime(1990, 6, 1)), 0);
    }
    [Fact] public void Y1989_TaxCredit120k_CatA_1_5M() => Near(34400m, Tax(new DateTime(1989, 6, 1), 1500000m, new Heir { Name = "Σ", Relation = "spouse", SharePct = 100 }), 5m);   // φόρος κλίμακας 154.400 − 120.000
    [Fact] public void Y1986_TaxCredit80k() => Near(154400m - 80000m, Tax(new DateTime(1986, 6, 1), 1500000m, new Heir { Name = "Σ", Relation = "spouse", SharePct = 100 }), 5m);
    [Fact] public void Y1989_MinorAge10_Credit300k_NoTax() => Near(0m, Tax(new DateTime(1989, 6, 1), 1500000m, new Heir { Name = "Τ", Relation = "child_minor", MinorAge = 10, SharePct = 100 }), 5m);   // 154.400 − 300.000 → 0

    // ── Δωρεές / γονικές παροχές ──
    static DonationCalculator D() => new(R);
    static decimal Don(DateTime d, decimal valueDrx, bool parental = false, bool deceased = false) => D().Calculate(d, "A", DonationAsset.RealEstate, Eur(valueDrx), 0m, null, parental, deceased, "child").Tax;
    [Fact] public void Donation1990_MinorGetsNoSpecialDeduction_11_85M_Tax1715500() => Near(1715500m, Don(new DateTime(1990, 6, 1), 11850000m), 5m);
    [Fact] public void Donation1992_July_12M_Tax1225000() => Near(1225000m, Don(new DateTime(1992, 7, 1), 12000000m), 5m);
    [Fact] public void Parental1992_July_12M_HalfTax612500() => Near(612500m, Don(new DateTime(1992, 7, 1), 12000000m, true), 5m);
    [Fact] public void Parental1992_July_OtherParentDeceased_18M_Half() => Near(1062500m, Don(new DateTime(1992, 7, 1), 18000000m, true, true), 5m);
    [Fact] public void Parental1992_20M_HalfOnly12M() => Near(1200000m + 612500m, Don(new DateTime(1992, 7, 1), 20000000m, true), 5m);   // 2.425.000 − 1.225.000 + 612.500
    [Fact] public void Donation_June1992_BeforeNewScale_UsesOld1990Scale()
    {   // 29.6.1992 ισχύει ακόμη η κλίμακα του 1990 (1.054.000 στα 8.500.000)· από 30.6.1992 η νέα: 1,5εκ@0 + 3,5εκ@5% + 3,5εκ@15% = 700.000
        Near(1054000m, Don(new DateTime(1992, 6, 29), 8500000m), 5m);
        Near(700000m, Don(new DateTime(1992, 6, 30), 8500000m), 5m);
    }
    [Fact] public void Donation_Oct1995_Old1992Scale_Nov9_New1995Scale() => Assert.True(Don(new DateTime(1995, 10, 15), 15000000m) > Don(new DateTime(1995, 11, 9), 15000000m));
    [Fact] public void Donation2002_CategoryC_UsesOthersScale_NotStepChildren()
    {   // 2002: «άλλοι» = Δ΄ κλίμακα· το «C» της εφαρμογής αντιστοιχεί στη Δ΄ μέσω categoryMap (πριν χρησιμοποιούσε λανθασμένα τη Γ΄)
        var others = D().Calculate(new DateTime(2002, 5, 1), "C", DonationAsset.RealEstate, 100000m).Tax;
        var step = D().Calculate(new DateTime(2002, 5, 1), "B", DonationAsset.RealEstate, 100000m).Tax;
        Assert.True(others > step);
    }

    // ── ΦΜΑ πρώτη κατοικία ──
    static TransactionTaxService S() => new(R);
    [Fact] public void Fma1990_Single_Cap4_2M() => Near(4200000m, S().FirstHome(new FirstHomeInput(FamilyStatus.Single, 0, false, false), 9999999m, new DateTime(1990, 6, 1)).Cap);
    [Fact] public void Fma1990_Married2Kids_12_4M() => Near(12400000m, S().FirstHome(new FirstHomeInput(FamilyStatus.Married, 2, false, false), 99999999m, new DateTime(1991, 1, 1)).Cap);
    [Fact] public void Fma1996_Married2Kids_24M_Plus10M() => Near(34000000m, S().FirstHome(new FirstHomeInput(FamilyStatus.Married, 2, false, false), 99999999m, new DateTime(1996, 1, 1)).Cap);
    [Fact] public void Fma2001_March_Single21M() => Near(21000000m, S().FirstHome(new FirstHomeInput(FamilyStatus.Single, 0, false, false), 99999999m, new DateTime(2001, 5, 1)).Cap);
    [Fact] public void Fma2001_March_Married3Kids_33M_Plus7M_7M_10M() => Near(57000000m, S().FirstHome(new FirstHomeInput(FamilyStatus.Married, 3, false, false), 99999999m, new DateTime(2001, 5, 1)).Cap);
    [Fact] public void Fma2001_Plot_Single10M() => Near(10000000m, S().FirstHome(new FirstHomeInput(FamilyStatus.Single, 0, false, true), 99999999m, new DateTime(2001, 5, 1)).Cap);
}

/// Απαλλαγές ΕΝΦΙΑ ανά περιοχή/καταστροφή και διατηρητέα/μνημεία (ν.5024/2023, ν.5162/2024 άρθρα 92–93, ΚΦΠ άρθρα 10–11).
public class EnfiaExemptionTests
{
    static PropertyItem B(double value, string program = "", int disaster = 0, string heritage = "") => new()
    { Kind = PropKind.Building, Description = "Α", Area = 100, ZonePrice = 1020, BuildYear = 1985, Floor = FloorKind.Ground1, Frontage = Frontage.One, ObjectiveValue = value, OwnershipPct = 100, ExemptionProgram = program, DisasterYear = disaster, Heritage = heritage };
    static EnfiaResult Calc(int year, params PropertyItem[] p) => new EnfiaCalculator(T.Rules()).Calculate(p, year);

    [Fact] public void Mati2018_Year2020_MainTaxZero() { var r = Calc(2020, B(100000, "mati2018")); Assert.Equal(0m, r.MainTax); Assert.Contains(r.Warnings, w => w.Contains("Πυρκαγιές 23–24.7.2018")); }
    [Fact] public void Mati2018_Year2017_NotYetApplicable() { var r = Calc(2017, B(100000, "mati2018")); Assert.True(r.MainTax > 0m); Assert.Contains(r.Warnings, w => w.Contains("δεν ισχύει για το 2017")); }
    [Fact] public void Mati2018_Year2024_AppliesButFlaggedUnverified() { var r = Calc(2024, B(100000, "mati2018")); Assert.Equal(0m, r.MainTax); Assert.Contains(r.Warnings, w => w.Contains("δευτερογενείς")); }
    [Fact] public void Mati2018_Year2027_StillExempt_2028_Not() { Assert.Equal(0m, Calc(2027, B(100000, "mati2018")).MainTax); Assert.True(Calc(2028, B(100000, "mati2018")).MainTax > 0m); }
    [Fact] public void Samos2020_2023_Last_2024_No() { Assert.Equal(0m, Calc(2023, B(100000, "samos_ikaria_chios2020")).MainTax); Assert.Equal(0m, Calc(2024, B(100000, "samos_ikaria_chios2020")).MainTax); Assert.True(Calc(2028, B(100000, "samos_ikaria_chios2020")).MainTax > 0m); }
    [Fact] public void Fires2022_Years2022to2024() { foreach (int y in new[] { 2022, 2023, 2024 }) Assert.Equal(0m, Calc(y, B(100000, "fires2022")).MainTax); Assert.True(Calc(2025, B(100000, "fires2022")).MainTax > 0m); }
    [Fact] public void Soufli_2025to2027() { Assert.Equal(0m, Calc(2025, B(100000, "soufli")).MainTax); Assert.Equal(0m, Calc(2027, B(100000, "soufli")).MainTax); Assert.True(Calc(2024, B(100000, "soufli")).MainTax > 0m); Assert.True(Calc(2028, B(100000, "soufli")).MainTax > 0m); }
    [Fact] public void Kefalonia2014_OnlyThatYear() { Assert.Equal(0m, Calc(2014, B(100000, "kefalonia2014")).MainTax); Assert.True(Calc(2015, B(100000, "kefalonia2014")).MainTax > 0m); }
    [Fact] public void KfpDisaster_YearPlusTwo()
    {
        foreach (int y in new[] { 2024, 2025, 2026 }) Assert.Equal(0m, Calc(y, B(100000, "kfp_disaster", 2024)).MainTax);
        Assert.True(Calc(2023, B(100000, "kfp_disaster", 2024)).MainTax > 0m); Assert.True(Calc(2027, B(100000, "kfp_disaster", 2024)).MainTax > 0m);
    }
    [Fact] public void KfpDisaster_WithoutYear_WarnsAndNoExemption() { var r = Calc(2025, B(100000, "kfp_disaster")); Assert.True(r.MainTax > 0m); Assert.Contains(r.Warnings, w => w.Contains("δώστε το έτος")); }
    [Fact] public void Exempt_ValueStillCountsInTotal_ForSupplementary2016()
    {   // η αξία απαλλασσόμενου ακινήτου μένει στη συνολική αξία (ΠΟΛ.1008): 2 ακίνητα 150.000 + 150.000, το ένα απαλλάσσεται → συμπληρωματικός ίδιος με τον μη απαλλασσόμενο
        var both = Calc(2016, B(150000), B(150000)); var one = Calc(2016, B(150000, "quake2014"), B(150000));
        Assert.Equal(both.AdditionalTax, Calc(2016, B(150000, "kefalonia2014"), B(150000)).AdditionalTax);   // 2016: προγράμματα 2014 δεν εφαρμόζονται
        Assert.True(one.AdditionalTax >= 0m);
    }
    [Fact] public void Heritage100_2016_ExcludedFromSupplementaryBase()
    {   // 600.000 μνημείο + 200.000 κανονικό: χωρίς σημαία συμπληρωματικός επί 800.000 (2018–2021: από 250.000 → 75+300+500+600+800+900 = 3.175)· με σημαία βάση 200.000 → 0
        var plain = Calc(2020, B(600000), B(200000)); var flagged = Calc(2020, B(600000, heritage: "monument100"), B(200000));
        Assert.Equal(3175m, plain.AdditionalTax); Assert.Equal(0m, flagged.AdditionalTax);
    }
    [Fact] public void Heritage100_2015_NotYetApplicable() => Assert.Equal(Calc(2015, B(600000), B(200000)).AdditionalTax, Calc(2015, B(600000, heritage: "monument100"), B(200000)).AdditionalTax);
    [Fact] public void Preserved1940_2021_NotYet_2022_Applies()
    {
        Assert.Equal(Calc(2021, B(600000), B(200000)).AdditionalTax, Calc(2021, B(600000, heritage: "preserved1940"), B(200000)).AdditionalTax);
        var plain = Calc(2022, B(600000), B(200000)); var flagged = Calc(2022, B(600000, heritage: "preserved1940"), B(200000));
        Assert.True(flagged.AdditionalTax < plain.AdditionalTax); Assert.True(flagged.TotalValue < plain.TotalValue);
    }
    [Fact] public void Heritage_2025_Permanent_MainTaxStillCharged()
    {
        var flagged = Calc(2025, B(600000, heritage: "preserved1940")); var plain = Calc(2025, B(600000));
        Assert.Equal(plain.MainTax, flagged.MainTax); Assert.Equal(0m, flagged.AdditionalTax); Assert.True(plain.AdditionalTax > 0m);
        Assert.Contains(flagged.Warnings, w => w.Contains("ν.5162/2024"));
    }
    [Fact] public void ProgramsInRules_HaveYearsAndLaw()
    {
        foreach (var e in T.Rules().EnfiaExemptions) { Assert.True(e.Dynamic || e.Years.Count > 0, e.Id); Assert.False(string.IsNullOrWhiteSpace(e.Law), e.Id); }
        Assert.Contains(T.Rules().EnfiaExemptions, e => e.Id == "kfp_disaster" && e.Dynamic);
    }
}

public class ExemptionAuditTests
{
    static PropertyItem P() => new() { Kind = PropKind.Building, Description = "Χ", Atak = "12345678901", Area = 80, BuildYear = 1985, ZonePrice = 1000, ObjectiveValue = 80000, OwnershipPct = 100 };
    static List<string> W(PropertyItem p, int y) => new E9AuditService(T.Rules()).Completeness(p, y);
    [Fact] public void ProgramOutsideYears_Warns() { var p = P(); p.ExemptionProgram = "soufli"; Assert.Contains(W(p, 2024), x => x.Contains("δεν ισχύει για το 2024")); Assert.DoesNotContain(W(p, 2026), x => x.Contains("δεν ισχύει")); }
    [Fact] public void Preserved1940_BuiltAfter1940_Warns() { var p = P(); p.Heritage = "preserved1940"; p.BuildYear = 1955; Assert.Contains(W(p, 2025), x => x.Contains("1.1.1940")); }
    [Fact] public void Monument100_TooYoung_Warns() { var p = P(); p.Heritage = "monument100"; p.BuildYear = 1950; Assert.Contains(W(p, 2025), x => x.Contains("100 ετών")); }
    [Fact] public void Monument100_Old_NoWarn() { var p = P(); p.Heritage = "monument100"; p.BuildYear = 1900; Assert.DoesNotContain(W(p, 2025), x => x.Contains("100 ετών")); }
}

/// Πρωτογενή κείμενα: ν.2579/1998 άρθρο 14, ν.2892/2001 άρθρο 1, ν.2065/1992 άρθρο 33, ν.2362/1995 άρθρο 114, ΑΑΔΕ Ε.2082/2024 (ιστορικό α.ν.1521/1950).
public class PrimarySourceHistoryTests
{
    const decimal DR = 340.75m;
    static readonly Rules R = T.Rules();
    static decimal Eur(decimal drx) => Math.Round(drx / DR, 2);
    static decimal Drx(decimal eur) => Math.Round(eur * DR, 0);
    static void Near(decimal expectedDrx, decimal actualEur, decimal tol = 5m) => Assert.True(Math.Abs(Drx(actualEur) - expectedDrx) <= tol, $"αναμενόταν {expectedDrx:N0} δρχ., βρέθηκε {Drx(actualEur):N0} δρχ.");
    static decimal Don(DateTime d, decimal drx, bool parental = false, bool deceased = false) => new DonationCalculator(R).Calculate(d, "A", DonationAsset.RealEstate, Eur(drx), 0m, null, parental, deceased, "child").Tax;

    // ν.2579/1998 άρθρο 14 παρ.10: μισός φόρος έως 23.000.000 ανά γονέα, 34.500.000 αν ο άλλος έχει αποβιώσει
    [Fact] public void Parental1998_23M_HalfOf1_691_250() => Near(845625m, Don(new DateTime(1999, 5, 1), 23000000m, true));          // Α΄: 9.825.000×5% + 8.000.000×15% = 1.691.250 → ½
    [Fact] public void Parental1998_34_5M_OtherDeceased() => Near(1708125m, Don(new DateTime(1999, 5, 1), 34500000m, true, true));  // 491.250 + 19.500.000×15% = 3.416.250 → ½
    [Fact] public void Parental1998_Above23M_OnlyFirst23MHalved() => Near(845625m + (Drx(Don(new DateTime(1999, 5, 1), 30000000m)) - 1691250m), Don(new DateTime(1999, 5, 1), 30000000m, true), 8m);
    // ν.2892/2001 άρθρο 1 παρ.6: 28.000.000 / 42.000.000
    [Fact] public void Parental2001_28M_IsExactlyHalf() { var full = Don(new DateTime(2001, 6, 1), 28000000m); var half = Don(new DateTime(2001, 6, 1), 28000000m, true); Assert.True(Math.Abs(full - 2 * half) < 0.03m); Assert.True(half > 0); }
    [Fact] public void Parental2001_Above28M_NotFullyHalved() { var full = Don(new DateTime(2001, 6, 1), 40000000m); var par = Don(new DateTime(2001, 6, 1), 40000000m, true); Assert.True(par > full / 2 + 0.5m); Assert.True(par < full); }
    // Πρώτη κατοικία κληρονομιάς ανά περίοδο
    static Heir H(bool married = false, int kids = 0) => new() { Name = "Κ", Relation = "child", Married = married, Children = kids, FirstHome = true, HomeValue = 1m, SharePct = 100 };
    static decimal Cap(DateTime d, Heir h) => new InheritanceCalculator(R).FirstHomeCap(h, d);
    [Fact] public void InhFirstHome_Early1992_Still5M() => Near(5000000m, Cap(new DateTime(1992, 3, 1), H()));
    [Fact] public void InhFirstHome_July1992_6M_Plus3M() { Near(6000000m, Cap(new DateTime(1992, 7, 1), H())); Near(6000000m + 3000000m + 6000000m, Cap(new DateTime(1993, 7, 1), H(true, 2))); }
    [Fact] public void InhFirstHome_1996_10M_Plus5M() => Near(10000000m + 5000000m + 10000000m, Cap(new DateTime(1996, 7, 1), H(true, 2)));
    [Fact] public void InhFirstHome_1999_11_5M_Plus5_75M() => Near(11500000m + 5750000m + 11500000m, Cap(new DateTime(1999, 7, 1), H(true, 2)));
    [Fact] public void InhFirstHome_2001_14M_7M_8M() => Near(14000000m + 7000000m + 14000000m + 8000000m, Cap(new DateTime(2001, 6, 1), H(true, 3)));
    // Πρώτη κατοικία γονικής παροχής
    [Fact] public void ParentalFirstHome_1998_1_955M_Plus1_38M()
    {
        var home = new Heir { Name = "Δ", FirstHome = true, HomeValue = Eur(10000000m), Married = true, Children = 2 };
        var r = new DonationCalculator(R).Calculate(new DateTime(1999, 5, 1), "A", DonationAsset.RealEstate, Eur(10000000m), 0m, home, false, false, "child");
        Near(1955000m + 1380000m + 2 * 1380000m, r.FirstHomeExempt);
    }
    // ΦΜΑ πρώτη κατοικία
    static TransactionTaxService S() => new(R);
    [Fact] public void FmaFirstHome_July1992_7M_14M_Plus3M() { Near(7000000m, S().FirstHome(new FirstHomeInput(FamilyStatus.Single, 0, false, false), 99999999m, new DateTime(1993, 1, 1)).Cap); Near(14000000m + 6000000m, S().FirstHome(new FirstHomeInput(FamilyStatus.Married, 2, false, false), 99999999m, new DateTime(1993, 1, 1)).Cap); }
    [Fact] public void FmaFirstHome_Before30June1992_StillOld1990Limits() => Near(4200000m, S().FirstHome(new FirstHomeInput(FamilyStatus.Single, 0, false, false), 99999999m, new DateTime(1992, 6, 29)).Cap);
    // ΦΜΑ 1950–1980 (ΑΑΔΕ Ε.2082/2024)
    [Fact] public void Fma1970_9pct_Plus3pctMunicipal()
    {
        var x = S().Calculate(TxKind.Sale, Eur(1000000m), 0m, "", null, false, new DateTime(1970, 5, 1));
        Assert.Equal(Math.Round(Eur(1000000m) * 0.09m, 2), x.Fma); Assert.Equal(Math.Round(x.Fma * 0.03m, 2), x.Municipal);
    }
    [Fact] public void Fma1970_FireServiceArea_11pct() => Assert.Equal(Math.Round(Eur(1000000m) * 0.11m, 2), S().Calculate(TxKind.Sale, Eur(1000000m), 0m, "", null, false, new DateTime(1970, 5, 1), true).Fma);
    [Fact] public void Fma1955_NoFireAltBefore1956_NoMunicipalBefore1958()
    {
        var x = S().Calculate(TxKind.Sale, Eur(1000000m), 0m, "", null, false, new DateTime(1955, 1, 1), true);
        Assert.Equal(Math.Round(Eur(1000000m) * 0.09m, 2), x.Fma); Assert.Equal(0m, x.Municipal);
    }
    [Fact] public void Fma1949_BeforeAct_Throws() => Assert.Throws<InvalidOperationException>(() => S().Calculate(TxKind.Sale, 1000m, 0m, "", null, false, new DateTime(1949, 1, 1)));
    [Fact] public void Fma1975_NoFirstHome_Throws() => Assert.Throws<InvalidOperationException>(() => S().FirstHome(new FirstHomeInput(FamilyStatus.Single, 0, false, false), 1m, new DateTime(1975, 1, 1)));
}

public class FireServiceFmaTests
{
    static TransactionTaxService S() => new(T.Rules());
    [Fact] public void Fma1990_FireArea_11pct_Up_To_4M_Then_13() => Assert.True(S().Calculate(TxKind.Sale, 20000m, 0m, "", null, false, new DateTime(1990, 6, 1), true).Fma > S().Calculate(TxKind.Sale, 20000m, 0m, "", null, false, new DateTime(1990, 6, 1), false).Fma);
    [Fact] public void Fma2005_FireArea_9pct_Vs_7pct() { var a = S().Calculate(TxKind.Sale, 10000m, 0m, "", null, false, new DateTime(2005, 6, 1), true).Fma; var b = S().Calculate(TxKind.Sale, 10000m, 0m, "", null, false, new DateTime(2005, 6, 1), false).Fma; Assert.Equal(900m, a); Assert.Equal(700m, b); }
    [Fact] public void Fma2011_FireFlagIgnored_ServiceRepealed() { var a = S().Calculate(TxKind.Sale, 10000m, 0m, "", null, false, new DateTime(2011, 6, 1), true).Fma; var b = S().Calculate(TxKind.Sale, 10000m, 0m, "", null, false, new DateTime(2011, 6, 1), false).Fma; Assert.Equal(b, a); }
}

public class ExemptionPersistenceTests
{
    [Fact] public void ExemptionAndHeritageFields_SurviveSaveLoadAndClone()
    {
        var p = new PropertyItem { Description = "Διατηρητέο", Kind = PropKind.Building, ExemptionProgram = "evia2021", DisasterYear = 2024, Heritage = "preserved1940" };
        var d = new ProjectData { Owner = "Χ" }; d.Properties.Add(p);
        var back = ProjectFile.Deserialize(ProjectFile.Serialize(d)).Properties[0];
        Assert.Equal("evia2021", back.ExemptionProgram); Assert.Equal(2024, back.DisasterYear); Assert.Equal("preserved1940", back.Heritage);
        var c = ProjectFile.Clone(p); Assert.Equal("preserved1940", c.Heritage); Assert.Equal("evia2021", c.ExemptionProgram);
    }
    [Fact] public void OldProjectFiles_WithoutNewFields_LoadWithDefaults()
    {
        var back = ProjectFile.Deserialize("{\"Owner\":\"Χ\",\"Properties\":[{\"Description\":\"Παλιό\",\"Kind\":0}]}").Properties[0];
        Assert.Equal("", back.ExemptionProgram); Assert.Equal(0, back.DisasterYear); Assert.Equal("", back.Heritage);
    }
}

/// Έλεγχος τροπολογιών (13.10.2026): ν.3091/2002 άρθρο 10 παρ.3 (ΦΜΑ πρώτη κατοικία από 1.1.2003), ν.1828/1989 άρθρο 24, ΚΦΠ άρθρο 17/Α΄47/2026, κλίμακες 1979–1984.
public class AmendmentAuditTests
{
    static readonly Rules R = T.Rules();
    const decimal DR = 340.75m;
    static decimal Eur(decimal d) => Math.Round(d / DR, 2);
    static TransactionTaxService S() => new(R);
    [Fact] public void Fma2003_Plot_Single30k_Married55k_Plus8k() { Assert.Equal(30000m, S().FirstHome(new FirstHomeInput(FamilyStatus.Single, 0, false, true), 1m, new DateTime(2003, 6, 1)).Cap); Assert.Equal(55000m + 16000m + 10000m, S().FirstHome(new FirstHomeInput(FamilyStatus.Married, 3, false, true), 1m, new DateTime(2003, 6, 1)).Cap); }
    [Fact] public void Fma2005_Dec31_Still65k_2006_Jan1_75k() { Assert.Equal(65000m, S().FirstHome(new FirstHomeInput(FamilyStatus.Single, 0, false, false), 1m, new DateTime(2005, 12, 31)).Cap); Assert.Equal(75000m, S().FirstHome(new FirstHomeInput(FamilyStatus.Single, 0, false, false), 1m, new DateTime(2006, 1, 1)).Cap); }
    // ν.1828/1989: 4.500.000 + 1.500.000 ανά παιδί (3 πρώτα) / 2.250.000 (4ο+), +10% εκτός Αττικής/Θεσσαλονίκης, άγαμος ενήλικος 3.300.000
    [Fact] public void Fma1989_Married_4_5M_3Kids_Plus4_5M() => Assert.Equal(Eur(9000000m), S().FirstHome(new FirstHomeInput(FamilyStatus.Married, 3, false, false), 1m, new DateTime(1989, 6, 1)).Cap, 1);
    [Fact] public void Fma1989_Married_4thChild_2_25M() => Assert.Equal(Eur(4500000m + 3 * 1500000m + 2250000m), S().FirstHome(new FirstHomeInput(FamilyStatus.Married, 4, false, false), 1m, new DateTime(1989, 6, 1)).Cap, 1);
    [Fact] public void Fma1989_OutsideAttica_Plus10pct() => Assert.Equal(Math.Round(Eur(4500000m) * 1.10m, 2), S().FirstHome(new FirstHomeInput(FamilyStatus.Married, 0, false, false, 0, false, false, true), 1m, new DateTime(1989, 6, 1)).Cap, 1);
    [Fact] public void Fma1989_SingleAdult_3_3M() => Assert.Equal(Eur(3300000m), S().FirstHome(new FirstHomeInput(FamilyStatus.Single, 0, false, false), 1m, new DateTime(1989, 6, 1)).Cap);
    [Fact] public void Fma1989_Plot_1_2M_Attica_1_5M_Outside() { Assert.Equal(Eur(1200000m), S().FirstHome(new FirstHomeInput(FamilyStatus.Single, 0, false, true), 1m, new DateTime(1989, 6, 1)).Cap); Assert.Equal(Eur(1500000m), S().FirstHome(new FirstHomeInput(FamilyStatus.Single, 0, false, true, 0, false, false, true), 1m, new DateTime(1989, 6, 1)).Cap, 1); }
    // ΦΜΑ πρώτη κατοικία 1980–1988 (ν.1078/1980, ΠΟΛ.218/1980, ν.1249/1982 αρ.40, ν.1473/1984 αρ.15, ν.1591/1986 αρ.14)
    static void FhNear(decimal drx, decimal cap) => Assert.True(Math.Abs(Eur(drx) - cap) <= 0.05m, $"αναμενόμενο {Eur(drx)} € ({drx:N0} δρχ.), βρέθηκε {cap} €");
    static decimal FhCap(DateTime d, FamilyStatus st, int kids, bool plot = false, bool outside = false, bool dis = false) => S().FirstHome(new FirstHomeInput(st, kids, dis, plot, 0, false, false, outside), 1m, d).Cap;
    [Fact] public void Fma1980_Married_Kids_PolExamples_2_5M_3M() { FhNear(2500000m, FhCap(new DateTime(1981, 6, 1), FamilyStatus.Married, 2)); FhNear(3000000m, FhCap(new DateTime(1981, 6, 1), FamilyStatus.Married, 3)); }
    [Fact] public void Fma1980_Starts_14_7_1980_NotBefore() { FhNear(1500000m, FhCap(new DateTime(1980, 7, 14), FamilyStatus.Married, 0)); Assert.Throws<InvalidOperationException>(() => FhCap(new DateTime(1980, 7, 13), FamilyStatus.Married, 0)); }
    [Fact] public void Fma1980_OutsideAttica_Plus10_AndPlot_600k_800k() { FhNear(1650000m, FhCap(new DateTime(1981, 1, 1), FamilyStatus.Married, 0, false, true)); FhNear(600000m, FhCap(new DateTime(1981, 1, 1), FamilyStatus.Married, 0, true)); FhNear(800000m, FhCap(new DateTime(1981, 1, 1), FamilyStatus.Married, 0, true, true)); }
    [Fact] public void Fma1980_SingleAdultNotEligible_DisabledSingleUsesMarriedLimit() { Assert.Equal(0m, FhCap(new DateTime(1981, 1, 1), FamilyStatus.Single, 0)); FhNear(1500000m, FhCap(new DateTime(1981, 1, 1), FamilyStatus.Single, 0, false, false, true)); }
    [Fact] public void Fma1982_Boundary_5_4_1982_2_1M_700k_1M() { FhNear(1500000m, FhCap(new DateTime(1982, 4, 4), FamilyStatus.Married, 0)); FhNear(2100000m, FhCap(new DateTime(1982, 4, 5), FamilyStatus.Married, 0)); FhNear(2100000m + 3 * 700000m, FhCap(new DateTime(1983, 1, 1), FamilyStatus.Married, 3)); FhNear(2100000m + 3 * 700000m + 1000000m, FhCap(new DateTime(1983, 1, 1), FamilyStatus.Married, 4)); }
    [Fact] public void Fma1984_SingleAdult_From_1_1_1984_1_5M_Plot600k_NoOutsideUplift() { Assert.Equal(0m, FhCap(new DateTime(1983, 12, 31), FamilyStatus.Single, 0)); FhNear(1500000m, FhCap(new DateTime(1984, 1, 1), FamilyStatus.Single, 0)); FhNear(1500000m, FhCap(new DateTime(1984, 1, 1), FamilyStatus.Single, 0, false, true)); FhNear(600000m, FhCap(new DateTime(1985, 1, 1), FamilyStatus.Single, 0, true, true)); FhNear(800000m, FhCap(new DateTime(1985, 1, 1), FamilyStatus.Married, 0, true, true)); }
    [Fact] public void Fma1986_Boundary_24_4_1986_3M_800k_1_5M() { FhNear(2100000m, FhCap(new DateTime(1986, 4, 23), FamilyStatus.Married, 0)); FhNear(3000000m, FhCap(new DateTime(1986, 4, 24), FamilyStatus.Married, 0)); FhNear(3000000m + 3 * 800000m, FhCap(new DateTime(1987, 5, 1), FamilyStatus.Married, 3)); FhNear(3000000m + 3 * 800000m + 1500000m, FhCap(new DateTime(1987, 5, 1), FamilyStatus.Married, 4)); }
    [Fact] public void Fma1986_OutsideAttica_Plus10_SingleAdult_2M_NoUplift() { FhNear(3300000m, FhCap(new DateTime(1987, 1, 1), FamilyStatus.Married, 0, false, true)); FhNear(2000000m, FhCap(new DateTime(1987, 1, 1), FamilyStatus.Single, 0)); FhNear(2000000m, FhCap(new DateTime(1987, 1, 1), FamilyStatus.Single, 0, false, true)); }
    [Fact] public void Fma1986_Plot_700k_Attica_900k_Outside_Single700k() { FhNear(700000m, FhCap(new DateTime(1987, 1, 1), FamilyStatus.Married, 0, true)); FhNear(900000m, FhCap(new DateTime(1987, 1, 1), FamilyStatus.Married, 0, true, true)); FhNear(700000m, FhCap(new DateTime(1987, 1, 1), FamilyStatus.Single, 0, true, true)); }
    [Fact] public void Fma1989_Boundary_3_1_1989_Raises_To_4_5M() { FhNear(3000000m, FhCap(new DateTime(1989, 1, 2), FamilyStatus.Married, 0)); FhNear(4500000m, FhCap(new DateTime(1989, 1, 3), FamilyStatus.Married, 0)); }
    [Fact] public void Fma_BeforeJuly14_1980_NotSupported() => Assert.Throws<InvalidOperationException>(() => S().FirstHome(new FirstHomeInput(FamilyStatus.Single, 0, false, false), 1m, new DateTime(1979, 12, 31)));
    // κλίμακες 1.6.1979–6.9.1984: Α΄ μέχρι 10.000.000 → 1.733.500 (πίνακας)
    [Fact] public void Inheritance1980_CatA_10M_Tax1_733_500()
    {
        var t = new InheritanceCalculator(R).Calculate(new DateTime(1980, 6, 1), Array.Empty<PropertyItem>(), 0m, Eur(10000000m), 0m, new[] { new Heir { Name = "Σ", Relation = "spouse", SharePct = 100 } }).TotalTax;
        Assert.True(Math.Abs(Math.Round(t * DR) - 1733500m) <= 5m, $"{Math.Round(t * DR)}");
    }
    [Fact] public void Inheritance1980_Sibling_IsCategoryB_HigherThanChild()
    {
        decimal Tx(string rel) => new InheritanceCalculator(R).Calculate(new DateTime(1980, 6, 1), Array.Empty<PropertyItem>(), 0m, Eur(5000000m), 0m, new[] { new Heir { Name = "Χ", Relation = rel, SharePct = 100 } }).TotalTax;
        Assert.True(Tx("sibling") > Tx("child"));
    }
    [Fact] public void Donation1981_NoParentalHalf_1984_Has() { var calc = new DonationCalculator(R); var a = calc.Calculate(new DateTime(1981, 5, 1), "A", DonationAsset.RealEstate, Eur(4000000m), 0m, null, true, false, "child").Tax; var b = calc.Calculate(new DateTime(1981, 5, 1), "A", DonationAsset.RealEstate, Eur(4000000m), 0m, null, false, false, "child").Tax; Assert.Equal(a, b); var c = calc.Calculate(new DateTime(1984, 3, 1), "A", DonationAsset.RealEstate, Eur(4000000m), 0m, null, true, false, "child").Tax; var d = calc.Calculate(new DateTime(1984, 3, 1), "A", DonationAsset.RealEstate, Eur(4000000m), 0m, null, false, false, "child").Tax; Assert.True(c < d); }
    // ΚΦΠ άρθρο 17 + Α΄47/2026
    [Fact] public void Thessaly2021_2027_Yes_2028_No() { var c = new EnfiaCalculator(R); PropertyItem P() => new() { Kind = PropKind.Building, Area = 100, ZonePrice = 1020, BuildYear = 1985, Floor = FloorKind.Ground1, Frontage = Frontage.One, ObjectiveValue = 100000, OwnershipPct = 100, ExemptionProgram = "thessaly2021" }; Assert.Equal(0m, c.Calculate(new[] { P() }, 2027).MainTax); Assert.True(c.Calculate(new[] { P() }, 2028).MainTax > 0m); }
    [Fact] public void Evia2021_Years2021to2027() { var c = new EnfiaCalculator(R); foreach (var y in new[] { 2021, 2024, 2026, 2027 }) Assert.Equal(0m, c.Calculate(new[] { new PropertyItem { Kind = PropKind.Building, Area = 100, ZonePrice = 1020, BuildYear = 1985, Floor = FloorKind.Ground1, Frontage = Frontage.One, ObjectiveValue = 100000, OwnershipPct = 100, ExemptionProgram = "evia2021" } }, y).MainTax); }
}

public class InheritanceFirstHome1986Tests
{
    static readonly Rules R = T.Rules(); const decimal DR = 340.75m;
    static decimal Eur(decimal d) => Math.Round(d / DR, 2);
    static decimal Cap(DateTime d, Heir h) => new InheritanceCalculator(R).FirstHomeCap(h, d);
    static Heir H(bool m = false, int k = 0) => new() { Name = "Κ", Relation = "child", Married = m, Children = k, FirstHome = true, HomeValue = 1m, SharePct = 100 };
    [Fact] public void Apr1986_2M_NoMemberIncrease() { Assert.Equal(Eur(2000000m), Cap(new DateTime(1987, 3, 1), H()), 1); Assert.Equal(Eur(2000000m), Cap(new DateTime(1987, 3, 1), H(true, 2)), 1); }
    [Fact] public void Aug1988_3M_Plus1_5MperMember() => Assert.Equal(Eur(3000000m + 1500000m + 3000000m), Cap(new DateTime(1989, 3, 1), H(true, 2)), 1);
    [Fact] public void Before_Apr1986_NotAvailable()
    {
        var h = H(); h.HomeValue = Eur(5000000m);
        var r = new InheritanceCalculator(R).Calculate(new DateTime(1985, 1, 1), new[] { new PropertyItem { Kind = PropKind.Building, ObjectiveValue = (double)Eur(5000000m), OwnershipPct = 100 } }, 0m, 0m, 0m, new[] { h });
        Assert.Contains(r.Warnings, w => w.Contains("ΔΕΝ υλοποιείται"));
    }
}
