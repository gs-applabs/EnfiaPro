using System.Net;
using System.Text;
using EnfiaPro.Models;
namespace EnfiaPro.Services;

/// Αναφορά πελάτη σε HTML (ανοίγει σε οποιονδήποτε browser, εκτυπώνεται ή αποθηκεύεται ως PDF): ακίνητα, ΕΝΦΙΑ έτους με ανάλυση βημάτων, σύγκριση ετών, προειδοποιήσεις.
public static class ReportService
{
    static string H(string? s) => WebUtility.HtmlEncode(s ?? "");

    public static string Build(Rules rules, IReadOnlyList<PropertyItem> props, string owner, string afm, int year, HouseholdInfo? household)
    {
        var calc = new EnfiaCalculator(rules); var r = calc.Calculate(props, year, household); var sb = new StringBuilder();
        sb.Append("<!doctype html><html lang=\"el\"><head><meta charset=\"utf-8\"><title>Αναφορά ΕΝΦΙΑ ").Append(year).Append("</title><style>")
          .Append("body{font:14px 'Segoe UI',Arial,sans-serif;color:#1b2430;margin:32px auto;max-width:980px;padding:0 16px}h1{font-size:24px;margin:0}h2{font-size:16px;margin:26px 0 8px;border-bottom:2px solid #1f6f8b;padding-bottom:4px;color:#16324a}")
          .Append("table{border-collapse:collapse;width:100%}th,td{border:1px solid #d5dce3;padding:5px 8px;text-align:left}th{background:#eef3f6}td.n,th.n{text-align:right}.muted{color:#4a5666}.warn{background:#fff7e0;border:1px solid #f0d58a;padding:6px 10px;margin:4px 0;border-radius:6px}")
          .Append(".big{font-size:22px;font-weight:600}@media print{body{margin:0}.noprint{display:none}}</style></head><body>");
        sb.Append("<h1>Αναφορά ΕΝΦΙΑ και ακίνητης περιουσίας</h1><p class=\"muted\">").Append(H(owner)).Append(string.IsNullOrWhiteSpace(afm) ? "" : " · ΑΦΜ " + H(afm))
          .Append(" · φορολογικό έτος ").Append(year).Append(" · εκδόθηκε ").Append(DateTime.Now.ToString("dd/MM/yyyy HH:mm")).Append(" · ΕΝΦΙΑ Pro v").Append(AppSettings.Version).Append(" · κανόνες ").Append(H(rules.Version)).Append("</p>");
        sb.Append("<p class=\"noprint muted\">Για PDF: Εκτύπωση (Ctrl+P) → «Αποθήκευση ως PDF».</p>");

        sb.Append("<h2>Ακίνητα</h2><table><tr><th>Περιγραφή</th><th>Είδος</th><th class=n>Εμβαδόν τ.μ.</th><th class=n>Τιμή ζώνης €/τ.μ.</th><th class=n>Έτος κατ.</th><th class=n>Ποσοστό %</th><th class=n>Αντικειμ. αξία €</th><th>ΑΤΑΚ / ΚΑΕΚ</th></tr>");
        foreach (var p in props)
            sb.Append("<tr><td>").Append(H(p.Description)).Append("</td><td>").Append(p.Kind switch { PropKind.Building => "Κτίσμα", PropKind.Land => "Οικόπεδο", _ => "Γήπεδο" }).Append("</td><td class=n>").Append(p.Area.ToString("N2"))
              .Append("</td><td class=n>").Append(p.Kind == PropKind.Land ? p.UnitValue.ToString("N2") : p.ZonePrice.ToString("N0")).Append("</td><td class=n>").Append(p.Kind == PropKind.Building ? p.BuildYear.ToString() : "")
              .Append("</td><td class=n>").Append(p.OwnershipPct.ToString("0.##")).Append("</td><td class=n>").Append(p.ObjectiveValue.ToString("N2")).Append("</td><td>").Append(H((p.Atak + " " + p.Kaek).Trim())).Append("</td></tr>");
        if (props.Count == 0) sb.Append("<tr><td colspan=8 class=muted>Δεν υπάρχουν ακίνητα.</td></tr>");
        sb.Append("</table>");

        sb.Append("<h2>ΕΝΦΙΑ ").Append(year).Append("</h2><p class=\"big\">").Append(r.Final.ToString("N2")).Append(" €</p><p class=\"muted\">Συνολική αξία ").Append(r.TotalValue.ToString("N0")).Append(" € · κύριος φόρος ")
          .Append(r.MainTax.ToString("N2")).Append(" € · πρόσθετος/συμπληρωματικός ").Append(r.AdditionalTax.ToString("N2")).Append(" € · έκπτωση ").Append(r.DiscountPct).Append("% · προσαύξηση ").Append(r.SurchargePct).Append("%</p>");
        if (r.Steps != null) { sb.Append("<table>"); foreach (var s in r.Steps) sb.Append("<tr><td>").Append(H(s)).Append("</td></tr>"); sb.Append("</table>"); }
        sb.Append("<h2>Ανά ακίνητο</h2><table><tr><th>Ακίνητο</th><th class=n>Αξία €</th><th class=n>Κύριος φόρος €</th><th class=n>Πρόσθετος €</th></tr>");
        foreach (var i in r.Items) sb.Append("<tr><td>").Append(H(i.Description)).Append("</td><td class=n>").Append(i.Value.ToString("N0")).Append("</td><td class=n>").Append(i.MainTax.ToString("N2")).Append("</td><td class=n>").Append(i.AdditionalTax.ToString("N2")).Append("</td></tr>");
        sb.Append("</table>");

        sb.Append("<h2>Σύγκριση ΕΝΦΙΑ ανά έτος (με τους διαθέσιμους κανόνες κάθε έτους, ίδια στοιχεία ακινήτων)</h2><p class=muted>Ενδεικτική αναδρομική σύγκριση· δεν είναι ιστορικό πραγματικών δηλώσεων ή εκκαθαριστικών.</p><table><tr><th>Έτος</th><th class=n>Συνολική αξία</th><th class=n>Κύριος</th><th class=n>Συμπλ./πρόσθετος</th><th class=n>Έκπτωση %</th><th class=n>Προσαύξηση %</th><th class=n>Τελικός</th></tr>");
        for (int y = 2014; y <= Math.Max(2026, year); y++)
        {
            try
            {
                var x = calc.Calculate(props, y, household);
                sb.Append("<tr><td>").Append(y).Append("</td><td class=n>").Append(x.TotalValue.ToString("N0")).Append("</td><td class=n>").Append(x.MainTax.ToString("N2")).Append("</td><td class=n>").Append(x.AdditionalTax.ToString("N2")).Append("</td><td class=n>").Append(x.DiscountPct).Append("</td><td class=n>").Append(x.SurchargePct).Append("</td><td class=n><b>").Append(x.Final.ToString("N2")).Append("</b></td></tr>");
                if (x.Warnings.Count > 0)
                {
                    sb.Append("<tr><td colspan=7 class=muted>Προειδοποιήσεις έτους ").Append(y).Append(": ");
                    sb.Append(H(string.Join(" · ", x.Warnings))).Append("</td></tr>");
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                sb.Append("<tr><td>").Append(y).Append("</td><td colspan=6 class=warn>Δεν υπολογίστηκε — ").Append(H(ex.Message)).Append("</td></tr>");
            }
        }
        sb.Append("</table>");

        if (r.Warnings.Count > 0) { sb.Append("<h2>Σημειώσεις και προειδοποιήσεις</h2>"); foreach (var w in r.Warnings) sb.Append("<div class=\"warn\">").Append(H(w)).Append("</div>"); }
        sb.Append("<p class=\"muted\" style=\"margin-top:28px\">Ενδεικτικός υπολογισμός για ενημέρωση· δεν αντικαθιστά το εκκαθαριστικό της ΑΑΔΕ ούτε τη συμβουλή φοροτεχνικού. Οι αντικειμενικές αξίες και οι τιμές ζώνης πρέπει να επιβεβαιώνονται από το πιστοποιητικό ΑΑΔΕ.</p></body></html>");
        return sb.ToString();
    }
}
