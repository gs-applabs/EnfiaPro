using EnfiaPro.Models;
namespace EnfiaPro.Services;

/// Κοινή στρογγυλοποίηση ποσών: 2 δεκαδικά, «μακριά από το μηδέν» (όπως στα εκκαθαριστικά).
/// Στρογγυλοποιείται το αποτέλεσμα κάθε βήματος που εμφανίζεται ως ποσό (ανά ακίνητο, ανά φόρο, τελικό).
public static class Money
{
    public static decimal R(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);
    /// double → decimal με στρογγυλοποίηση σε 15 σημαντικά ψηφία. Στο .NET ≤10 το (decimal)double το έκανε μόνο του·
    /// στο .NET 11 μετατρέπει ακριβώς (π.χ. 0,1 → 0,1000000000000000055…), οπότε το κάνουμε ρητά για ίδια αποτελέσματα.
    public static decimal D(double v) => double.IsFinite(v)
        ? decimal.Parse(v.ToString("G15", System.Globalization.CultureInfo.InvariantCulture), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture)
        : (decimal)v;
}

public class EnfiaCalculator
{
    readonly Rules R;
    public EnfiaCalculator(Rules r) { R = r; }

    /// Κύριος φόρος γηπέδου (άρθρο 11 Ενότητα Β΄ παρ.2): Επιφάνεια × 0,001 × Σ.Θ. × Σ.Χ. × Σ.Αρ. × Σ.Απ. × Σ.Κ.
    public decimal FieldTax(PropertyItem p, List<string> notes)
    {
        if (p.HasMixedE9FieldAreas)
            throw new InvalidOperationException("Οι πολλαπλές κατηγορίες έκτασης Ε9 δεν υποστηρίζονται ακόμη στον υπολογισμό φόρου.");
        var f = R.FieldTax; decimal share = Money.D(p.OwnershipPct) / 100m;
        if (f.PositionCoef.Count == 0) { notes.Add("Δεν υπάρχουν συντελεστές γηπέδων στη βάση κανόνων."); return 0m; }
        double aba = p.FieldBaseValue;
        if (aba <= 0) { notes.Add("Γήπεδο: συμπληρώστε την «Ελάχιστη Αρχική Βασική Αξία (Α.Β.Α.)» της Δημοτικής Ενότητας (αποφάσεις ΥΠΕΘΟ)· λαμβάνεται ο χαμηλότερος συντελεστής θέσης."); aba = 0.1; }
        decimal st = Money.D((f.PositionCoef.FirstOrDefault(b => aba < b.UpTo) ?? f.PositionCoef.Last()).Rate);
        var use = p.FieldAreaType switch { "10" or "11" or "12" => FieldUse.Cultivation, "13" => FieldUse.Pasture, "14" => FieldUse.Forest, "15" => FieldUse.Mine, "16" => FieldUse.Outdoor, _ => p.FieldUsage };
        decimal sx = Money.D(f.UseCoef.TryGetValue(use.ToString(), out var u) ? u : 1.0);
        decimal sar = p.FieldIrrigated ? Money.D(f.IrrigationCoef) : 1m, sap = p.FieldExpropriated ? Money.D(f.ExpropriationCoef) : 1m;
        decimal area = Money.D(p.Area), perSqm = Money.D(f.BaseRatePerSqm) * st * sx * sar * sap, eff = area;
        if (p.HouseOnField == FieldHouse.WithHouse)
        { decimal capA = Money.D(f.HouseMaxAreaSqm); eff = Math.Min(area, capA) * Money.D(f.HouseCoef) + Math.Max(0m, area - capA); }
        decimal tax = Money.R(eff * perSqm * share);
        notes.Add($"γήπεδο: {area:N0} τ.μ. × 0,001 × Σ.Θ. {st} × Σ.Χ. {sx}" + (p.FieldIrrigated ? $" × Σ.Αρ. {sar}" : "") + (p.FieldExpropriated ? $" × Σ.Απ. {sap}" : "") + (p.HouseOnField == FieldHouse.WithHouse ? $" × Σ.Κ. {f.HouseCoef} (έως {f.HouseMaxAreaSqm:N0} τ.μ.)" : "") + $" × ποσοστό {share:P0}");
        return tax;
    }

    static double Band_(List<Band> l, double v) => l.First(b => v <= b.UpTo).Rate;

    /// Απαλλαγή από πρόγραμμα περιοχής/καταστροφής για το έτος: (εφαρμόζεται, σημείωση). Τα «ανεπαλήθευτα» έτη εφαρμόζονται αλλά επισημαίνονται.
    public (bool Applies, string? Note) ProgramExemption(PropertyItem p, int year)
    {
        if (string.IsNullOrEmpty(p.ExemptionProgram)) return (false, null);
        var e = R.EnfiaExemptions.FirstOrDefault(x => x.Id == p.ExemptionProgram);
        if (e == null) return (false, $"Άγνωστο πρόγραμμα απαλλαγής «{p.ExemptionProgram}».");
        string need = $" Προϋποθέσεις (δεν ελέγχονται): {e.Needs}";
        if (e.Dynamic)
        {
            if (p.DisasterYear <= 0) return (false, $"{e.Label}: δώστε το έτος της καταστροφής για να εφαρμοστεί η απαλλαγή.");
            if (year >= p.DisasterYear && year <= p.DisasterYear + 2) return (true, $"Απαλλαγή «{e.Label}» για το {year} (καταστροφή {p.DisasterYear}: ισχύει {p.DisasterYear}–{p.DisasterYear + 2}) – {e.Law}.{need}");
            return (false, $"Η απαλλαγή λόγω καταστροφής {p.DisasterYear} ισχύει για τα έτη {p.DisasterYear}–{p.DisasterYear + 2}· δεν εφαρμόζεται για το {year} (εκτός αν παραταθεί η κήρυξη έκτακτης ανάγκης).");
        }
        if (e.Years.Contains(year)) return (true, $"Απαλλαγή «{e.Label}» για το {year} – {e.Law}.{need}");
        if (e.UnverifiedYears.Contains(year)) return (true, $"⚠ Απαλλαγή «{e.Label}» για το {year}: η παράταση προέρχεται από δευτερογενείς πηγές (δεν επαληθεύτηκε σε ΦΕΚ) – ελέγξτε το εκκαθαριστικό.{need}");
        var all = e.Years.Concat(e.UnverifiedYears).OrderBy(y => y).ToList();
        return (false, $"Η απαλλαγή «{e.Label}» δεν ισχύει για το {year} (ισχύει {all.First()}–{all.Last()}).");
    }

    /// Διατηρητέα/μνημεία: δεν υπόκεινται στον φόρο επί της συνολικής αξίας ανά δικαίωμα και δεν συνυπολογίζονται στη συνολική αξία (2016+ για κτίρια >100 ετών, 2022+ και για μνημεία ν.4858/2021/διατηρητέα προ του 1940).
    public bool HeritageExcluded(PropertyItem p, int year) => p.Kind != PropKind.Field && p.Heritage switch
    {
        "monument100" => year >= R.HeritageRule.FirstYearMonument100,
        "preserved1940" => year >= R.HeritageRule.FirstYearPreserved1940,
        _ => false
    };

    public EnfiaResult Calculate(IEnumerable<PropertyItem> props, int taxYear, HouseholdInfo? household = null)
    {
        if (taxYear < R.EnfiaValidFromYear || taxYear > 9999)
            throw new InvalidOperationException($"Το έτος {taxYear} δεν υποστηρίζεται για υπολογισμό ΕΝΦΙΑ. Επιτρεπτή αρχή {R.EnfiaValidFromYear}. " + R.EnfiaYearNote);
        var warn = new List<string>(); var items = new List<PropertyResult>();
        var era = R.EraFor(taxYear); var baseTable = era?.BaseTaxBuildings ?? R.BaseTaxBuildings; var landTable = era?.LandBase ?? R.LandBase;
        if (taxYear > R.ObjectiveValues.ValidUntilYear)
            warn.Add($"Ενδεικτική προβολή για το έτος {taxYear}: η βάση αντικειμενικών αξιών δηλώνει κάλυψη έως {R.ObjectiveValues.ValidUntilYear}. Ελέγξτε την ισχύ όλων των παραμέτρων για το ζητούμενο έτος.");
        if (era != null) warn.Add($"ΕΝΦΙΑ {taxYear}: εφαρμόστηκε ο ν.4223/2013 όπως ίσχυε το έτος αυτό ({era.Law}). {era.Note} Απαλλαγές περιοχών/καταστροφών και διατηρητέα/μνημεία: από τη φόρμα ακινήτου (οι προϋποθέσεις δεν ελέγχονται).");
        else if (taxYear < 2026) warn.Add($"ΕΝΦΙΑ {taxYear}: εφαρμόστηκε ο ν.4223/2013 όπως ισχύει από το 2022 (ν.4916/2022 άρθρα 42–46)· οι κανόνες ταυτίζονται με του ΚΦΠ εκτός από: ασφάλιση κατοικιών (2024: 10%, από 2025: 20%/10%)" + (taxYear <= 2024 ? " και, για 2022–2024, μεταβατική κατάταξη ζωνών 2→1 και 3→2 (υπολογίζεται μόνο αν τη δηλώσετε στο ακίνητο)" : "") + ". Απαλλαγές περιοχών/καταστροφών και διατηρητέων: από τη φόρμα ακινήτου.");
        if (taxYear >= 2027) warn.Add("ΕΝΦΙΑ 2027 και εφεξής (ν.5313/2026 άρθρο 128, Α΄102/2026): για τον προσδιορισμό του φόρου λαμβάνεται η πραγματική κατάσταση του ακινήτου – αν η πραγματική επιφάνεια υπερβαίνει την οριστική κτηματολογική εγγραφή/τίτλο/άδεια ή άλλαξε η χρήση, ισχύει η πραγματική· αν είναι μικρότερη και υπάρχει Ηλεκτρονική Ταυτότητα Κτηρίου, ισχύει η πραγματική. Εισάγετε την πραγματική επιφάνεια.");
        if (R.LandBaseVerify && props.Any(p => p.Kind == PropKind.Land))
            warn.Add("Ο πίνακας οικοπέδων είναι ελλιπής/μη επιβεβαιωμένος. Ο φόρος οικοπέδων είναι ενδεικτικός.");
        var exempt = new HashSet<PropertyItem>(ReferenceEqualityComparer.Instance); var banFull = new HashSet<PropertyItem>(ReferenceEqualityComparer.Instance);
        foreach (var p in props)
        {
            if (p.Exempt) exempt.Add(p);
            if (p.PartialBan == UseBan.Full) { exempt.Add(p); banFull.Add(p); }
            var (pa, pn) = ProgramExemption(p, taxYear);
            if (pa) exempt.Add(p);
            if (pn != null) { var line = $"{(string.IsNullOrWhiteSpace(p.Description) ? "Ακίνητο" : p.Description)}: {pn}"; if (!warn.Contains(line)) warn.Add(line); }
        }
        foreach (var p in props)
        {
            if (p.Kind == PropKind.Field)
            {
                var fn = new List<string>(); decimal ft = FieldTax(p, fn);
                items.Add(new PropertyResult(p.Description, 0m, ft, 0m, fn));
                if (!warn.Any(x => x.StartsWith("Γήπεδα"))) warn.Add("Γήπεδα (Πίνακας 2 του Ε9): ο κύριος φόρος υπολογίζεται με τους συντελεστές του άρθρου 11 Ενότητα Β΄ παρ.2 ΚΦΠ· η αξία τους δεν περιλαμβάνεται στη συνολική αξία (έκπτωση/προσαύξηση – άρθρο 13 παρ.3 και άρθρο 11 Ενότητα Ε΄ παρ.4 ΚΦΠ) και δεν υπόκεινται σε πρόσθετο φόρο (Ενότητα Γ΄ παρ.5α).");
                continue;
            }
            var notes = new List<string>(); decimal share = Money.D(p.OwnershipPct) / 100m;
            // άρθρο 6 παρ.9α ΚΦΠ (και ν.3842/2010 άρθρο 32 παρ.3): για ποσοστό συνιδιοκτησίας πλήρους ή ψιλής κυριότητας εφαρμόζεται Σ.Συνιδιοκτησίας 0,90· η «Αντικειμενική αξία» του ακινήτου είναι η αξία στο 100%
            decimal co = share < 1m ? Money.D(R.ResidenceValue.CoOwnership) : 1m;
            decimal value = Money.R(Money.D(p.ObjectiveValue) * share * co), main;
            if (p.Kind == PropKind.Building)
            {
                decimal baseTax = Money.D(Band_(baseTable, p.ZonePrice));
                var zt = R.ZoneTransition;
                if (p.ZoneTransition && era == null && taxYear >= zt.FromYear && taxYear <= zt.ToYear && baseTable.Count >= 3)
                {   // ν.4916/2022 άρθρο 43: κτίσματα που με τις τιμές ζώνης 2022 ανήκουν στη ζώνη 2 ή 3 και απέχουν ≤50 € από το τέλος της προηγούμενης ζώνης → ζώνη 1 ή 2
                    int zi = baseTable.FindIndex(b => p.ZonePrice <= b.UpTo);
                    if (zi is 1 or 2 && p.ZonePrice <= baseTable[zi - 1].UpTo + zt.MaxAboveEur)
                    { baseTax = Money.D(baseTable[zi - 1].Rate); notes.Add($"Μεταβατική κατάταξη {taxYear}: ζώνη {zi + 1} → {zi} (τιμή ζώνης {p.ZonePrice:N0} € ≤ {baseTable[zi - 1].UpTo + zt.MaxAboveEur:N0} €)· η προϋπόθεση της 1.1.2021 δηλώνεται από εσάς."); }
                }
                int age = taxYear - p.BuildYear;
                decimal ageC = Money.D(R.AgeCoefficients.First(a => age <= a.MaxAgeYears).Coef);
                // ΦΕΚ Α΄130/2025 άρθρο 11 Ενότητα Α΄ παρ.2β: πριν το 1930 → 0,8· παλαιότητα άνω των 100 ετών → 0,60
                if (age > R.AgeSpecial.OlderThanYears) ageC = Money.D(R.AgeSpecial.OlderThanYearsCoef);
                else if (p.BuildYear < R.AgeSpecial.BuiltBeforeYear) ageC = Money.D(R.AgeSpecial.BuiltBeforeYearCoef);
                decimal flC = Money.D(R.FloorCoefficients[p.Floor.ToString()]);
                decimal frC = Money.D(R.FrontageCoefficients[p.Frontage.ToString()]);
                decimal unf = p.Unfinished ? Money.D(R.UnfinishedBuildingFactor) : 1m;
                // ο συντελεστής πρόσοψης ΔΕΝ εφαρμόζεται στους βοηθητικούς χώρους (άρθρο 11 Ενότητα Α΄ παρ.2στ)
                decimal eff = Money.D(p.Area) * frC + Money.D(p.AuxArea) * Money.D(R.AuxiliarySpaceFactor);
                if (p.SpecialBuilding && R.SpecialBuilding.AreaReduction.Count > 0)
                {
                    // ειδικά κτήρια: Σ.Ε.Κ. 0,5 (όχι όταν εφαρμόζεται ο συντελεστής βοηθητικών), απομείωση επιφάνειας ανά κλιμάκιο, χωρίς συντελεστή ορόφου/πρόσοψης
                    decimal reducedArea = 0m, lo2 = 0m, remaining = Money.D(p.Area);
                    foreach (var b in R.SpecialBuilding.AreaReduction)
                    { decimal up = b.UpTo >= 1e12 ? decimal.MaxValue : Money.D(b.UpTo); decimal part = Math.Max(0m, Math.Min(remaining, up - lo2)); reducedArea += part * Money.D(b.Rate); remaining -= part; lo2 = up; if (remaining <= 0) break; }
                    eff = p.AgriculturalUse ? 0m : reducedArea * Money.D(R.SpecialBuilding.Coef) + Money.D(p.AuxArea) * Money.D(R.AuxiliarySpaceFactor); flC = 1m; frC = 1m;
                    if (p.AgriculturalUse) notes.Add("Ειδικό κτήριο αγροτικής χρήσης: Σ.Ε.Κ. και Σ.Β.Χ. = 0 → μηδενικός κύριος φόρος (άρθρο 11 Ενότητα Α΄ παρ.2θ).");
                    notes.Add($"Ειδικό κτήριο (άρθρο 11 Ενότητα Α΄ παρ.1γ, 3β): επιφάνεια μετά την απομείωση {reducedArea:N2} τ.μ. × Σ.Ε.Κ. {R.SpecialBuilding.Coef}· δεν εφαρμόζονται συντελεστές ορόφου/πρόσοψης. Ο βασικός φόρος λαμβάνεται από την ΚΑΤΩΤΕΡΗ τιμή ζώνης της Δημοτικής Ενότητας (εισάγετέ την ως «Τιμή ζώνης»).");
                }
                main = Money.R(eff * baseTax * ageC * flC * unf * share);
                notes.Add($"({p.Area:N2} τ.μ. × πρόσοψη {frC} + βοηθ. {p.AuxArea:N2} × {R.AuxiliarySpaceFactor}) × βασικός φόρος {baseTax} €/τ.μ. × παλαιότητα {ageC} × όροφος {flC}" + (p.Unfinished ? $" × ημιτελές {unf}" : "") + $" × ποσοστό {share:P0}");
            }
            else
            {
                // Φόρος οικοπέδου = επιφάνεια × συντελεστής φόρου (ΦΕΚ Α΄130/2025 άρθρο 11 Ενότητα Β΄)· η μοναδιαία αξία (€/τ.μ.) καθορίζει τη ζώνη
                decimal rate = Money.D(landTable.FirstOrDefault(b => p.UnitValue <= b.UpTo)?.Rate ?? landTable.Last().Rate);
                main = Money.R(Money.D(p.Area) * rate * share);
                notes.Add($"οικόπεδο: {p.Area:N2} τ.μ. × συντελεστής φόρου {rate} €/τ.μ. (μοναδιαία αξία {p.UnitValue:N2} €/τ.μ.) × ποσοστό {share:P0}");
            }
            if (exempt.Contains(p)) { main = 0m; notes.Add("Απαλλαγή από τον φόρο (άρθρα 10/17 ΚΦΠ) – δηλώνεται από εσάς· οι προϋποθέσεις δεν ελέγχονται"); }
            if (!exempt.Contains(p) && p.CreditSurcharge && p.Kind == PropKind.Building && E9Excel.EffectiveCategory(p) is "1" or "2" && !p.LeasedSixMonths && taxYear >= R.CreditSurcharge.FromYear && taxYear <= R.CreditSurcharge.ToYear)
            { main = Money.R(main * (100m + Money.D(R.CreditSurcharge.Pct)) / 100m); notes.Add($"Προσαύξηση κύριου φόρου πιστωτικών ιδρυμάτων/διαχειριστών πιστώσεων +{R.CreditSurcharge.Pct}% (άρθρο 11 Ενότητα ΣΤ΄, έτη {R.CreditSurcharge.FromYear}–{R.CreditSurcharge.ToYear}): οι προϋποθέσεις δηλώνονται από εσάς."); }
            if (!exempt.Contains(p) && p.VacantUnpowered && p.Kind == PropKind.Building && !p.Unfinished && era != null && era.VacantReductionPct > 0 && household is not { EntityKind: > 0 })
            { main = Money.R(main * (100m - Money.D(era.VacantReductionPct)) / 100m); notes.Add($"Μείωση {era.VacantReductionPct}% για κενό και μη ηλεκτροδοτούμενο ακίνητο (άρθρο 3 παρ.5 ν.4223/2013, μόνο έτη 2014–2015): οι προϋποθέσεις δηλώνονται από εσάς."); }
            if (!exempt.Contains(p) && p.PartialBan != UseBan.None)
            {
                decimal pct = Money.D(p.PartialBan == UseBan.PartialInsidePlan ? R.UseBan.InsidePlanPct : R.UseBan.OutsidePlanPct);
                main = Money.R(main * (100m - pct) / 100m); notes.Add($"Μερική απαγόρευση χρήσης (άρθρο 10 παρ.2α ΚΦΠ): μείωση φόρου {pct}%");
            }
            // πρόσθετος φόρος ανά ακίνητο > 400.000 (Ενότητα Γ΄, από 2022· μόνο αστική περιουσία)
            // Ενότητα Γ΄ παρ.2: ο φόρος υπολογίζεται στην αξία του 100% της πλήρους κυριότητας, απομειώνεται με το Σ.Συνιδιοκτησίας και επιμερίζεται με το ποσοστό (ΔΕΔ 2298/2025: 7.397,10 × 20,31% × 0,9 = 1.352,12 €)
            decimal add = 0, th = Money.D(R.AdditionalTaxPerProperty.Threshold), lo = th, full = Money.D(p.ObjectiveValue);
            foreach (var m in era == null ? R.AdditionalTaxPerProperty.Marginal : new List<Marg>())
            { decimal up = Money.D(m.UpTo); if (full > lo) add += (Math.Min(full, up) - lo) * Money.D(m.RatePct) / 100m; lo = up; }
            add *= share * co;
            if (era == null && HeritageExcluded(p, taxYear)) { add = 0m; notes.Add("Διατηρητέο/μνημείο: δεν επιβάλλεται ο φόρος επί της συνολικής αξίας ανά δικαίωμα (άρθρο 4 Ενότ. Γ΄) και δεν συνυπολογίζεται η αξία στη συνολική περιουσία."); }
            items.Add(new PropertyResult(p.Description, value, main, exempt.Contains(p) ? 0m : Money.R(add), notes));
        }
        if (exempt.Count > 0) warn.Add("Υπάρχουν ακίνητα με δηλωμένη απαλλαγή. Η αξία τους συμπεριλήφθηκε στη συνολική αξία (για έκπτωση/προσαύξηση)· εξαίρεση: μόνο τα ακίνητα «Πλήρης απαγόρευση χρήσης» (άρθρο 10 παρ.2) δεν προσμετρούν στην προσαύξηση (ν.5301/2026 άρθρο 33)· για τις λοιπές απαλλαγές ο νόμος δεν το διευκρινίζει – ελέγξτε με το εκκαθαριστικό.");
        var pl = props.ToList();
        var sv = R.SmallVillage;
        // ΑΑΔΕ Α.1063/2026 (Β΄1526): κατοικία = κτίσμα με κατηγορία 1 ή 2 (μπορεί να αποτελείται από περισσότερους ΑΤΑΚ)· το όριο των 400.000 € αφορά
        // τη συνολική αξία του 100% της πλήρους κυριότητας της κατοικίας (όλων των ΑΤΑΚ της), όχι το σύνολο της περιουσίας.
        // Από το έτος της πλήρους απαλλαγής το όριο πληθυσμού είναι ευρύτερο (ν. ΦΕΚ Α΄188/2026 άρθρο 15).
        bool InVillage(PropertyItem q) => q.SmallVillage || (taxYear >= sv.FullExemptionFromYear && q.SmallVillage2027);
        bool Candidate(PropertyItem q) => q.IsMainResidence && InVillage(q) && q.Kind == PropKind.Building && E9Excel.EffectiveCategory(q) is "1" or "2"
            && !((q.Region ?? "").Contains("Αττικ") && !(q.Unit ?? "").Contains("Νήσων"));
        decimal residenceValue = pl.Where(Candidate).Sum(q => Money.D(q.ObjectiveValue));
        for (int k = 0; k < items.Count; k++)
        {
            var q = pl[k];
            if (!(Candidate(q) && residenceValue <= Money.D(sv.MaxResidenceValue))) continue;
            var it = items[k];
            if (taxYear >= sv.FullExemptionFromYear)
            { items[k] = it with { MainTax = 0m, AdditionalTax = 0m, Notes = new List<string>(it.Notes) { "Απαλλαγή κύριας κατοικίας σε μικρό οικισμό (από 2027, ν.5246/2025 και ΦΕΚ Α΄188/2026)" } }; }
            else if (taxYear == sv.ReductionYear)
            {
                decimal f = 1 - Money.D(sv.DiscountPct) / 100m;
                items[k] = it with { MainTax = Money.R(it.MainTax * f), AdditionalTax = Money.R(it.AdditionalTax * f), Notes = new List<string>(it.Notes) { $"Μείωση {sv.DiscountPct}% κύριας κατοικίας σε μικρό οικισμό ({taxYear}, ν.5246/2025)" } };
            }
        }
        if (pl.Any(x => InVillage(x) && x.IsMainResidence) && taxYear >= sv.ReductionYear && residenceValue > Money.D(sv.MaxResidenceValue))
            warn.Add($"Μικροί οικισμοί: η συνολική αξία της κατοικίας ({residenceValue:N0} €) υπερβαίνει το όριο {sv.MaxResidenceValue:N0} € – δεν χορηγείται μείωση/απαλλαγή (ΑΑΔΕ Α.1063/2026).");
        if (pl.Any(x => InVillage(x) && x.IsMainResidence) && taxYear >= sv.ReductionYear)
            warn.Add($"Μικροί οικισμοί: το κείμενο του ν.5246/2025 δεν προσδιορίζει τη σειρά εφαρμογής με την έκπτωση ανά συνολική αξία· η απαλλαγή/μείωση εφαρμόστηκε στον φόρο του ακινήτου πριν από αυτήν. Ο πληθυσμός του οικισμού ({(taxYear >= sv.FullExemptionFromYear && sv.MaxPopulationFromExemption > 0 ? $"≤{sv.MaxPopulationFromExemption:N0}, ≤{sv.BorderMaxPopulationFromExemption:N0}" : $"≤{sv.MaxPopulation:N0}, ≤{sv.BorderMaxPopulation:N0}")} παραμεθόριος) δηλώνεται από εσάς.");
        decimal total = items.Sum(i => i.Value);
        decimal heritageValue = items.Zip(pl).Where(x => HeritageExcluded(x.Second, taxYear)).Sum(x => x.First.Value);
        if (heritageValue > 0m)
        {
            warn.Add(era != null ? $"Διατηρητέα/μνημεία (>100 ετών): η αξία τους ({heritageValue:N0} €) δεν συνυπολογίζεται στη βάση του συμπληρωματικού φόρου (ν.4389/2016)." : $"Διατηρητέα/μνημεία: η αξία τους ({heritageValue:N0} €) δεν συνυπολογίζεται στη συνολική αξία περιουσίας και δεν επιβάλλεται ο φόρος ανά δικαίωμα (ΚΦΠ άρθρο 11 Ενότητες Γ΄, Ε΄· ν.5162/2024 άρθρο 93).");
            if (era == null) total -= heritageValue;
        }
        decimal suppBase = era != null ? total - heritageValue : total;
        decimal main_ = items.Sum(i => i.MainTax);
        if (household is { EntityKind: > 0 })
        {
            // νομικά πρόσωπα (άρθρο 12 ΚΦΠ): κύριος φόρος + συμπληρωματικός φόρος στην αξία των ακινήτων· χωρίς έκπτωση/προσαύξηση συνολικής αξίας, πρόσθετο φόρο, ασφάλιση, μειώσεις εισοδήματος
            var sp = R.Supplementary; decimal supp = 0m;
            for (int k = 0; k < items.Count; k++)
            {
                var q = pl[k]; if (exempt.Contains(q) || q.Kind == PropKind.Field) continue;
                double nonProfit = era?.Legal.NonProfitPerMille ?? sp.NonProfitRatePerMille, business = era?.Legal.BusinessOwnUsePerMille ?? sp.BusinessRatePerMille, general = era?.Legal.GeneralPerMille ?? sp.RatePerMille;
                double mille = household.EntityKind == 2 ? (q.BusinessOwnUse ? 0 : nonProfit) : (q.BusinessOwnUse ? business : general);
                decimal s1 = Money.R(items[k].Value * Money.D(mille) / 1000m); supp += s1;
                items[k] = items[k] with { AdditionalTax = s1, Notes = new List<string>(items[k].Notes) { $"Συμπληρωματικός φόρος {mille}‰ επί αξίας {items[k].Value:N0} € (άρθρο 12 ΚΦΠ): {s1:N2} €" } };
            }
            var w = new List<string> { "Νομικό πρόσωπο/οντότητα: υπολογίστηκε κύριος φόρος + συμπληρωματικός φόρος (άρθρο 12). Δεν εφαρμόζονται έκπτωση/προσαύξηση συνολικής αξίας, πρόσθετος φόρος, ασφάλιση και μειώσεις εισοδήματος (αφορούν φυσικά πρόσωπα)." , "Ενδεικτικός υπολογισμός – όχι υποκατάστατο εκκαθαριστικού ΑΑΔΕ." };
            return new EnfiaResult(items, total, main_, supp, 0m, 0m, 0m, main_ + supp, w, new List<string> { $"1. Κύριος φόρος: {main_:N2} €", $"2. Συμπληρωματικός φόρος: {supp:N2} €", $"3. Σύνολο: {main_ + supp:N2} €" }, 0m);
        }
        decimal addTot = total > Money.D(R.AdditionalTaxPerProperty.MinTotalValue) ? items.Sum(i => i.AdditionalTax) : 0m;
        if (era != null)
        {   // συμπληρωματικός φόρος φυσικών προσώπων (άρθρο 5 παρ.2, μέχρι και 2021): κλιμακωτός επί της συνολικής αξίας
            addTot = 0m; decimal lo2 = 0m;
            foreach (var m in era.Supplementary) { decimal up = Money.D(m.UpTo); if (suppBase > lo2) addTot += (Math.Min(suppBase, up) - lo2) * Money.D(m.RatePct) / 100m; lo2 = up; }
            addTot = Money.R(addTot);
        }
        if (total == 0m && items.Any(i => i.MainTax > 0m)) warn.Add("Η συνολική αξία (χωρίς γήπεδα εκτός σχεδίου) είναι 0: η έκπτωση ≤100.000 € (30%) εφαρμόστηκε κατά γράμμα του άρθρου 13 παρ.3 ΚΦΠ – να επαληθευτεί με το εκκαθαριστικό.");
        decimal sub = main_ + addTot;
        decimal disc = Money.D((era?.DiscountByTotalValue ?? R.DiscountByTotalValue).FirstOrDefault(d => (double)total <= d.UpTo)?.Pct ?? 0);
        // ν.5301/2026 άρθρο 33 (ισχύς από 1.1.2022): στη συνολική αξία για την προσαύξηση δεν συνυπολογίζεται η αξία των δικαιωμάτων που απαλλάσσονται κατά το άρθρο 10 παρ.2 (απαγόρευση χρήσης)
        decimal surTotal = taxYear >= R.UseBan.SurchargeExcludesFromYear ? total - props.Zip(items).Where(x => banFull.Contains(x.First)).Sum(x => x.Second.Value) : total;
        decimal sur = era == null && surTotal > 500000m ? Money.D(R.SurchargeByTotalValue.First(s => (double)surTotal <= s.UpTo).Pct) : 0m;
        decimal afterAdj = Money.R(sub * (1 - disc / 100m) * (1 + sur / 100m));
        // ασφάλιση: εφαρμόζεται μόνο στις ασφαλισμένες κατοικίες (απλοποίηση: επί του κύριου φόρου τους)
        double insFrom = R.InsuranceDiscountPct.TryGetValue("fromYear", out var iy) ? iy : 0;
        decimal insPct = taxYear < insFrom ? 0m : taxYear == (int)insFrom && R.InsuranceDiscountPct.TryGetValue("year2024", out var i24) ? Money.D(i24)
            : Money.D(total > 500000m ? R.InsuranceDiscountPct["highValueOver500k"] : R.InsuranceDiscountPct["normal"]);
        decimal insBase = props.Zip(items).Where(x => x.First.Insured).Sum(x => x.Second.MainTax);
        decimal ins = Money.R(insBase * (1 - disc / 100m) * (1 + sur / 100m) * insPct / 100m);
        warn.Add("Η αντικειμενική αξία κάθε ακινήτου πρέπει να είναι αυτή που προσδιορίζει η ΑΑΔΕ (άρθρο 6 ΚΦΠ: τιμή ζώνης × επιφάνεια × συντελεστές πρόσοψης, ορόφου, επιφάνειας, παλαιότητας κ.λπ.), όχι απλώς τ.μ. × τιμή ζώνης· καθορίζει την έκπτωση/προσαύξηση ανά συνολική αξία και τον πρόσθετο φόρο.");
        warn.Add("Ενδεικτικός υπολογισμός – όχι υποκατάστατο εκκαθαριστικού ΑΑΔΕ. Μειώσεις μικρών οικισμών/ειδικές εκπτώσεις δεν περιλαμβάνονται.");
        // μείωση χαμηλού εισοδήματος (άρθρο 13 παρ.1–2): εφαρμόζεται στον τελικό φόρο
        decimal finalBefore = afterAdj - ins, lowPct = 0m; string lowWhy = "";
        if (household is { Provided: true }) { (lowPct, lowWhy) = LowIncome(household, props, total); }
        decimal finalTax = Money.R(finalBefore * (1 - lowPct / 100m));
        if (household is { Provided: true }) warn.Add($"Μείωση χαμηλού εισοδήματος: {lowWhy}. Η έκπτωση χορηγείται από τη Φορολογική Διοίκηση αν διαπιστωθεί οικονομική αδυναμία πληρωμής· εδώ ελέγχονται μόνο τα αριθμητικά κριτήρια. Το «οικογενειακό εισόδημα» ορίζεται από την ΑΑΔΕ Α.1064/2026 (άθροισμα φορολογητέου εισοδήματος συζύγου/συμβιούντος και εξαρτώμενων τέκνων από τη δήλωση Ε1, συμπεριλαμβανομένης της προστιθέμενης διαφοράς αντικειμενικής δαπάνης) – όχι μόνο ο μισθός/η σύνταξη.");
        var steps = new List<string>
        {
            $"1. Κύριος φόρος (άθροισμα ακινήτων): {main_:N2} €",
            era != null ? $"2. Συμπληρωματικός φόρος φυσικών προσώπων (κλιμακωτός επί συνολικής αξίας {total:N0} €): {addTot:N2} €"
                        : $"2. Πρόσθετος φόρος{(addTot == 0 ? " (δεν εφαρμόζεται: συνολική αξία κάτω από το όριο)" : "")}: {addTot:N2} €",
            $"3. Υποσύνολο: {sub:N2} €",
            $"4. Έκπτωση {disc}% / προσαύξηση {sur}% λόγω συνολικής αξίας {total:N0} €{(surTotal != total ? $" (για την προσαύξηση {surTotal:N0} €, χωρίς ακίνητα πλήρους απαγόρευσης χρήσης – άρθρο 33 ν.5301/2026)" : "")}: {afterAdj:N2} €",
            $"5. Έκπτωση ασφάλισης ({insPct}% επί ασφαλισμένων κατοικιών): −{ins:N2} €",
            $"6. Μείωση χαμηλού εισοδήματος: {lowPct}%",
            $"7. Τελικός ΕΝΦΙΑ: {finalTax:N2} €  (στρογγυλοποίηση ανά βήμα στα 2 δεκαδικά, μακριά από το μηδέν)"
        };
        return new EnfiaResult(items, total, main_, addTot, disc, sur, ins, finalTax, warn, steps, lowPct);
    }

    /// Επιστρέφει (ποσοστό μείωσης, αιτιολογία) βάσει άρθρου 13 παρ.1–2 ΚΦΠ.
    (decimal Pct, string Why) LowIncome(HouseholdInfo h, IEnumerable<PropertyItem> props, decimal totalValue)
    {
        var L = R.LowIncome;
        if (!h.TaxResident) return (0m, "δεν πληρούται η προϋπόθεση φορολογικής κατοικίας");
        int members = (h.Married ? 1 : 0) + h.Children + h.OtherDependents;
        decimal area = props.Where(p => p.Kind == PropKind.Building).Sum(p => Money.D(p.Area) * Money.D(p.OwnershipPct) / 100m);
        // 100%: εισόδημα ≤ 12.000 + 1.000/μέλος, εμβαδόν ≤ 150 τ.μ., τουλάχιστον 3 τέκνα ή αναπηρία ≥80%
        var s2 = L.Reduction100;
        if (h.FamilyIncome <= Money.D(s2.BaseIncome) + members * Money.D(s2.PerMember) && area <= Money.D(s2.MaxAreaSqm) && (h.Children >= s2.MinChildren || h.Disability80))
            return (Money.D(s2.Pct), $"100% (εισόδημα {h.FamilyIncome:N0} €, εμβαδόν {area:N1} τ.μ., {(h.Disability80 ? "αναπηρία ≥80%" : h.Children + " τέκνα")})");
        // 50%: εισόδημα ≤ 9.000 + 1.000/μέλος, εμβαδόν ≤ 150 τ.μ., αξία ≤ όριο ανά οικογενειακή κατάσταση
        var s1 = L.Reduction50;
        bool singleParent = !h.Married && h.Children >= 1;
        double cap = h.Married ? (h.Children >= 1 ? s1.ValueCapFamily : s1.ValueCapCouple)
                   : singleParent ? (h.Children >= 2 ? s1.ValueCapFamily : s1.ValueCapCouple) : s1.ValueCapSingle;
        if (h.FamilyIncome <= Money.D(s1.BaseIncome) + members * Money.D(s1.PerMember) && area <= Money.D(s1.MaxAreaSqm) && totalValue <= Money.D(cap))
            return (Money.D(s1.Pct), $"50% (εισόδημα {h.FamilyIncome:N0} €, εμβαδόν {area:N1} τ.μ., αξία {totalValue:N0} € ≤ {cap:N0} €)");
        return (0m, $"δεν πληρούνται τα κριτήρια (εισόδημα {h.FamilyIncome:N0} €, εμβαδόν {area:N1} τ.μ., αξία {totalValue:N0} €)");
    }

    /// Προσαύξηση καθυστέρησης (ανά μήνα ή κλάσμα) και πρόστιμο Ε9 – παράμετροι από rules.json
    public (decimal Interest, decimal Fine) Penalties(decimal tax, int monthsLate, decimal taxDifferenceFromAmendedE9 = 0)
        => (Money.R(tax * Money.D(R.Penalties.LateInterestPerMonthPct) / 100m * monthsLate),
            Money.R(Money.D(R.Penalties.LateE9FineEur) + taxDifferenceFromAmendedE9 * Money.D(R.Penalties.InaccurateE9FinePctOfDifference) / 100m));
}
