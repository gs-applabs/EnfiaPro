using EnfiaPro.Models;
namespace EnfiaPro.Services;

/// Στοιχεία για τον υπολογισμό προστίμων και τόκων Ε9/ΕΝΦΙΑ.
public class PenaltyInput
{
    public int ChangeYear { get; set; }                 // έτος της μεταβολής (η προθεσμία είναι 31/1 του επόμενου έτους)
    public DateTime? SubmittedOn { get; set; }          // ημερομηνία υποβολής του Ε9 (null = δεν έχει υποβληθεί)
    public DateTime Today { get; set; } = DateTime.Today;
    public bool Inaccurate { get; set; }                // το Ε9 είναι ανακριβές
    public decimal TaxPerDeclaration { get; set; }      // φόρος που προκύπτει με βάση το Ε9 όπως υποβλήθηκε
    public decimal TaxDifference { get; set; }          // διαφορά φόρου από διορθωτικό προσδιορισμό (> 0)
    public int YearsWithSameChanges { get; set; } = 1;  // έτη με τις ίδιες μεταβολές (ένα μόνο πρόστιμο)
    public DateTime? EnfiaIssuedOn { get; set; }        // πρώτη ηλεκτρονική έκδοση πράξεων ΕΝΦΙΑ του έτους (αφετηρία τόκων)
    public DateTime? PaidOn { get; set; }               // ημερομηνία καταβολής (null = ανεξόφλητο μέχρι σήμερα)
    public decimal UnpaidTax { get; set; }              // φόρος που καταβλήθηκε εκπρόθεσμα / παραμένει ανεξόφλητος
}
public record PenaltyResult(DateTime Deadline, bool Late, decimal E9Fine, decimal DifferenceFine, decimal Interest, int MonthsLate, List<string> Lines, decimal DigitalFee = 0m)
{
    public decimal Total => E9Fine + DifferenceFine + Interest + DigitalFee;
}

/// Έλεγχος πληρότητας Ε9 και υπολογισμός προστίμων/τόκων με βάση τον ΚΦΔ (ν.5104/2024) και τον ΚΦΠ (ν.5219/2025).
public class E9AuditService
{
    readonly Rules R;
    public E9AuditService(Rules r) { R = r; }

    /// Έγκυρος ΑΦΜ (9 ψηφία, έλεγχος mod 11).
    public static bool ValidAfm(string? afm)
    {
        if (afm is not { Length: 9 } || !afm.All(char.IsDigit) || afm == "000000000") return false;
        int sum = 0; for (int i = 0; i < 8; i++) sum += (afm[i] - '0') << (8 - i);
        return sum % 11 % 10 == afm[8] - '0';
    }

    /// Πλήθος μηνών (ο κλασματικός μήνας λογίζεται ως ακέραιος) για την περίοδο [start, end] συμπεριλαμβανομένων των άκρων.
    public static int MonthsOrFraction(DateTime start, DateTime end)
    {
        var endEx = end.Date.AddDays(1); int m = 0;
        while (start.AddMonths(m + 1) <= endEx) m++;
        return Math.Max(1, start.AddMonths(m) < endEx ? m + 1 : m);
    }

    public DateTime Deadline(int changeYear) => new(changeYear + 1, R.Penalties.E9DeadlineMonth, R.Penalties.E9DeadlineDay);

    public PenaltyResult Penalties(PenaltyInput i)
    {
        var P = R.Penalties; var lines = new List<string>();
        var deadline = Deadline(i.ChangeYear);
        bool late = i.SubmittedOn == null ? i.Today > deadline : i.SubmittedOn.Value.Date > deadline;
        decimal e9Fine = 0m, diffFine = 0m, interest = 0m; int months = 0;
        lines.Add($"Προθεσμία Ε9 για μεταβολές {i.ChangeYear}: {deadline:dd/MM/yyyy} (ΚΦΠ άρθρο 2 παρ.8).");

        if (late)
        {
            e9Fine = Money.D(P.LateE9FineEur);
            lines.Add(i.SubmittedOn == null
                ? $"Δεν έχει υποβληθεί Ε9 και η προθεσμία έληξε → πρόστιμο {e9Fine:N2} € (ΚΦΔ άρθρο 53 παρ.1δ)."
                : $"Εκπρόθεσμη υποβολή ({i.SubmittedOn:dd/MM/yyyy}) → πρόστιμο {e9Fine:N2} € (ΚΦΔ άρθρο 53 παρ.1δ).");
            if (i.YearsWithSameChanges > 1) lines.Add($"Για {i.YearsWithSameChanges} έτη με τις ίδιες μεταβολές επιβάλλεται ΕΝΑ μόνο πρόστιμο.");
            lines.Add("Η πράξη επιβολής προστίμου (ΑΑΔΕ Α.1168/2024) πληρώνεται εφάπαξ εντός 30 ημερών από την κοινοποίηση· ενδικοφανής προσφυγή (άρθρο 72 ΚΦΔ) εντός 30 ημερών.");
            lines.Add($"Αφετηρία προστίμων:{deadline.AddDays(1):dd/MM/yyyy} (ΚΦΔ άρθρο 61). Δεν επιβάλλεται πρόστιμο στις πράξεις ΕΝΦΙΑ που συντίθενται μηχανογραφικά από την ΑΑΔΕ.");
        }
        else lines.Add("Η δήλωση είναι εμπρόθεσμη → δεν επιβάλλεται πρόστιμο εκπρόθεσμης υποβολής.");

        if (P.AmnestyNote != "" && i.ChangeYear <= P.AmnestyToYear) lines.Add("ℹ " + P.AmnestyNote);

        if (i.Inaccurate)
        {
            // ΚΦΔ άρθρο 54 παρ.4: 100 € για ανακριβές Ε9 (αντί του προστίμου εκπρόθεσμης αν συντρέχουν και τα δύο, επιβάλλεται ένα πρόστιμο 100 € ανά δήλωση)
            if (e9Fine == 0m) e9Fine = Money.D(P.InaccurateE9FineEur);
            lines.Add($"Ανακριβής δήλωση: πρόστιμο {Money.D(P.InaccurateE9FineEur):N2} € (ΚΦΔ άρθρο 54 παρ.4)" + (late ? " – δεν προστίθεται δεύτερο πρόστιμο 100 € για την ίδια δήλωση· ελέγξτε τη συρροή παραβάσεων (άρθρο 66)." : "."));
            if (i.TaxDifference > 0 && i.TaxPerDeclaration > 0)
            {
                decimal ratio = i.TaxDifference / i.TaxPerDeclaration * 100m;
                var step = P.InaccurateScale.FirstOrDefault(s => ratio > Money.D(s.MinPct) && ratio <= Money.D(s.MaxPct))
                           ?? (ratio == Money.D(P.InaccurateScale.FirstOrDefault()?.MinPct ?? 5) ? P.InaccurateScale.FirstOrDefault() : null);
                if (step != null)
                {
                    diffFine = Money.R(i.TaxDifference * Money.D(step.FinePct) / 100m);
                    lines.Add($"Διαφορά φόρου {i.TaxDifference:N2} € = {ratio:N1}% του φόρου της δήλωσης → πρόστιμο {step.FinePct}% = {diffFine:N2} € (ΚΦΔ άρθρο 54 παρ.1).");
                }
                else lines.Add($"Διαφορά φόρου {ratio:N1}% του φόρου της δήλωσης (<5%) → δεν επιβάλλεται ποσοστιαίο πρόστιμο.");
            }
        }

        if (i.UnpaidTax > 0)
        {
            var start = (i.EnfiaIssuedOn ?? deadline).Date.AddDays(1);
            var end = (i.PaidOn ?? i.Today).Date;
            if (end >= start)
            {
                months = MonthsOrFraction(start, end);
                interest = Money.R(i.UnpaidTax * Money.D(P.LateInterestPerMonthPct) / 100m * months);
                lines.Add($"Τόκοι εκπρόθεσμης καταβολής: {i.UnpaidTax:N2} € × {P.LateInterestPerMonthPct}% × {months} μήνες (από {start:dd/MM/yyyy} έως {end:dd/MM/yyyy}) = {interest:N2} € (ΚΦΔ άρθρο 52).");
                if (P.InterestVerify) lines.Add("⚠ Το ύψος 0,73%/μήνα δεν ορίζεται στο κείμενο του άρθρου 52 αλλά στην ισχύουσα απόφαση· ο υπολογισμός «ανά μήνα ή κλάσμα» είναι εκτίμηση – επαληθεύστε.");
            }
        }
        decimal digital = Money.R((e9Fine + diffFine) * Money.D(P.DigitalFeePct) / 100m);
        if (digital > 0) lines.Add($"Ψηφιακό τέλος συναλλαγής {P.DigitalFeePct}% επί των προστίμων: {digital:N2} € (άρθρο 26 ν.5177/2025, όπως αναγράφεται στις πράξεις ΑΑΔΕ Α.1167/2025).");
        return new PenaltyResult(deadline, late, e9Fine, diffFine, interest, months, lines, digital);
    }

    /// Έλεγχος πληρότητας/συνέπειας των στοιχείων Ε9 ενός ακινήτου.
    public List<string> Completeness(PropertyItem p, int taxYear)
    {
        var w = new List<string>(); string n = string.IsNullOrWhiteSpace(p.Description) ? "(χωρίς περιγραφή)" : p.Description;
        if (string.IsNullOrWhiteSpace(p.Atak) && string.IsNullOrWhiteSpace(p.Street)) w.Add($"{n}: λείπει ο ΑΤΑΚ και η διεύθυνση (στήλες 1, 5).");
        if (p.Kind != PropKind.Field && string.IsNullOrWhiteSpace(p.Unit)) w.Add($"{n}: λείπει ο νομός (στήλη 3).");
        if (string.IsNullOrWhiteSpace(p.Municipality)) w.Add($"{n}: λείπει ο δήμος/κοινότητα (στήλη 4).");
        if (p.Area <= 0) w.Add($"{n}: μηδενική επιφάνεια.");
        if (p.OwnershipPct is <= 0 or > 100) w.Add($"{n}: το ποσοστό συνιδιοκτησίας πρέπει να είναι 0–100%.");
        if (p.Kind == PropKind.Building)
        {
            if (p.BuildYear < 1800 || p.BuildYear > taxYear) w.Add($"{n}: μη εύλογο έτος κατασκευής ({p.BuildYear}).");
            if (p.ZonePrice <= 0) w.Add($"{n}: λείπει η τιμή ζώνης (απαραίτητη για τον ΕΝΦΙΑ).");
            var cat = E9Excel.EffectiveCategory(p);
            if (cat is "4" or "41" or "42" or "43" or "44" or "45" or "46" or "47") w.Add($"{n}: η κατηγορία ακινήτου ({cat}) αντιστοιχεί σε οικόπεδο ενώ το είδος είναι κτίσμα.");
        }
        if (p.Kind != PropKind.Field && p.ObjectiveValue <= 0 && p.CommercialValue <= 0) w.Add($"{n}: λείπει η αντικειμενική αξία (καθορίζει την έκπτωση/προσαύξηση και τον πρόσθετο φόρο ΕΝΦΙΑ).");
        if (p.Kind == PropKind.Building && p.AuxArea > 0 && p.Area > 0 && p.AuxArea > p.Area * 1.5) w.Add($"{n}: οι βοηθητικοί χώροι ({p.AuxArea:N0} τ.μ.) είναι πολύ μεγαλύτεροι από τους κύριους ({p.Area:N0} τ.μ.) – ελέγξτε τη διάκριση κύριων/βοηθητικών χώρων.");
        if (p.Kind == PropKind.Building && p.Area > 0 && p.Area < 10 && E9Excel.EffectiveCategory(p) is "1" or "2") w.Add($"{n}: πολύ μικρή επιφάνεια κύριων χώρων ({p.Area:N1} τ.μ.) – αποθήκες/θέσεις στάθμευσης δηλώνονται ως βοηθητικοί χώροι, όχι ως κύριοι.");
        if (p.Kind == PropKind.Land && string.IsNullOrWhiteSpace(p.Kaek) && string.IsNullOrWhiteSpace(p.Atak)) w.Add($"{n}: για οικόπεδο συμπληρώστε ΑΤΑΚ ή ΚΑΕΚ.");
        if (p.Kind == PropKind.Land && p.UnitValue <= 0) w.Add($"{n}: λείπει η μοναδιαία αξία οικοπέδου (€/τ.μ.).");
        if (p.Kind == PropKind.Field) w.Add($"{n}: τα γήπεδα (Πίνακας 2) εξάγονται στο Ε9 αλλά ο ΕΝΦΙΑ γηπέδων ΔΕΝ υπολογίζεται από την εφαρμογή.");
        if (E9Excel.EffectiveRight(p) == "2" && (string.IsNullOrWhiteSpace(p.UsufructAfm) || string.IsNullOrWhiteSpace(p.UsufructYear)))
            w.Add($"{n}: για ψιλή κυριότητα απαιτείται ΑΦΜ και έτος γέννησης του επικαρπωτή (στήλες 17/21, 34/35).");
        if (!string.IsNullOrWhiteSpace(p.UsufructAfm) && !ValidAfm(p.UsufructAfm)) w.Add($"{n}: μη έγκυρος ΑΦΜ επικαρπωτή.");
        if (p.Kind == PropKind.Building && E9Excel.EffectiveCategory(p) == "3" && E9Excel.EffectiveFloor(p) == "0" && p.FrontLength <= 0)
            w.Add($"{n}: για ισόγεια επαγγελματική στέγη συμπληρώνεται το μήκος πρόσοψης (στήλη 29).");
        if (p.Kind != PropKind.Field && taxYear > R.ObjectiveValues.ValidUntilYear && (p.ZonePrice > 0 || p.ObjectiveValue > 0)) w.Add($"{n}: οι τιμές ζώνης/αντικειμενικές αξίες που έχουν καταχωριστεί ίσχυαν έως το {R.ObjectiveValues.ValidUntilYear}· για το {taxYear} ελέγξτε αν εκδόθηκαν νέες.");
        if (!string.IsNullOrWhiteSpace(p.Atak) && !(p.Atak.Trim().Length == 11 && p.Atak.Trim().All(char.IsDigit))) w.Add($"{n}: ο ΑΤΑΚ πρέπει να έχει 11 ψηφία (τώρα «{p.Atak.Trim()}»).");
        if (!string.IsNullOrEmpty(p.ExemptionProgram)) { var (ok, note) = new EnfiaCalculator(R).ProgramExemption(p, taxYear); if (!ok && note != null) w.Add($"{n}: {note}"); }
        if (p.Heritage == "preserved1940" && p.Kind == PropKind.Building && p.BuildYear >= 1940) w.Add($"{n}: η απαλλαγή διατηρητέου/μνημείου προϋποθέτει κτίριο προγενέστερο της 1.1.1940 (έτος κατασκευής {p.BuildYear}).");
        if (p.Heritage == "monument100" && p.Kind == PropKind.Building && p.BuildYear > taxYear - 100) w.Add($"{n}: για ιστορικό διατηρητέο μνημείο απαιτείται κτίριο παλαιότερο των 100 ετών (έτος κατασκευής {p.BuildYear}, φορολογικό έτος {taxYear}).");
        if (p.Heritage != "" && p.Kind == PropKind.Field) w.Add($"{n}: τα γήπεδα δεν αφορούν τη ρύθμιση διατηρητέων.");
        if (p.IsMainResidence && p.Kind != PropKind.Building) w.Add($"{n}: κύρια κατοικία μπορεί να είναι μόνο κτίσμα.");
        return w;
    }

    /// Για Ε9 ετών ≤2022 (πριν την Α.1035/2023): κωδικοί που προστέθηκαν από το 2023 και ΔΕΝ υπάρχουν στο παλαιότερο έντυπο.
    public List<string> LegacyFormWarnings(IEnumerable<PropertyItem> props, int formYear)
    {
        var w = new List<string>(); if (formYear > 2022) return w;
        foreach (var p in props)
        {
            string n = string.IsNullOrWhiteSpace(p.Description) ? "(χωρίς περιγραφή)" : p.Description;
            if (p.SpecialConditionCode == "89") w.Add($"{n}: ο κωδικός 89 (μελλοντικό/μη αποπερατωμένο κτίσμα από κατασκευαστή, στήλη 10) προστέθηκε από το 2023· δεν υπάρχει στο έντυπο {formYear}.");
            if (p.Kind == PropKind.Building && p.SpecialCategoryCode == "8") w.Add($"{n}: ο κωδικός 8 «Κενό κτίσμα» (στήλη 32) προστέθηκε από το 2023.");
            if (p.Kind == PropKind.Land && p.SpecialCategoryCode == "9") w.Add($"{n}: ο κωδικός 9 για οικόπεδα (στήλη 32) προστέθηκε από το 2023.");
            if (p.Kind == PropKind.Field && p.FieldSpecialCategory == "5") w.Add($"{n}: ο κωδικός 5 της ειδικής κατηγορίας (Πίνακας 2) προστέθηκε από το 2023.");
            if (!string.IsNullOrWhiteSpace(p.UsufructAfm)) w.Add($"{n}: ο ΑΦΜ επικαρπωτή έγινε υποχρεωτικός για ψιλή κυριότητα από 23.3.2023· στο έντυπο {formYear} δεν ζητείται.");
        }
        return w;
    }

    /// Έλεγχοι σε επίπεδο φακέλου: ίδιος ΑΤΑΚ δύο φορές, περισσότερες από μία κύριες κατοικίες.
    public List<string> FolderChecks(IEnumerable<PropertyItem> props)
    {
        var l = props.ToList(); var w = new List<string>();
        foreach (var g in l.Where(x => !string.IsNullOrWhiteSpace(x.Atak)).GroupBy(x => x.Atak.Trim()).Where(g => g.Count() > 1))
            w.Add($"Ο ΑΤΑΚ {g.Key} εμφανίζεται {g.Count()} φορές ({string.Join(", ", g.Select(x => x.Description))}) – ελέγξτε για διπλή καταχώριση.");
        int mains = l.Count(x => x.IsMainResidence);
        if (mains > 1) w.Add($"Δηλώνονται {mains} κύριες κατοικίες· συνήθως υπάρχει μία.");
        return w;
    }
}

/// <summary>One historical-form disclosure for both live and archived E9 exports.</summary>
public static class E9ExportPolicy
{
    public static string? Warning(Rules rules, IEnumerable<PropertyItem> properties, int year)
    {
        var form = rules.E9Forms.FirstOrDefault(x => year >= x.FromYear && year <= x.ToYear);
        var warnings = new E9AuditService(rules).LegacyFormWarnings(properties, year);
        if (form?.Implemented == true && warnings.Count == 0) return null;
        var note = form == null ? "Δεν υπάρχει τεκμηριωμένο υπόδειγμα για αυτό το έτος." : form.Note;
        var extra = warnings.Count == 0 ? "" : Environment.NewLine + "• " + string.Join(Environment.NewLine + "• ", warnings.Take(8)) +
            (warnings.Count > 8 ? Environment.NewLine + $"… και {warnings.Count - 8} επιπλέον προειδοποιήσεις." : "");
        return $"Έτος Ε9 {year}: {note}{extra}{Environment.NewLine}{Environment.NewLine}Η εξαγωγή χρησιμοποιεί τη διαθέσιμη διάταξη Α.1035/2023, όχι πιστοποιημένο ιστορικό έντυπο ή αρχείο υποβολής. Συνέχεια;";
    }

    // Only metadata actually stored in the snapshot; do not borrow representative,
    // tax office or legal details from the current working declaration.
    public static E9Header SnapshotHeader(E9Declaration d) => new()
    {
        Year = d.Year.ToString(System.Globalization.CultureInfo.InvariantCulture),
        Kind = d.Kind, DeclarationNumber = d.Number,
        Name = d.Name, Patronymic = d.Patronymic, Notes = d.Notes
    };
}
