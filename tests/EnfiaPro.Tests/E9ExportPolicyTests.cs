using EnfiaPro.Models;
using EnfiaPro.Services;

namespace EnfiaPro.Tests;

public class E9ExportPolicyTests
{
    [Fact]
    public void MissingHistoricalFormRequiresExplicitWarning()
    {
        var rules = new Rules();
        Assert.Contains("Δεν υπάρχει τεκμηριωμένο υπόδειγμα", E9ExportPolicy.Warning(rules, Array.Empty<PropertyItem>(), 1999)!);
    }

    [Fact]
    public void VerifiedCurrentLayoutDoesNotWarnButLegacyCodesDo()
    {
        var rules = new Rules { E9Forms = new() { new E9Form { FromYear = 2023, ToYear = 2026, Implemented = true }, new E9Form { FromYear = 2014, ToYear = 2022, Implemented = false } } };
        Assert.Null(E9ExportPolicy.Warning(rules, Array.Empty<PropertyItem>(), 2026));
        var legacy = E9ExportPolicy.Warning(rules, new[] { new PropertyItem { SpecialConditionCode = "89" } }, 2022);
        Assert.Contains("89", legacy!);
        Assert.Contains("όχι πιστοποιημένο ιστορικό έντυπο", legacy!);
    }

    [Fact]
    public void SnapshotHeaderDoesNotInheritWorkingDeclarationMetadata()
    {
        var snapshot = new E9Declaration { Year = 2019, Kind = "Τροποποιητική", Number = "123", Name = "Ιωάννης", Notes = "Ιστορική σημείωση" };
        var h = E9ExportPolicy.SnapshotHeader(snapshot);
        Assert.Equal("2019", h.Year);
        Assert.Equal("123", h.DeclarationNumber);
        Assert.Equal("Ιστορική σημείωση", h.Notes);
        Assert.Empty(h.Doy); Assert.Empty(h.RepAfm); Assert.Empty(h.LegalType);
    }
}
