namespace EnfiaPro.Services;

public record UsufructValue(decimal Usufruct, decimal BareOwnership, decimal Fraction, string Note);

/// Αξία επικαρπίας / ψιλής κυριότητας ως ποσοστό της αξίας πλήρους κυριότητας (άρθρο 15 §4–5 ν.2961/2001).
/// Οι συντελεστές διαβάζονται από το rules.json (usufruct) και είναι ΠΡΟΣ ΕΠΑΛΗΘΕΥΣΗ.
public class UsufructService
{
    readonly UsufructRule U;
    public UsufructService(Rules r) { U = r.Usufruct; }

    /// Ισόβια επικαρπία: ανάλογα με την ηλικία του επικαρπωτή.
    public UsufructValue Life(decimal fullValue, int age)
    {
        if (U.LifeScale.Count == 0) throw new InvalidOperationException("Δεν υπάρχει πίνακας επικαρπίας στο rules.json.");
        if (age < 0) throw new ArgumentOutOfRangeException(nameof(age));
        var f = Money.D(U.LifeScale.OrderByDescending(x => x.OverAge).First(x => age > x.OverAge).Fraction);
        return Make(fullValue, f, $"Ισόβια επικαρπία, ηλικία {age}: {f:P0}");
    }

    /// Επικαρπία ορισμένου χρόνου: 1/20 ανά έτος διάρκειας, με ανώτατο όριο.
    public UsufructValue Term(decimal fullValue, int years)
    {
        if (years < 0) throw new ArgumentOutOfRangeException(nameof(years));
        var f = Math.Min(Money.D(U.TermMaxFraction), years * Money.D(U.TermFractionPerYear));
        return Make(fullValue, f, $"Επικαρπία {years} ετών: {f:P0}");
    }

    UsufructValue Make(decimal full, decimal f, string note)
    {
        var u = Money.R(full * f);
        return new UsufructValue(u, Money.R(full) - u, f, note + (U.Verify ? " ⚠ προς επαλήθευση" : ""));
    }
}
