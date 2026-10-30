using EnfiaPro.Models;
using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

/// ν.5301/2026 (ΦΕΚ Α΄74/15.5.2026) άρθρο 33: νέα παρ.5 στην Ενότητα Ε΄ του άρθρου 11 ΚΦΠ – η αξία των δικαιωμάτων που απαλλάσσονται κατά το άρθρο 10 παρ.2
/// (απαγόρευση χρήσης) δεν συνυπολογίζεται στη συνολική αξία για την προσαύξηση· ισχύς από 1.1.2022 (άρθρο 127 παρ.4α).
public class Law5301Tests
{
    static readonly Rules R = T.Rules();
    static PropertyItem B(decimal value, UseBan ban = UseBan.None, bool exempt = false) => new() { Kind = PropKind.Building, Description = "Κ", Area = 100, ZonePrice = 1500, BuildYear = 2000, ObjectiveValue = (double)value, OwnershipPct = 100, PartialBan = ban, Exempt = exempt };

    [Theory] [InlineData(2022)] [InlineData(2025)] [InlineData(2026)]
    public void FullBan_NotCountedInSurchargeTotal(int year)
    {
        // 300.000 € κανονικό + 300.000 € με πλήρη απαγόρευση: συνολική αξία 600.000 (προσαύξηση 5% ΑΝ μετρούσε), για την προσαύξηση 300.000 → 0%
        var r = new EnfiaCalculator(R).Calculate(new[] { B(300000m), B(300000m, UseBan.Full) }, year);
        Assert.Equal(600000m, r.TotalValue);
        Assert.Equal(0m, r.SurchargePct);
        Assert.Equal(0m, r.Items[1].MainTax);
    }

    [Fact] public void DeclaredExemption_StillCounts_LawDoesNotSayOtherwise()
    {
        var r = new EnfiaCalculator(R).Calculate(new[] { B(300000m), B(300000m, exempt: true) }, 2026);
        Assert.Equal(5m, r.SurchargePct);
    }

    [Fact] public void NormalProperties_AboveThreshold_StillSurcharged()
    {
        var r = new EnfiaCalculator(R).Calculate(new[] { B(300000m), B(300000m) }, 2026);
        Assert.Equal(5m, r.SurchargePct);
    }

    [Fact] public void BeforeLawEffectDate_NotApplied()
    {
        // πριν το 2022 δεν υπήρχε προσαύξηση (συμπληρωματικός φόρος)· ο κανόνας δεν πρέπει να τη δημιουργεί
        var r = new EnfiaCalculator(R).Calculate(new[] { B(300000m), B(300000m, UseBan.Full) }, 2021);
        Assert.Equal(0m, r.SurchargePct);
    }

    [Fact] public void PartialBan_KeepsPercentReduction()
    {
        var plain = new EnfiaCalculator(R).Calculate(new[] { B(150000m) }, 2026).Items[0].MainTax;
        var part = new EnfiaCalculator(R).Calculate(new[] { B(150000m, UseBan.PartialInsidePlan) }, 2026).Items[0].MainTax;
        Assert.Equal(Money.R(plain * 0.4m), part);
    }

    [Fact] public void RuleMetadata_RecordsEffectiveYear() => Assert.Equal(2022, R.UseBan.SurchargeExcludesFromYear);
}
