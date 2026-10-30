namespace EnfiaPro.Services;

public record Instalment(int No, DateTime Due, decimal Amount);

/// Δόσεις ΕΝΦΙΑ (άρθρο 15 ΚΦΠ): έως 12 ισόποσες μηνιαίες δόσεις ≥10 €, η πρώτη στο τέλος του μήνα έκδοσης (αν η πράξη εκδοθεί έως 15 του μήνα, αλλιώς του επόμενου),
/// η τελευταία στην τελευταία εργάσιμη του Φεβρουαρίου του επόμενου έτους. Φόρος έως 1 € δεν είναι απαιτητός.
public static class EnfiaInstalments
{
    public static DateTime LastBusinessDay(int year, int month)
    {
        var d = new DateTime(year, month, DateTime.DaysInMonth(year, month));
        while (d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) d = d.AddDays(-1);
        return d;   // οι αργίες δεν λαμβάνονται υπόψη
    }

    public static List<Instalment> Schedule(decimal tax, DateTime issue, int maxCount = 12, decimal minAmount = 10m, decimal negligible = 1m)
    {
        var res = new List<Instalment>();
        if (tax <= negligible) return res;
        var first = issue.Day <= 15 ? new DateTime(issue.Year, issue.Month, 1) : new DateTime(issue.Year, issue.Month, 1).AddMonths(1);
        var last = new DateTime(issue.Year + 1, 2, 1);
        if (first > last) last = first;
        int months = (last.Year - first.Year) * 12 + last.Month - first.Month + 1;
        int n = Math.Max(1, Math.Min(maxCount, months));
        while (n > 1 && Money.R(tax / n) < minAmount) n--;
        decimal each = Money.R(tax / n), acc = 0m;
        for (int i = 0; i < n; i++)
        {
            var m = first.AddMonths(i);
            decimal amt = i == n - 1 ? tax - acc : each; acc += amt;   // η τελευταία δόση απορροφά τη στρογγυλοποίηση
            res.Add(new Instalment(i + 1, LastBusinessDay(m.Year, m.Month), amt));
        }
        return res;
    }
}
