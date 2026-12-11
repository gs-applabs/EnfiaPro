using EnfiaPro.Models;
using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;
public class E9AnnualComparisonTests
{
    static E9Declaration D(int year, params PropertyItem[] rows) => new() { Year=year, Afm="123456789", Properties=rows.ToList() };
    static PropertyItem P(string id, double area=100) => new() { Atak=id, Kind=PropKind.Field, Area=area, FieldAreaType="10" };
    [Fact] public void ReportsRealFieldChangesAndUnmatchedRowsWithoutMutation()
    {
        var old=P("A"); var next=P("A"); next.FieldIrrigated=true; next.ChangeCode="2";
        var same=P("B"); var sameNext=P("B"); sameNext.ChangeCode="3";
        string result=E9Tools.AnnualComparison(D(2025,old,same,P("C")),D(2026,next,sameNext,P("D")));
        Assert.Contains("Προσθήκες: 1 | Απουσίες: 1 | Μεταβολές: 1 | Ίδια: 1",result);
        Assert.Contains("ΑΡΔΕΥΟΜΕΝΗ",result); Assert.Equal("2",next.ChangeCode); Assert.False(old.FieldIrrigated);
    }
    [Fact] public void AmbiguousAndMissingIdentifiersAreNotSilentlyMatched()
    {
        var result=E9Tools.AnnualComparison(D(2025,P("A"),P("A"),P("")),D(2026,P("A"),P("")));
        Assert.Contains("Μεταβολές: 0 | Ίδια: 0 | Γραμμές προς έλεγχο: 5",result);
    }
    [Fact] public void RefusesDifferentTaxpayerAndReverseChronology()
    {
        var a=D(2025);var b=D(2026);b.Afm="987654321";
        Assert.Throws<ArgumentException>(()=>E9Tools.AnnualComparison(a,b));
        Assert.Throws<ArgumentException>(()=>E9Tools.AnnualComparison(b,a));
    }
}
