namespace EnfiaPro.Services;

public enum TxKind { Sale, Auction }
public enum FamilyStatus { Single, Married }
/// Στοιχεία αγοραστή για την απαλλαγή πρώτης κατοικίας (άρθρα 40–41 ΚΦΠ).
/// Married = έγγαμος/σύμφωνο συμβίωσης ή ισοδύναμος (χήρος/διαζευγμένος με επιμέλεια, άγαμη μητέρα – άρθρο 41 παρ.2).
public record FirstHomeInput(FamilyStatus Status, int Children, bool Disabled67, bool IsPlot, double OwnedAreaSqm = 0, bool Thrace = false, bool SellerIsCloseRelative = false, bool OutsideAtticaThessaloniki = false);
public record FirstHomeResult(decimal Cap, decimal Exempt, decimal Taxable, bool AreaOk, List<string> Notes);
public record TxResult(decimal Basis, decimal Fma, decimal Municipal, decimal Other, decimal Total, List<string> Notes);

public record VatResult(bool Applies, decimal RatePct, decimal Vat, decimal Gross, List<string> Notes);

public class TransactionTaxService
{
    /// ΦΠΑ πρώτης παράδοσης νεόδμητου από κατασκευαστή: price = καθαρό τίμημα (χωρίς ΦΠΑ). suspended = ο κατασκευαστής έχει υπαχθεί στην αναστολή (τότε εφαρμόζεται ΦΜΑ).
    public VatResult Vat(DateTime date, decimal netPrice, bool permitAfter2006, bool suspended)
    {
        var v = R.Vat; var notes = new List<string>();
        var ci = System.Globalization.CultureInfo.InvariantCulture;
        if (!permitAfter2006 || date < DateTime.Parse(v.PermitFrom, ci)) { notes.Add("Οικοδομική άδεια πριν από 1.1.2006 ή παράδοση πριν από 1.1.2006: δεν οφείλεται ΦΠΑ, εφαρμόζεται ΦΜΑ."); return new VatResult(false, 0, 0, netPrice, notes); }
        bool inSusp = DateTime.TryParse(v.Suspension.From, ci, System.Globalization.DateTimeStyles.None, out var sf) && DateTime.TryParse(v.Suspension.To, ci, System.Globalization.DateTimeStyles.None, out var st) && date >= sf && date <= st;
        if (inSusp && suspended) { notes.Add("Αναστολή ΦΠΑ: ο κατασκευαστής έχει υπαχθεί στο καθεστώς του άρθρου 70 Κώδικα ΦΠΑ· δεν οφείλεται ΦΠΑ, εφαρμόζεται ΦΜΑ (υπολογίστε στο παραπάνω πεδίο)."); return new VatResult(false, 0, 0, netPrice, notes); }
        var era = v.Eras.FirstOrDefault(e => date.Date >= DateTime.Parse(e.From, ci) && date.Date <= DateTime.Parse(e.To, ci));
        if (era == null) { notes.Add("Δεν υπάρχει συντελεστής ΦΠΑ στη βάση για την ημερομηνία."); return new VatResult(false, 0, 0, netPrice, notes); }
        decimal rate = Money.D(era.RatePct), vat = Money.R(netPrice * rate / 100m);
        notes.Add($"ΦΠΑ {rate:0.##}% (συντελεστής ημερομηνίας παράδοσης) επί του καθαρού τιμήματος {netPrice:N2} € = {vat:N2} €· δεν οφείλεται ΦΜΑ.");
        if (inSusp) notes.Add("Η αναστολή ΦΠΑ είναι σε ισχύ για την ημερομηνία αλλά ο κατασκευαστής δεν έχει υπαχθεί σε αυτήν· ρωτήστε τον αν έχει υποβάλει αίτηση στην ΑΑΔΕ.");
        notes.Add(v.Note);
        return new VatResult(true, rate, vat, netPrice + vat, notes);
    }

    readonly Rules R; public TransactionTaxService(Rules r) { R = r; }

    /// ΦΜΑ βαρύνει τον αγοραστή/υπερθεματιστή. Βάση: μεγαλύτερο μεταξύ τιμήματος και αντικειμενικής (κανόνας στο rules.json).
    public TxResult Calculate(TxKind kind, decimal price, decimal objective, string reduction = "", FirstHomeInput? firstHome = null, bool agricultural = false, DateTime? date = null, bool fireServiceArea = false, bool nonEuBuyer = false)
    {
        var t = R.TransactionTax; var notes = new List<string>();
        TxRateEra? rateEra = null;
        if (date != null && DateTime.TryParse(t.RateFromDate, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var rf) && date < rf)
        {
            rateEra = t.RateEras.FirstOrDefault(e => date.Value.Date >= DateTime.Parse(e.From, System.Globalization.CultureInfo.InvariantCulture) && date.Value.Date <= DateTime.Parse(e.To, System.Globalization.CultureInfo.InvariantCulture));
            if (rateEra == null) throw new InvalidOperationException($"ΦΜΑ για σύμβαση {date:dd/MM/yyyy}: δεν υπάρχει καταχωρισμένη κλίμακα για τη συγκεκριμένη ημερομηνία – δεν εφαρμόζεται ο σημερινός συντελεστής.");
        }
        if (date != null && DateTime.TryParse(t.FromDate, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var fd) && date < fd) notes.Add($"⚠ Σύμβαση {date:dd/MM/yyyy}: " + t.DateNote);
        decimal basis = Math.Max(price, objective);   // sale: max(price,objective) / auction: max(award,objective) (μη επαληθευμένο)
        if (kind == TxKind.Auction) notes.Add("Βάση πλειστηριασμού: μεγαλύτερο από εκπλειστηρίασμα και αντικειμενική αξία (ΚΦΠ άρθρο 25 παρ.1).");
        decimal factor = reduction != "" && t.ReducedFactors.TryGetValue(reduction, out var f) ? Money.D(f) : 1m;
        decimal taxable = basis;
        if (agricultural)
        {
            taxable = 0m; notes.Add("Ειδική αγροτική απαλλαγή (άρθρα 46–47 ΚΦΠ): αγορά γεωργικής/κτηνοτροφικής έκτασης από αγρότη· απαιτείται βεβαίωση Δ/νσης Αγροτικής Οικονομίας, χρήση για ≥15 έτη (αλλιώς άρση απαλλαγής)· δεν ισχύει σε ζώνη 300 μ./1.000 μ. από αιγιαλό ή εφαπτόμενα σε σχέδιο/οικισμό.");
        }
        else
        if (firstHome != null && kind == TxKind.Sale)
        {
            var fh = FirstHome(firstHome, basis, date); notes.AddRange(fh.Notes); taxable = fh.Taxable;
        }
        else if (firstHome != null) notes.Add("Η ειδική απαλλαγή πρώτης κατοικίας (άρθρο 40 ΚΦΠ) αφορά συμβάσεις αγοράς· δεν εφαρμόστηκε στον πλειστηριασμό (να επαληθευτεί).");
        decimal fma;
        if (rateEra != null)
        {
            decimal tx = 0m, lo = 0m;
            var tiers = fireServiceArea && rateEra.AltTiers.Count > 0 ? rateEra.AltTiers : rateEra.Tiers;
            if (fireServiceArea && rateEra.AltTiers.Count > 0) notes.Add(rateEra.AltLabel);
            foreach (var tier in tiers) { decimal up = tier.UpTo >= 1e12 ? decimal.MaxValue : Money.D(tier.UpTo); if (taxable > lo) tx += (Math.Min(taxable, up) - lo) * Money.D(tier.RatePct) / 100m; lo = up; }
            fma = Money.R(tx * factor); notes.Add("Κλίμακα ΦΜΑ της περιόδου: " + rateEra.Note);
        }
        else fma = Money.R(taxable * Money.D(t.FmaRatePct) / 100m * factor);
        if (nonEuBuyer && t.NonEuHomeRatePct > 0 && DateTime.TryParse(t.NonEuHomeFrom, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var nf))
        {
            if ((date ?? DateTime.Today) < nf) notes.Add($"Ο συντελεστής {t.NonEuHomeRatePct:0.##}% για αγοραστές εκτός ΕΕ/ΕΟΧ ισχύει για συμβόλαια από {nf:d/M/yyyy}· δεν εφαρμόστηκε.");
            else if (kind != TxKind.Sale || agricultural) notes.Add($"Ο συντελεστής {t.NonEuHomeRatePct:0.##}% αφορά αγορά κατοικίας· δεν εφαρμόστηκε εδώ (για πλειστηριασμό κατοικίας ρωτήστε συμβολαιογράφο).");
            else if (firstHome != null) notes.Add($"Οι δικαιούχοι της απαλλαγής πρώτης κατοικίας εξαιρούνται από τον συντελεστή {t.NonEuHomeRatePct:0.##}% (άρθρο 27 παρ.1Α)· δεν εφαρμόστηκε.");
            else { fma = Money.R(taxable * Money.D(t.NonEuHomeRatePct) / 100m); notes.Add($"Αγορά κατοικίας από φορολογικό κάτοικο εκτός ΕΕ/ΕΟΧ: ΦΜΑ {t.NonEuHomeRatePct:0.##}% (ΚΦΠ άρθρο 27 παρ.1Α, ΦΕΚ Α΄188/2026)."); }
        }
        decimal mun = date != null && date < DateTime.Parse(t.MunicipalLevyFrom, System.Globalization.CultureInfo.InvariantCulture) ? 0m : Money.R(fma * Money.D(t.MunicipalLevyPctOnTax) / 100m), oth = Money.R(fma * Money.D(t.OtherLevyPctOnTax) / 100m);
        notes.Add(firstHome == null ? "Δεν περιλαμβάνονται απαλλαγές (π.χ. πρώτη κατοικία), ΦΠΑ, συμβολαιογραφικά, δικαστικά έξοδα." : "Δεν περιλαμβάνονται ΦΠΑ, συμβολαιογραφικά, δικαστικά έξοδα.");
        return new TxResult(basis, fma, mun, oth, fma + mun + oth, notes);
    }

    /// Άρθρα 40–41 ΚΦΠ: απαλλαγή μέχρι το όριο αξίας· για το υπερβάλλον οφείλεται ΦΜΑ (ΑΑΔΕ, «Φορολογία Μεταβίβασης Ακινήτων»).
    public FirstHomeResult FirstHome(FirstHomeInput i, decimal value, DateTime? date = null)
    {
        var f = R.TransactionTax.FirstHome; var notes = new List<string>();
        if (date != null && f.Eras.Count > 0)
        {
            var era = f.Eras.FirstOrDefault(e => date.Value.Date >= DateTime.Parse(e.From, System.Globalization.CultureInfo.InvariantCulture) && date.Value.Date <= DateTime.Parse(e.To, System.Globalization.CultureInfo.InvariantCulture));
            if (era == null) throw new InvalidOperationException($"Απαλλαγή πρώτης κατοικίας ΦΜΑ {date:dd/MM/yyyy}: δεν υπάρχει απαλλαγή πριν από 14.7.1980 (ν.1078/1980 άρθρο 1) στα όρια της βάσης – οι προγενέστερες διατάξεις (1 εκατ. δρχ. για ορισμένα πρόσωπα) δεν υποστηρίζονται.");
            f = new TxFirstHome { HomeSingle = era.HomeSingle, HomeMarried = era.HomeMarried, HomeMarriedDisabled = era.HomeMarriedDisabled, HomeChild12 = era.HomeChild12, HomeChild3 = era.HomeChild3, PlotSingle = era.PlotSingle, PlotMarried = era.PlotMarried, HomeChildFirstCount = era.HomeChildFirstCount, HomeOutsidePct = era.HomeOutsidePct, PlotOutside = era.PlotOutside, OutsideMarriedOnly = era.OutsideMarriedOnly, PlotChild12 = era.PlotChild12, PlotChild3 = era.PlotChild3,
                OwnedAreaSqm = f.OwnedAreaSqm, OwnedAreaSqmDisabled = f.OwnedAreaSqmDisabled, OwnedAreaChild12 = f.OwnedAreaChild12, OwnedAreaChild3 = f.OwnedAreaChild3, MinPopulation = f.MinPopulation, HoldYears = f.HoldYears };
            notes.Add("Όρια απαλλαγής ΦΜΑ της ημερομηνίας: " + era.Note);
        }
        bool married = i.Status == FamilyStatus.Married || i.Disabled67;   // άγαμος με αναπηρία ≥67% → όριο έγγαμου (άρθρο 41 παρ.2γ)
        int c12 = Math.Min(i.Children, f.HomeChildFirstCount), c3 = Math.Max(0, i.Children - f.HomeChildFirstCount);
        double cap = i.IsPlot ? (married ? f.PlotMarried : f.PlotSingle) + c12 * f.PlotChild12 + c3 * f.PlotChild3
                              : (i.Status == FamilyStatus.Married && i.Disabled67 ? f.HomeMarriedDisabled : married ? f.HomeMarried : f.HomeSingle) + c12 * f.HomeChild12 + c3 * f.HomeChild3;
        if (i.OutsideAtticaThessaloniki && !(f.OutsideMarriedOnly && !married))
        {
            if (!i.IsPlot && f.HomeOutsidePct > 0) { cap *= 1 + f.HomeOutsidePct / 100; notes.Add($"Κατοικία εκτός Αττικής/Θεσσαλονίκης: όριο προσαυξημένο κατά {f.HomeOutsidePct:0.##}% (ν.1828/1989 άρθρο 24)."); }
            if (i.IsPlot && f.PlotOutside > 0) { cap = f.PlotOutside + c12 * f.PlotChild12 + c3 * f.PlotChild3; notes.Add("Οικόπεδο εκτός Αττικής/Θεσσαλονίκης: υψηλότερο όριο της περιόδου."); }
        }
        double areaLimit = (i.Disabled67 ? f.OwnedAreaSqmDisabled : f.OwnedAreaSqm) + c12 * f.OwnedAreaChild12 + c3 * f.OwnedAreaChild3;
        if (i.SellerIsCloseRelative) { notes.Add("Η απαλλαγή ΔΕΝ χορηγείται σε αγορά με επαχθή αιτία μεταξύ συζύγων ή συγγενών α΄ βαθμού (άρθρο 40 παρ.6 ΚΦΠ)."); return new FirstHomeResult(0m, 0m, value, false, notes); }
        bool areaOk = i.Thrace || i.OwnedAreaSqm <= areaLimit;   // Θράκη (άρθρο 45): ανεξάρτητα από άλλη κατοικία
        decimal capD = Money.D(cap), exempt = areaOk ? Math.Min(value, capD) : 0m;
        if (!areaOk) notes.Add($"Η απαλλαγή ΔΕΝ χορηγείται: τα ακίνητα που ήδη έχετε ({i.OwnedAreaSqm:N0} τ.μ.) υπερβαίνουν το όριο στεγαστικών αναγκών ({areaLimit:N0} τ.μ.) – άρθρο 40 παρ.2.");
        else if (i.Thrace) notes.Add("Θράκη (άρθρο 45 ΚΦΠ, Ξάνθη/Ροδόπη/Έβρος): απαλλαγή με τα όρια των άρθρων 40–41 ανεξάρτητα από άλλη κατοικία, υπό τον όρο ιδιοκατοίκησης για 5 έτη.");
        if (areaOk) notes.Add($"Απαλλαγή πρώτης κατοικίας (άρθρα 40–41 ΚΦΠ): όριο {capD:N0} €· απαλλάσσεται αξία {exempt:N2} €." + (value > capD ? " Για το υπερβάλλον ποσό οφείλεται ΦΜΑ." : ""));
        if (!i.IsPlot) notes.Add("Στο όριο περιλαμβάνεται και μία θέση στάθμευσης + μία αποθήκη έως 20 τ.μ. έκαστη, αν αγοράζονται με το ίδιο συμβόλαιο (άρθρο 41 παρ.4).");
        notes.Add($"Προϋποθέσεις: αγορά εξ ολοκλήρου και κατά πλήρη κυριότητα· δεν έχετε (εσείς, σύζυγος, ανήλικα τέκνα) κατοικία που καλύπτει τις ανάγκες σας σε δήμο/κοινότητα >{f.MinPopulation:N0} κατοίκων· η απαλλαγή χορηγείται ΜΙΑ φορά (άρθρο 43)· το ακίνητο μένει στην κυριότητά σας ≥{f.HoldYears} έτη (άρθρο 44), αλλιώς καταβάλλεται ο φόρος· δεν ισχύει σε αγορά μεταξύ συγγενών α΄ βαθμού ή συζύγων (άρθρο 40 παρ.6).");
        return new FirstHomeResult(capD, exempt, value - exempt, areaOk, notes);
    }

    /// Άρση απαλλαγής (άρθρο 44 Ενότητες Α΄, Γ΄): φόρος στην αξία κατά τη νέα μεταβίβαση / διαπίστωση, ή στην αξία της απαλλαγής αν είναι μεγαλύτερος.
    /// exemptedAtGrant = αξία που απαλλάχθηκε, totalAtGrant = συνολική αξία ακινήτου τότε, valueAtLift = αξία (ή δηλούμενο τίμημα αν είναι μεγαλύτερο) τώρα.
    /// Οι συντελεστές θεωρούνται ίδιοι με τους σημερινούς (να επαληθευτούν για παλαιότερες απαλλαγές).
    public TxResult Clawback(decimal exemptedAtGrant, decimal totalAtGrant, decimal valueAtLift)
    {
        var t = R.TransactionTax; var notes = new List<string>();
        decimal ratio = totalAtGrant > 0 ? Math.Min(1m, exemptedAtGrant / totalAtGrant) : 1m;
        decimal then = exemptedAtGrant, now = Money.R(valueAtLift * ratio), basis = Math.Max(then, now);
        decimal fma = Money.R(basis * Money.D(t.FmaRatePct) / 100m);
        decimal mun = Money.R(fma * Money.D(t.MunicipalLevyPctOnTax) / 100m), oth = Money.R(fma * Money.D(t.OtherLevyPctOnTax) / 100m);
        notes.Add($"Άρση απαλλαγής (άρθρο 44): βάση = μεγαλύτερο από {then:N2} € (αξία απαλλαγής) και {now:N2} € (σημερινή αξία × αναλογία {ratio:P1}).");
        notes.Add("Αν η μεταβίβαση γίνεται πριν από πενταετία, η δήλωση και η καταβολή γίνονται ΠΡΙΝ το συμβόλαιο (ο συμβολαιογράφος προσαρτά το αποδεικτικό). Σε διαπίστωση από τη Διοίκηση προστίθενται πρόστιμα ΚΦΔ (ν.5104/2024).");
        return new TxResult(basis, fma, mun, oth, fma + mun + oth, notes);
    }
}
