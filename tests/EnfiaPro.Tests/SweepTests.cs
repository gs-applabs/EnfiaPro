using EnfiaPro.Models;
using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

/// Έλεγχος ανθεκτικότητας (bugs): σάρωση ημερομηνιών/ποσών σε όλα τα καθεστώτα – ο φόρος δεν πρέπει να είναι αρνητικός, να υπερβαίνει την αξία ή να είναι μη πεπερασμένος·
/// οι μόνες αποδεκτές εξαιρέσεις είναι οι σκόπιμες InvalidOperationException για ημερομηνίες χωρίς καθεστώς.
public class SweepTests
{
    static readonly Rules R = T.Rules();
    static IEnumerable<DateTime> Dates() { for (var d = new DateTime(1949, 1, 1); d < new DateTime(2028, 1, 1); d = d.AddDays(37)) yield return d; foreach (var s in new[] { "1984-09-06", "1984-09-07", "1988-08-21", "1988-08-22", "1990-03-22", "1990-03-23", "1991-12-31", "1992-01-01", "1992-06-29", "1992-06-30", "1995-10-01", "1995-10-02", "1995-11-08", "1995-11-09", "1997-12-31", "1998-01-01", "2001-03-09", "2001-03-10", "2001-10-18", "2001-10-19", "2002-12-31", "2003-01-01", "2010-04-22", "2010-04-23", "2025-07-17", "2025-07-18" }) yield return DateTime.Parse(s); }

    [Fact] public void Inheritance_AllDates_AllRelations_TaxWithinBounds()
    {
        var calc = new InheritanceCalculator(R); int calculated = 0, refused = 0;
        foreach (var d in Dates()) foreach (var rel in Kinship.Labels.Keys.Where(k => k != ""))
            foreach (var amount in new[] { 0m, 1000m, 50000m, 300000m, 5000000m })
            {
                try
                {
                    var h = new Heir { Name = "Χ", Relation = rel, SharePct = 100, MinorAge = 12, Disabled67 = amount == 300000m };
                    var r = calc.Calculate(d, Array.Empty<PropertyItem>(), 0m, amount, 0m, new[] { h });
                    foreach (var x in r.Heirs) { Assert.True(x.Tax >= 0m, $"{d:d} {rel} {amount}: αρνητικός φόρος"); Assert.True(x.Tax <= amount + 0.01m, $"{d:d} {rel} {amount}: φόρος {x.Tax} > αξία"); }
                    calculated++;
                }
                catch (InvalidOperationException) { refused++; Assert.True(d < new DateTime(1984, 9, 7), $"{d:d}: άρνηση υπολογισμού σε υποστηριζόμενη ημερομηνία ({rel})"); }
            }
        Assert.True(calculated > 1000 && refused > 0);
    }

    [Fact] public void Inheritance_TaxIsMonotonicInAmount()
    {
        var calc = new InheritanceCalculator(R);
        foreach (var d in Dates().Where(x => x >= new DateTime(1984, 9, 7))) foreach (var rel in new[] { "spouse", "child", "child_minor", "parent", "grandchild", "sibling", "collateral3", "step", "other" })
        {
            decimal prev = -1m;
            foreach (var amount in new[] { 0m, 5000m, 20000m, 60000m, 150000m, 400000m, 1000000m, 4000000m })
            {
                var h = new Heir { Name = "Χ", Relation = rel, SharePct = 100, MinorAge = 12 };
                decimal tax; try { tax = calc.Calculate(d, Array.Empty<PropertyItem>(), 0m, amount, 0m, new[] { h }).TotalTax; } catch (InvalidOperationException) { break; }
                Assert.True(tax >= prev - 0.01m, $"{d:d} {rel}: φόρος μειώθηκε από {prev} σε {tax} για {amount}");
                prev = tax;
            }
        }
    }

    [Fact] public void Donation_AllDates_TaxWithinBounds()
    {
        var calc = new DonationCalculator(R);
        foreach (var d in Dates()) foreach (var cat in new[] { "A", "B", "C" }) foreach (var asset in new[] { DonationAsset.RealEstate, DonationAsset.MoneyViaBank }) foreach (var parental in new[] { false, true })
            foreach (var amount in new[] { 1000m, 80000m, 900000m, 5000000m })
            {
                try
                {
                    var r = calc.Calculate(d, cat, asset, amount, 0m, null, parental, false, cat == "A" ? "child" : cat == "B" ? "sibling" : "other");
                    Assert.True(r.Tax >= 0m && r.Tax <= amount + 0.01m, $"{d:d} {cat} {asset} {parental} {amount}: φόρος {r.Tax}");
                }
                catch (InvalidOperationException) { Assert.True(d < new DateTime(1984, 9, 7), $"{d:d}: άρνηση δωρεάς σε υποστηριζόμενη ημερομηνία"); }
            }
    }

    [Fact] public void Transaction_AllDates_NoNegatives()
    {
        var calc = new TransactionTaxService(R);
        foreach (var d in Dates()) foreach (var fire in new[] { false, true }) foreach (var price in new[] { 1000m, 100000m, 700000m })
        {
            try
            {
                var x = calc.Calculate(TxKind.Sale, price, price / 2, "", null, false, d, fire);
                Assert.True(x.Fma >= 0m && x.Municipal >= 0m && x.Total >= x.Fma, $"{d:d} {price}");
                Assert.True(x.Fma <= price * 0.2m, $"{d:d}: ΦΜΑ {x.Fma} υπερβολικός για {price}");
            }
            catch (InvalidOperationException) { Assert.True(d < new DateTime(1950, 10, 29), $"{d:d}: άρνηση ΦΜΑ σε υποστηριζόμενη ημερομηνία"); }
        }
    }

    [Fact] public void FirstHome_AllDates_CapPositiveOrRefusedBefore1990()
    {
        var calc = new TransactionTaxService(R);
        foreach (var d in Dates())
            foreach (var status in new[] { FamilyStatus.Single, FamilyStatus.Married }) foreach (var kids in new[] { 0, 2, 4 }) foreach (var plot in new[] { false, true })
            {
                try { var f = calc.FirstHome(new FirstHomeInput(status, kids, false, plot), 1m, d); Assert.True(f.Cap >= 0m, $"{d:d}"); }
                catch (InvalidOperationException) { Assert.True(d < new DateTime(1990, 3, 23), $"{d:d}: άρνηση πρώτης κατοικίας σε υποστηριζόμενη ημερομηνία"); }
            }
    }

    [Fact] public void Enfia_AllYears_AllExemptionPrograms_NoCrash()
    {
        var calc = new EnfiaCalculator(R);
        var ids = new List<string> { "" }; ids.AddRange(R.EnfiaExemptions.Select(e => e.Id));
        for (int y = 2012; y <= 2030; y++) foreach (var id in ids) foreach (var her in new[] { "", "monument100", "preserved1940" })
        {
            var props = new[] { new PropertyItem { Kind = PropKind.Building, Description = "Α", Area = 120, ZonePrice = 1500, BuildYear = 1930, Floor = FloorKind.Ground1, Frontage = Frontage.One, ObjectiveValue = 450000, OwnershipPct = 100, ExemptionProgram = id, DisasterYear = 2024, Heritage = her },
                                new PropertyItem { Kind = PropKind.Land, Description = "Β", Area = 400, UnitValue = 300, ObjectiveValue = 120000, OwnershipPct = 50 } };
            if (y < R.EnfiaValidFromYear)
            {
                Assert.Throws<InvalidOperationException>(() => calc.Calculate(props, y));
                continue;
            }
            var r = calc.Calculate(props, y);
            Assert.True(r.Final >= 0m && r.MainTax >= 0m && r.AdditionalTax >= 0m, $"{y} {id} {her}");
        }
    }
}

/// Συνέπεια των περιόδων στο rules.json: χωρίς κενά ή επικαλύψεις (ένα κενό σημαίνει ότι μια ημερομηνία θα χάσει νόμο, μια επικάλυψη ότι εφαρμόζεται ο λάθος).
public class RuleContinuityTests
{
    static readonly Rules R = T.Rules();
    static DateTime D(string s) => DateTime.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    static void Contiguous(string what, IEnumerable<(string From, string To)> ps)
    {
        var l = ps.OrderBy(p => D(p.From)).ToList();
        for (int i = 1; i < l.Count; i++) Assert.True(D(l[i].From) == D(l[i - 1].To).AddDays(1), $"{what}: κενό/επικάλυψη {l[i - 1].From}→{l[i - 1].To} και {l[i].From}→{l[i].To}");
        foreach (var p in l) Assert.True(D(p.From) <= D(p.To), $"{what}: αντίστροφη περίοδος {p.From}→{p.To}");
    }
    [Fact] public void InheritanceRegimes_Contiguous() => Contiguous("κληρονομιά", R.InheritanceTax.Regimes.Select(g => (g.From, g.To)));
    [Fact] public void DonationEras_Contiguous() => Contiguous("δωρεές", R.Donation.Eras.Select(g => (g.From, g.To)));
    [Fact] public void TransactionRateEras_Contiguous() => Contiguous("ΦΜΑ συντελεστές", R.TransactionTax.RateEras.Select(g => (g.From, g.To)));
    [Fact] public void TransactionFirstHomeEras_Contiguous() => Contiguous("ΦΜΑ πρώτη κατοικία", R.TransactionTax.FirstHome.Eras.Select(g => (g.From, g.To)));
    [Fact] public void RegimeFirstHomeEras_StartWithinRegime_AndOrdered()
    {
        foreach (var g in R.InheritanceTax.Regimes.Where(x => x.FirstHomeEras.Count > 0))
        {
            var froms = g.FirstHomeEras.Select(e => D(e.From)).ToList();
            Assert.Equal(froms.OrderBy(x => x), froms);
            Assert.True(froms.All(f => f >= D(g.From) && f <= D(g.To)), g.Id);
        }
    }
    [Fact] public void EveryRegimeAndEra_HasLawOrNote() { foreach (var g in R.InheritanceTax.Regimes) Assert.False(string.IsNullOrWhiteSpace(g.Note + g.Law), g.Id); foreach (var e in R.Donation.Eras) Assert.False(string.IsNullOrWhiteSpace(e.Note), e.Id); }
    [Fact] public void ScaleBrackets_StrictlyIncreasing_RatesNonDecreasing()
    {
        foreach (var g in R.InheritanceTax.Regimes) foreach (var (cat, sc) in g.Scales)
        {
            for (int i = 1; i < sc.Count; i++) { Assert.True(sc[i].UpTo > sc[i - 1].UpTo, $"{g.Id}/{cat}: ανοδικά όρια"); Assert.True(sc[i].RatePct >= sc[i - 1].RatePct, $"{g.Id}/{cat}: φθίνων συντελεστής"); }
            Assert.True(sc.Last().UpTo >= 1e12, $"{g.Id}/{cat}: το τελευταίο κλιμάκιο πρέπει να είναι ανοιχτό");
        }
    }
    [Fact] public void EnfiaExemptions_YearsSortedAndPlausible() { foreach (var e in R.EnfiaExemptions.Where(x => !x.Dynamic)) { Assert.All(e.Years.Concat(e.UnverifiedYears), y => Assert.InRange(y, 2013, 2035)); Assert.False(e.Years.Intersect(e.UnverifiedYears).Any(), e.Id); } }
}
