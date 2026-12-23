using EnfiaPro.Models;
namespace EnfiaPro.Services;

public class Heir
{
    public string Name { get; set; } = ""; public string Relation { get; set; } = "";   // σχέση με τον θανόντα· αν δοθεί, η κατηγορία Α/Β/Γ προκύπτει αυτόματα από τον νόμο της ημερομηνίας
    public string Category { get; set; } = "A"; public double SharePct { get; set; } = 100;
    public bool SpouseOrMinorChild { get; set; } public decimal OtherExemption { get; set; }
    // --- ειδική απαλλαγή πρώτης κατοικίας (άρθρο 76 ΚΦΠ): οι προϋποθέσεις δηλώνονται από τον χρήστη ---
    public bool FirstHome { get; set; }              // πληροί τις προϋποθέσεις της απαλλαγής
    public decimal HomeValue { get; set; }           // αξία κατοικίας/οικοπέδου που περιέρχεται σε αυτόν τον κληρονόμο
    public bool HomeIsPlot { get; set; }             // οικόπεδο αντί για κατοικία
    public bool Married { get; set; }                // έγγαμος/σύμφωνο συμβίωσης ή διαζευγμένος/χήρος/άγαμος γονέας με επιμέλεια τέκνων
    public int Children { get; set; }                // τέκνα που προσαυξάνουν το ποσό
    public bool WholeFullOwnership { get; set; } = true; // μία μόνο κατοικία εξ ολοκλήρου και κατά πλήρη κυριότητα (όχι ποσοστό εξ αδιαιρέτου)
    public bool FullyExempt { get; set; }            // απαλλαγή του άρθρου 75 (παρ.1, παρ.2στ΄ κ.λπ.) – ο φόρος μηδενίζεται
    public int MinorAge { get; set; }                // ηλικία ανηλίκου τέκνου (0–18)· χρησιμοποιείται σε καθεστώτα 1984–1991 με ποσά ανά ηλικία
    // --- γεωργικά αφορολόγητα 1992–2004 (ν.814/1978 άρθρο 40, ν.2520/1997, ν.2961/2001 άρθρο 26 Β΄–Γ΄): οι προϋποθέσεις δηλώνονται από τον χρήστη ---
    public decimal AgriValue { get; set; }           // αξία γεωργικής/κτηνοτροφικής έκτασης (με τις εγκαταστάσεις της) που περιέρχεται σε αυτόν τον κληρονόμο
    public double AgriStremmata { get; set; }        // στρέμματα της έκτασης αυτής
    public bool Farmer { get; set; }                 // ο κληρονόμος ασχολείται προσωπικά και κατά κύριο επάγγελμα με τη γεωργία/κτηνοτροφία
    public bool YoungFarmer { get; set; }            // νέος αγρότης (ν.2520/1997 άρθρο 1)
    public bool DeceasedFarmer { get; set; }         // ο κληρονομούμενος/δωρητής ήταν αγρότης (κατά κύριο επάγγελμα)
    public decimal AgriPriorExempt { get; set; }     // αφορολόγητο έκτασης που έχει ήδη δοθεί για προγενέστερες μεταβιβάσεις από τον ίδιο δικαιοπάροχο προς τον ίδιο δικαιοδόχο (ν.814/1978 άρθρο 40 παρ.4)
    public double AgriPriorStremmata { get; set; }   // στρέμματα των προγενέστερων αυτών μεταβιβάσεων
    public bool Disabled67 { get; set; }             // αναπηρία ≥67% (μείωση φόρου 10%, άρθρο 79 παρ.2)
}
public record HeirResult(string Name, string Category, decimal Share, decimal Taxable, decimal Tax, decimal LatePenalty);
public record InheritanceResult(string Regime, decimal RealEstate, decimal Other, decimal Debts, decimal Net,
    List<HeirResult> Heirs, decimal TotalTax, List<string> Warnings);

public static class Kinship
{
    public static readonly Dictionary<string, string> Labels = new()
    {
        [""] = "— (δίνω εγώ την κατηγορία)", ["spouse"] = "Σύζυγος", ["partner"] = "Σύμφωνο συμβίωσης (≥2 έτη)", ["child"] = "Τέκνο (ενήλικο)", ["child_minor"] = "Τέκνο (ανήλικο)", ["parent"] = "Γονέας",
        ["grandchild"] = "Εγγόνι", ["grandparent"] = "Παππούς/γιαγιά", ["sibling"] = "Αδελφός/ή", ["collateral3"] = "Ανιψιός/θείος (συγγένεια 3ου βαθμού)", ["step"] = "Πατριός/μητριά, τέκνο συζύγου, γαμπρός/νύφη, πεθερός/ά", ["other"] = "Άλλος συγγενής / τρίτος"
    };
    /// Κατηγορία φόρου κατά την ημερομηνία θανάτου (άρθρο 29 ν.2961/2001 όπως ίσχυε· ΚΦΠ άρθρο 78): τα εγγόνια είναι Α΄ από 29.1.2008 (πριν Β΄)· πατριοί/γαμπροί κ.λπ. Β΄ από 1.1.2003 (το 2002 ήταν Γ΄ → «B2»)· σύμφωνο συμβίωσης Α΄ από 23.4.2010 (προσεγγιστικά).
    public static string CategoryFor(string rel, DateTime d) => rel switch
    {
        "spouse" or "child" or "child_minor" or "parent" => "A",
        "partner" => d >= new DateTime(2010, 4, 23) ? "A" : "C",
        "grandchild" => d >= new DateTime(2006, 1, 1) ? "A" : "B",   // εγγόνια στην Α΄ κατηγορία από 1.1.2006 (ν.3427/2005 άρθρο 20 παρ.5)
        "grandparent" or "sibling" or "collateral3" => "B",
        "step" => d < new DateTime(2003, 1, 1) ? "B2" : "B",
        _ => "C"
    };
    public static bool SpouseOrMinor(string rel) => rel is "spouse" or "child_minor";
}

public class InheritanceCalculator
{
    readonly Rules R; public InheritanceCalculator(Rules r) { R = r; }

    /// Φορολογητέα αξία ακινήτου κληρονομιάς: όπου ισχύει το αντικειμενικό σύστημα (ΑΠΑΑ) η προκαθορισμένη αντικειμενική αξία (ν.2961/2001 άρθρο 10 Β΄· ΚΦΠ άρθρα 4, 60)·
    /// εκτός ΑΠΑΑ η αγοραία αξία (άρθρο 10 Α΄ / ΚΦΠ άρθρο 3). Ο φορολογούμενος μπορεί να προσφύγει αν η αντικειμενική είναι μεγαλύτερη της αγοραίας – δεν λαμβάνεται αυτόματα η μεγαλύτερη.
    public static double PropertyValue(PropertyItem p) => p.ObjectiveValue > 0 ? p.ObjectiveValue : p.CommercialValue;

    public Regime RegimeFor(DateTime death) => R.InheritanceTax.Regimes.FirstOrDefault(r => r.Covers(death))
        ?? throw new InvalidOperationException("Δεν υπάρχει καθεστώς για την ημερομηνία θανάτου.");

    /// Ανώτατο ποσό ειδικής απαλλαγής πρώτης κατοικίας/οικοπέδου (άρθρο 76 Ενότητα Β΄).
    public decimal FirstHomeCap(Heir h, DateTime? date = null)
    {
        var f = (date != null ? RegimeFor(date.Value).FirstHomeAt(date.Value) : null) ?? R.InheritanceTax.FirstHome;
        return CapFrom(f, h);
    }
    /// Ανώτατο ποσό απαλλαγής πρώτης κατοικίας από κανόνα (κληρονομιά ή γονική παροχή) για τον δικαιούχο.
    public static decimal CapFrom(FirstHomeRule f, Heir h)
    {
        double basis = h.HomeIsPlot ? (h.Married ? f.PlotMarried : f.PlotSingle) : (h.Married ? f.HouseMarried : f.HouseSingle);
        double first = h.HomeIsPlot ? f.PlotChildFirstTwo : f.HouseChildFirstTwo, third = h.HomeIsPlot ? f.PlotChildThirdPlus : f.HouseChildThirdPlus;
        decimal cap = Money.D(basis);
        if (h.WholeFullOwnership) cap += Money.D(first) * Math.Min(h.Children, 2) + Money.D(third) * Math.Max(0, h.Children - 2);
        return cap;
    }

    public static decimal ScaleTax(List<Marg> scale, decimal amount) => Scale(scale, amount);
    static decimal Scale(List<Marg> scale, decimal amount)
    {
        decimal tax = 0, lo = 0;
        foreach (var b in scale)
        { decimal up = b.UpTo >= 1e15 ? decimal.MaxValue : Money.D(b.UpTo); if (amount > lo) tax += (Math.Min(amount, up) - lo) * Money.D(b.RatePct) / 100m; lo = up; }
        return Money.R(tax);
    }

    public record AgriResult(decimal Base, double CreditMultiplier);

    static decimal OldExempt(AgriOld o, decimal value, double area, decimal priorAmt, double priorStr)
    {
        double maxStr = o.MaxStremmata > 0 ? Math.Max(0, o.MaxStremmata - priorStr) : double.PositiveInfinity;
        decimal cap = o.TotalCap > 0 ? Math.Max(0m, Money.D(o.TotalCap) - priorAmt) : decimal.MaxValue;
        if (area <= 0) return o.MaxStremmata > 0 || o.ValuePerStremmaCap > 0 ? -1m : Math.Min(value, cap);   // −1 = χρειάζονται στρέμματα
        decimal perStr = value / Money.D(area);
        if (o.ValuePerStremmaCap > 0 && perStr > Money.D(o.ValuePerStremmaCap)) return 0m;
        decimal per = o.ExemptPerStremma > 0 ? Math.Min(perStr, Money.D(o.ExemptPerStremma)) : perStr;
        return Math.Min(cap, per * Money.D(Math.Min(area, maxStr)));
    }

    /// Γεωργικά αφορολόγητα (ν.814/1978 άρθρο 40, ν.1731/1987 άρθρο 19, ν.1882/1990 άρθρο 13, ν.2065/1992 άρθρα 28 και 35, ν.2520/1997, ν.2873/2000, ν.2961/2001 άρθρο 26 Β΄–Γ΄, ν.3220/2004 άρθρο 9) ανά περίοδο από το rules.json (1.6.1979–22.4.2010).
    /// Β.1: αφορολόγητο ανά στρέμμα/έκταση (αγρότες). Β.2: νέοι αγρότες 75% (1.9.1997–27.1.2004). Γ΄: πρόσθετη έκπτωση = πολλαπλάσιο του αφορολόγητου της κατηγορίας (ΠΟΛ.1117/1992: «διπλάσιο» = 3.000.000 δρχ. στην Α΄)
    /// ή διπλασιασμός του tax credit Α΄/Β΄ (1984–1990). inheritanceScale=false (δωρεές/γονικές παροχές, αυτοτελές καθεστώς 2007–2010): μόνο το Β΄ (ν.814/1978 άρθρο 40 παρ.4: ανάλογη εφαρμογή στις δωρεές).
    public AgriResult AgriCalc(Heir h, string cat, DateTime death, Regime? rg, string key, decimal share, bool inheritanceScale, List<string> w)
    {
        var none = new AgriResult(0m, 1.0);
        if (h.AgriValue <= 0m) { if (h.YoungFarmer || h.DeceasedFarmer || h.Farmer) w.Add($"{h.Name}: δηλώθηκε ιδιότητα αγρότη αλλά όχι αξία γεωργικής έκτασης – δεν υπολογίστηκαν γεωργικά αφορολόγητα."); return none; }
        var era = R.AgriInheritance.Eras.FirstOrDefault(e => death.Date >= DateTime.Parse(e.From, System.Globalization.CultureInfo.InvariantCulture) && death.Date <= DateTime.Parse(e.To, System.Globalization.CultureInfo.InvariantCulture));
        if (era == null) { w.Add($"{h.Name}: τα γεωργικά αφορολόγητα υποστηρίζονται για 1.6.1979–22.4.2010 (από 23.4.2010 καταργήθηκαν με το ν.3842/2010 άρθρο 25)· για {death:dd/MM/yyyy} δεν εφαρμόστηκαν."); return none; }
        string rel = h.Relation;
        bool relB = rel == "" || rel is "spouse" or "child" or "child_minor" or "parent" or "sibling" || (era.GrandchildOk && rel == "grandchild");
        bool relG = (rel == "" && cat is "A" or "B") || rel is "spouse" or "child" or "child_minor" or "parent" or "grandparent" or "grandchild";
        bool farmer = h.Farmer || h.YoungFarmer, minor = rel == "child_minor";
        decimal a = 0m, g = 0m, value = h.AgriValue; double area = h.AgriStremmata, mult = 1.0;
        if (!relB && farmer) w.Add($"{h.Name}: το αφορολόγητο έκτασης (Β΄) ισχύει μόνο για τέκνα, σύζυγο, γονείς, αδελφούς" + (era.GrandchildOk ? " ή εγγόνια" : "") + " του κληρονομουμένου/δωρητή.");
        if (relB && farmer && era.Old != null)
        {
            decimal o1 = OldExempt(era.Old, value, area, h.AgriPriorExempt, h.AgriPriorStremmata);
            if (o1 < 0m) w.Add($"{h.Name}: δεν δηλώθηκαν στρέμματα – το αφορολόγητο έκτασης (Β΄) δεν υπολογίζεται."); else a = o1;
        }
        if (relB && h.YoungFarmer && era.Young != null && area > 0)
        {
            decimal perStr = value / Money.D(area), cap = Math.Max(0m, Money.D(era.Young.TotalCap) - h.AgriPriorExempt);
            a = Math.Max(a, Math.Min(cap, perStr * Money.D(era.Young.Pct) / 100m * Money.D(Math.Min(area, Math.Max(0, era.Young.MaxStremmata - h.AgriPriorStremmata)))));
        }
        a = Math.Min(a, value);
        if (a > 0m) w.Add($"{h.Name}: γεωργικό αφορολόγητο {a:N2} € ({(h.YoungFarmer && era.Young != null ? "νέος αγρότης – 75% ανά στρέμμα" : "αγρότης κληρονόμος")}, περίοδος {era.From}…{era.To})· προϋποθέσεις που δεν ελέγχονται: βεβαίωση Υπουργείου Γεωργίας, αδιάλειπτη αγροτική χρήση ({(era.UseYears > 0 ? era.UseYears.ToString() : "12 ή 15")} ετών), ρητή μνεία στη δήλωση.");
        if (inheritanceScale && relG && h.DeceasedFarmer && cat is "A" or "B")
        {
            double k = h.YoungFarmer ? Math.Max(era.YoungMultiple, era.FarmerMultiple) : (farmer || minor) ? era.FarmerMultiple : 0;
            bool half = h.AgriValue * 2m >= share;
            if (era.CreditDouble && rg != null && rg.TaxCredit.Count > 0 && (farmer || minor))
            {
                if (half) { mult = 2.0; w.Add($"{h.Name}: διπλασιασμός του tax credit της κατηγορίας {cat}΄ (γεωργοί: η μερίδα ≥50% γεωργική, ο θανών αγρότης – ν.1473/1984 άρθρο 16 παρ.2 / ν.1828/1989 άρθρο 23 παρ.3)."); }
                else w.Add($"{h.Name}: δεν διπλασιάστηκε το tax credit γεωργών: η γεωργική αξία είναι κάτω του 50% της μερίδας.");
            }
            else if (k > 0 && rg != null)
            {
                if (half)
                {
                    var sc = rg.Scales.TryGetValue(key, out var s1) ? s1 : rg.Scales.GetValueOrDefault(cat);
                    double first = sc != null && sc.Count > 0 && sc[0].RatePct == 0 ? sc[0].UpTo : 0;
                    g = Money.D(first * k);
                    if (g > 0m) w.Add($"{h.Name}: πρόσθετο αφορολόγητο γεωργών {g:N2} € = {k:0}× το αφορολόγητο της κατηγορίας ({first:N2} €) – η μερίδα αποτελείται ≥50% από γεωργικά, ο κληρονομούμενος ήταν αγρότης (ΠΟΛ.1117/1992).");
                }
                else w.Add($"{h.Name}: δεν εφαρμόζεται το πρόσθετο αφορολόγητο γεωργών (Γ΄): η γεωργική αξία είναι κάτω του 50% της μερίδας.");
            }
        }
        return new AgriResult(a + g, mult);
    }

    public InheritanceResult Calculate(DateTime death, IEnumerable<PropertyItem> estateProps, decimal listedShares,
        decimal otherAssets, decimal debts, IEnumerable<Heir> heirs, int monthsLateFiling = 0, decimal unlistedShares = 0m, decimal money = 0m)
    {
        var rg = RegimeFor(death); var w = new List<string>();
        if (rg.Type == "missing") throw new InvalidOperationException($"Θάνατος {death:dd/MM/yyyy}: {rg.Note}");
        if (rg.Verify) w.Add($"Καθεστώς '{rg.Id}' μη πλήρως επαληθευμένο: {rg.Note}");
        decimal re = Money.R(estateProps.Sum(p => Money.D(PropertyValue(p)) * Money.D(p.OwnershipPct) / 100m));
        bool autoShares = rg.Type == "autonomous3634" || rg.AutonomousShares;
        decimal mon = rg.MoneyRatePct.Count > 0 ? money : 0m;
        decimal other = otherAssets + (rg.MoneyRatePct.Count > 0 ? 0m : money) + (autoShares ? 0m : unlistedShares), shares = listedShares, unl = autoShares ? unlistedShares : 0m;
        // χρέη: αφαιρούνται πρώτα από λοιπά, μετά από ακίνητα
        decimal d = debts; decimal t = Math.Min(d, other); other -= t; d -= t; t = Math.Min(d, re); re -= t; d -= t; t = Math.Min(d, shares); shares -= t; d -= t; t = Math.Min(d, unl); unl -= t; d -= t; t = Math.Min(d, mon); mon -= t; d -= t;
        if (d > 0) w.Add($"Τα χρέη ({debts:N2} €) υπερβαίνουν την περιουσία κατά {d:N2} € – η καθαρή περιουσία είναι 0 (δεν δημιουργείται αρνητική μερίδα).");
        decimal net = re + shares + unl + other + mon;
        if (rg.Law != "") w.Add($"Εφαρμόστηκε το καθεστώς {rg.Law} (ημερομηνία θανάτου {death:dd/MM/yyyy}).");
        if (otherAssets > 0 && R.Crypto.Applies(death)) w.Add(R.Crypto.Note);
        if (Math.Abs(heirs.Sum(h => h.SharePct) - 100) > 0.001) w.Add("Τα ποσοστά κληρονόμων δεν αθροίζουν 100%.");
        var res = new List<HeirResult>();
        foreach (var h in heirs)
        {
            decimal f = Money.D(h.SharePct) / 100m, share = Money.R(net * f), tax;
            string catIn = h.Relation != "" ? Kinship.CategoryFor(h.Relation, death) : h.Category; bool spMin = h.SpouseOrMinorChild || Kinship.SpouseOrMinor(h.Relation);
            string cat = h.Relation != "" && rg.RelationMap.TryGetValue(h.Relation, out var rcat) ? rcat : rg.CategoryMap.TryGetValue(catIn, out var mc) ? mc : (catIn == "B2" ? "B" : catIn);
            if (cat != "C" && rg.Type == "autonomous3634")
            {
                // ν.3634/2008 άρθρο 29 παρ.2–5: ακίνητα 1% μετά την αφαίρεση 95.000/20.000 €, το ποσό αφαιρείται κατά σειρά από ακίνητα → εισηγμένες → μη εισηγμένες/λοιπά
                decimal rem = Money.D(rg.Exempt[cat]);
                if (spMin && rg.SpouseMinorExemption > 0) rem += Money.D(rg.SpouseMinorExemption);   // άρθρο 25 παρ.2ζ: αφορολόγητο 300.000 € σύζυγος/ανήλικα
                decimal reF = re * f, shF = shares * f, unF = unl * f, otF = other * f;
                if (h.FirstHome && h.HomeValue > 0)
                {
                    if (!rg.FirstHomeAvailable(death)) w.Add($"{h.Name}: η ειδική απαλλαγή πρώτης κατοικίας ΔΕΝ υλοποιείται για το καθεστώς {rg.Id}· δεν εφαρμόστηκε.");
                    else { decimal fh1 = Math.Min(Math.Min(h.HomeValue, reF), FirstHomeCap(h, death)); reF -= fh1; w.Add($"{h.Name}: ειδική απαλλαγή πρώτης κατοικίας {fh1:N2} € (όριο {FirstHomeCap(h, death):N2} €) – οι προϋποθέσεις δεν ελέγχονται."); }
                }
                if (h.AgriValue > 0m) { var agB = AgriCalc(h, cat, death, rg, "", share, false, w); if (agB.Base > 0m) reF = Math.Max(0m, reF - agB.Base); }
                decimal t1 = Math.Min(rem, reF); reF -= t1; rem -= t1; t1 = Math.Min(rem, shF); shF -= t1; rem -= t1; t1 = Math.Min(rem, unF); unF -= t1; rem -= t1; t1 = Math.Min(rem, otF); otF -= t1;
                decimal ur = Money.D(cat == "A" ? rg.UnlistedSharesRateA : rg.UnlistedSharesRateB);
                tax = Money.R(reF * Money.D(rg.RealEstateRatePct[cat]) / 100m + shF * Money.D(rg.ListedSharesRatePct[cat]) / 100m + unF * ur / 100m + otF * Money.D(rg.OtherRatePct[cat]) / 100m);
                if (h.Disabled67) tax = Math.Max(0m, tax - Money.D(rg.DisabilityFlat));
                if (unl > 0 && ur == 0) w.Add("Μη εισηγμένες μετοχές: δεν υπάρχει συντελεστής στο καθεστώς.");
            }
            else
            {
                string key = cat == "A" && spMin && rg.SpouseMinorExemptionFrom != null
                             && death.Date >= DateTime.Parse(rg.SpouseMinorExemptionFrom, System.Globalization.CultureInfo.InvariantCulture) ? "A1" : cat;
                if (!rg.Scales.ContainsKey(key)) throw new InvalidOperationException($"Το καθεστώς {rg.Id} δεν έχει κλίμακα για την κατηγορία {h.Category}.");
                decimal autoTax = 0m, scaleShare = share;
                if (rg.AutonomousShares && cat != "C")
                {   // ν.3815/2010 παρ.3: εισηγμένες 0,6%/1,2% και μη εισηγμένες 1,2%/2,4% αυτοτελώς· τα λοιπά με την κλίμακα
                    decimal shF2 = shares * f, unF2 = unl * f, monF = mon * f;
                    autoTax = Money.R(shF2 * Money.D(rg.ListedSharesRatePct.GetValueOrDefault(cat)) / 100m + unF2 * Money.D(cat == "A" ? rg.UnlistedSharesRateA : rg.UnlistedSharesRateB) / 100m + monF * Money.D(rg.MoneyRatePct.GetValueOrDefault(cat)) / 100m);
                    scaleShare = share - shF2 - unF2 - monF;
                }
               
                decimal baseAmt = Math.Max(0m, scaleShare - h.OtherExemption), fhEx = 0m;
                if (h.FirstHome && h.HomeValue > 0 && !rg.FirstHomeAvailable(death)) w.Add($"{h.Name}: η ειδική απαλλαγή πρώτης κατοικίας ΔΕΝ υλοποιείται για το καθεστώς {rg.Id} (διαφορετικά ποσά/όροι)· δεν εφαρμόστηκε.");
                else if (h.FirstHome && h.HomeValue > 0) fhEx = Math.Min(h.HomeValue, FirstHomeCap(h, death));
                decimal extraDed = 0m, credit = 0m; bool isMinorChild = h.Relation == "child_minor";
                int ageIdx = Math.Clamp(h.MinorAge <= 13 ? 0 : h.MinorAge - 13, 0, 5);
                if (isMinorChild && rg.MinorDeductions.Count == 6) { extraDed = Money.D(rg.MinorDeductions[ageIdx]); if (h.MinorAge == 0) w.Add($"{h.Name}: δεν δηλώθηκε ηλικία ανηλίκου – χρησιμοποιήθηκε το ποσό για ηλικία έως 13 ετών."); }
                if (h.Disabled67 && rg.DisabilityDeductions.Count > 0) extraDed = Math.Max(extraDed, Money.D(rg.DisabilityDeductions.GetValueOrDefault(cat)));
                if (rg.TaxCredit.Count > 0) credit = Money.D(rg.TaxCredit.GetValueOrDefault(cat));
                if (h.Disabled67 && rg.DisabilityTaxCredit.Count > 0) credit = Math.Max(credit, Money.D(rg.DisabilityTaxCredit.GetValueOrDefault(cat)));
                if (isMinorChild && rg.MinorTaxCredits.Count == 6) { credit = Money.D(rg.MinorTaxCredits[ageIdx]); if (h.MinorAge == 0) w.Add($"{h.Name}: δεν δηλώθηκε ηλικία ανηλίκου – χρησιμοποιήθηκε η μείωση για ηλικία έως 13 ετών."); }
                var ag = AgriCalc(h, cat, death, rg, key, share, true, w);
                if (ag.Base > 0m) baseAmt = Math.Max(0m, baseAmt - ag.Base);
                if (ag.CreditMultiplier > 1.0 && !isMinorChild && rg.TaxCredit.Count > 0) credit = Math.Max(credit, Money.D(rg.TaxCredit.GetValueOrDefault(cat)) * Money.D(ag.CreditMultiplier));
                tax = Scale(rg.Scales[key], Math.Max(0m, baseAmt - fhEx - extraDed)) + autoTax;
                if (credit > 0m) { decimal before = tax; tax = Math.Max(0m, tax - credit); w.Add($"{h.Name}: μείωση φόρου (tax credit) {Math.Min(credit, before):N2} € (καθεστώς {rg.Id})."); }
                if (extraDed > 0m) w.Add($"{h.Name}: πρόσθετο αφορολόγητο {extraDed:N2} € ({(isMinorChild ? "ανήλικο τέκνο" : "αναπηρία ≥67%")}).");
                bool minorApplied = false;
                if (rg.MinorLimit60 > 0 && h.Relation == "child_minor")
                {   // μείωση φόρου ανηλίκων τέκνων του κληρονομουμένου: 60% έως το όριο1, 30% έως το όριο2
                    decimal pctM = share <= Money.D(rg.MinorLimit60) ? 0.60m : share <= Money.D(rg.MinorLimit30) ? 0.30m : 0m;
                    if (pctM > 0) { tax = Money.R(tax * (1 - pctM)); minorApplied = true; w.Add($"{h.Name}: μείωση φόρου {pctM:P0} ανηλίκου τέκνου (όρια {rg.MinorLimit60:N0}/{rg.MinorLimit30:N0} €)."); }
                }
                if (h.Disabled67 && rg.DisabilityDeductions.Count == 0 && rg.TaxCredit.Count == 0)
                {
                    // άρθρο 79 παρ.2–3: μείωση 10% του φόρου· αν συντρέχει και η απαλλαγή του άρθρου 76, ισχύει ο μικρότερος φόρος
                    bool cOverride = cat == "C" && rg.DisabilityPctC >= 0;
                    decimal dPct = Money.D(cOverride ? rg.DisabilityPctC : rg.DisabilityPct >= 0 ? rg.DisabilityPct : R.InheritanceTax.FirstHome.DisabilityReductionPct) / 100m, full = Scale(rg.Scales[key], baseAmt) + autoTax;
                    double lim = cOverride ? rg.DisabilityLimitC : rg.DisabilityLimit;
                    decimal reduced = lim > 0 ? Money.R(full - Scale(rg.Scales[key], Math.Min(baseAmt, Money.D(lim))) * dPct) : Money.R(full * (1 - dPct));
                    if (reduced < tax || (fhEx == 0m && !minorApplied)) tax = reduced;
                }
                if (h.Disabled67 && rg.TaxCredit.Count > 0 && rg.DisabilityTaxCredit.Count == 0) w.Add($"{h.Name}: η πρόσθετη απαλλαγή αναπηρίας ≥67% της περιόδου {rg.Id} δεν υπολογίζεται.");
                if (fhEx > 0) w.Add($"{h.Name}: ειδική απαλλαγή πρώτης κατοικίας {fhEx:N2} € (όριο {FirstHomeCap(h, death):N2} €) – οι προϋποθέσεις δεν ελέγχονται.");
            }
            if (h.FullyExempt) { tax = 0m; w.Add($"{h.Name}: πλήρης απαλλαγή άρθρου 75 ΚΦΠ – οι προϋποθέσεις δεν ελέγχονται."); }
            decimal late = monthsLateFiling > 0 ? Money.R(tax * Money.D(R.InheritanceTax.LateFilingInterestPerMonthPct) / 100m * monthsLateFiling + Money.D(R.InheritanceTax.LateFilingFineEur)) : 0m;
            res.Add(new HeirResult(h.Name, h.Relation != "" ? catIn : h.Category, share, Math.Max(0m, share - h.OtherExemption), tax, late));
        }
        w.Add("Ενδεικτικός υπολογισμός. Η ειδική απαλλαγή πρώτης κατοικίας εφαρμόζεται μόνο αν δηλωθεί ανά κληρονόμο· δεν περιλαμβάνονται ειδικά αφορολόγητα, μη εισηγμένες μετοχές, αυτοτελής φορολόγηση, δωρεές/προίκες προηγούμενων ετών. Η κληρονομική μερίδα (νόμιμη/εξ αδιαθέτου) δεν υπολογίζεται αυτόματα· εισάγεται από εσάς.");
        return new InheritanceResult(rg.Id, re, other + shares, debts, net, res, res.Sum(r => r.Tax), w);
    }
}
