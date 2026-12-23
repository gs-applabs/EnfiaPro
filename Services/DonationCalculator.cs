namespace EnfiaPro.Services;

public enum DonationAsset { RealEstate, OtherAssets, MoneyViaBank, MoneyOther }
public record DonationResult(decimal Tax, decimal TaxableBase, decimal FirstHomeExempt, List<string> Notes);

/// Φόρος δωρεάς / γονικής παροχής (ΚΦΠ ν.5219/2025 άρθρα 88–98). Ενδεικτικός υπολογισμός.
public class DonationCalculator
{
    readonly Rules R; public DonationCalculator(Rules r) { R = r; }
    DonationRule d0 => R.Donation;

    /// category: "A" | "B" | "C"· priorTaxable: αξία προγενέστερων δωρεών/γονικών παροχών ίδιου δωρητή προς ίδιο δωρεοδόχο (άρθρο 91)· home: στοιχεία απαλλαγής πρώτης κατοικίας (άρθρο 96) – μόνο για RealEstate
    public DonationResult Calculate(DateTime date, string category, DonationAsset asset, decimal value, decimal priorTaxable = 0m, Heir? home = null, bool parental = false, bool otherParentDeceased = false, string relation = "")
    {
        var era = d0.Eras.FirstOrDefault(e => date.Date >= DateTime.Parse(e.From, System.Globalization.CultureInfo.InvariantCulture) && date.Date <= DateTime.Parse(e.To, System.Globalization.CultureInfo.InvariantCulture));
        if (era == null || era.Kind == "missing") throw new InvalidOperationException($"Δωρεές/γονικές παροχές {date:dd/MM/yyyy}: " + (era?.Note ?? "δεν υπάρχει καθεστώς") + " – ο υπολογισμός γίνεται πάντα με τον νόμο της ημερομηνίας, γι' αυτό δεν εφαρμόζεται ο σημερινός κανόνας.");
        if (era.Kind == "scale") return Scaled(era, date, category, asset, value, priorTaxable, home, parental, otherParentDeceased, relation);
        var inh = new InheritanceCalculator(R); var rg = inh.RegimeFor(date); var d = R.Donation; var notes = new List<string>();
        if (asset != DonationAsset.RealEstate && R.Crypto.Applies(date)) notes.Add(R.Crypto.Note);
        if (rg.Type != "progressive") throw new InvalidOperationException("Δεν υπάρχει καθεστώς φορολογίας δωρεών για την ημερομηνία αυτή.");
        decimal fhEx = 0m;
        if (asset == DonationAsset.RealEstate && home != null && home.FirstHome && home.HomeValue > 0)
        {
            fhEx = Math.Min(Math.Min(home.HomeValue, value), inh.FirstHomeCap(home, date));
            notes.Add($"Ειδική απαλλαγή πρώτης κατοικίας γονικής παροχής (άρθρο 96): {fhEx:N2} € (όριο {inh.FirstHomeCap(home, date):N2} €) – οι προϋποθέσεις του άρθρου 76 δεν ελέγχονται.");
        }
        decimal agriEx = 0m;
        if (asset == DonationAsset.RealEstate && home != null && home.AgriValue > 0m) { var agr = inh.AgriCalc(home, "A", date, null, "", value, false, notes); agriEx = Math.Min(agr.Base, Math.Max(0m, value - fhEx)); if (agriEx > 0m) notes.Add($"Γεωργική έκταση δωρεάς/γονικής παροχής: αφορολόγητο {agriEx:N2} € (ν.814/1978 άρθρο 40 παρ.4 – ανάλογη εφαρμογή· Γ΄ δεν εφαρμόζεται στις δωρεές)."); }
        decimal net = Math.Max(0m, value - fhEx - agriEx), tax;
        bool money = asset is DonationAsset.MoneyViaBank or DonationAsset.MoneyOther;
        decimal a800 = Money.D(d.CategoryAExempt), rA = Money.D(d.CategoryARatePct) / 100m;
        if (category == "A" && asset != DonationAsset.MoneyOther)
        {
            decimal total = priorTaxable + net, priorTax = Money.R(Math.Max(0m, priorTaxable - a800) * rA);
            tax = Math.Max(0m, Money.R(Math.Max(0m, total - a800) * rA) - priorTax);
            notes.Add($"Κατηγορία Α΄ (άρθρο 98 παρ.1): αφορολόγητο {a800:N0} € εφάπαξ, συντελεστής {d.CategoryARatePct}% στο υπόλοιπο" + (asset == DonationAsset.MoneyViaBank ? " (χρήματα μέσω τραπεζικού συστήματος)." : "."));
            if (priorTaxable > 0) notes.Add("Συνυπολογίστηκαν προγενέστερες δωρεές/γονικές παροχές (άρθρο 91) και εκπίπτει ο φόρος τους (άρθρο 82).");
        }
        else if (money)
        {
            decimal rate = Money.D(category == "A" ? d.MoneyRatePct["A"] : category == "B" ? d.MoneyRatePct["B"] : d.MoneyRatePct["C"]) / 100m;
            tax = Money.R(net * rate); notes.Add($"Χρηματικό ποσό (άρθρο 98 παρ.2): αυτοτελής φορολόγηση {rate:P0} για κατηγορία {category}΄.");
        }
        else
        {
            decimal total = priorTaxable + net;
            var scale = rg.Scales[category]; 
            tax = Math.Max(0m, InheritanceCalculator.ScaleTax(scale, total) - InheritanceCalculator.ScaleTax(scale, priorTaxable));
            notes.Add($"Κατηγορία {category}΄: κλίμακα άρθρου 79 (ανάλογη εφαρμογή, άρθρο 98 παρ.1).");
        }
        notes.Add("Ενδεικτικός υπολογισμός: δεν ελέγχονται ειδικές απαλλαγές (άρθρο 97), αλλοδαπός φόρος, εκπτώσεις εκτός των αναφερομένων.");
        return new DonationResult(tax, net, fhEx, notes);
    }

    /// Καθεστώτα πριν τον ΚΦΠ: κλίμακες ανά κατηγορία (ν.3634/2008 άρθρο 44 ή ν.3842/2010 άρθρο 44 → κλίμακες άρθρου 29) και αυτοτελές % για χρήματα.
    DonationResult Scaled(DonationEra era, DateTime date, string category, DonationAsset asset, decimal value, decimal prior, Heir? home, bool parental, bool deceased, string relation = "")
    {
        var inh = new InheritanceCalculator(R); var notes = new List<string> { $"Καθεστώς δωρεών {era.Id}: {era.Note}" };
        var rgE = era.ScalesRegime != "" ? R.InheritanceTax.Regimes.First(x => x.Id == era.ScalesRegime) : inh.RegimeFor(date);
        var scales = era.ScalesFromInheritance ? rgE.Scales : era.Scales;
        if (era.ScalesFromInheritance)
        {   // κατηγορία της εποχής: από τη σχέση (πριν το 1992 οι κατηγορίες Α–Ε διαφέρουν) ή από την αντιστοίχιση κατηγοριών του καθεστώτος
            category = relation != "" && rgE.RelationMap.TryGetValue(relation, out var rc) ? rc : rgE.CategoryMap.TryGetValue(category, out var mc) ? mc : category;
            if (!scales.ContainsKey(category)) throw new InvalidOperationException($"Το καθεστώς {era.Id} δεν έχει κλίμακα για την κατηγορία {category}.");
        }
        if (era.Verify) notes.Add("⚠ Καθεστώς μη πλήρως επαληθευμένο – " + era.Note);
        decimal fhEx = 0m;
        if (asset == DonationAsset.RealEstate && home is { FirstHome: true } && home.HomeValue > 0)
        { if (era.FirstHome == null && era.ScalesRegime != "") notes.Add("Η ειδική απαλλαγή πρώτης κατοικίας γονικής παροχής της περιόδου ΔΕΝ υπολογίζεται (δεν υπάρχουν επαληθευμένα ποσά).");
          else { fhEx = Math.Min(Math.Min(home.HomeValue, value), era.FirstHome != null ? InheritanceCalculator.CapFrom(era.FirstHome, home) : inh.FirstHomeCap(home, date)); notes.Add($"Απαλλαγή πρώτης κατοικίας γονικής παροχής {fhEx:N2} € – οι προϋποθέσεις δεν ελέγχονται."); } }
        decimal agriEx = 0m;
        if (asset == DonationAsset.RealEstate && home != null && home.AgriValue > 0m) { var agr = inh.AgriCalc(home, "A", date, null, "", value, false, notes); agriEx = Math.Min(agr.Base, Math.Max(0m, value - fhEx)); if (agriEx > 0m) notes.Add($"Γεωργική έκταση δωρεάς/γονικής παροχής: αφορολόγητο {agriEx:N2} € (ν.814/1978 άρθρο 40 παρ.4 – ανάλογη εφαρμογή· Γ΄ δεν εφαρμόζεται στις δωρεές)."); }
        decimal net = Math.Max(0m, value - fhEx - agriEx), tax;
        if (asset is DonationAsset.MoneyViaBank or DonationAsset.MoneyOther && era.MoneyRatePct.Count > 0)
        { tax = Money.R(net * Money.D(era.MoneyRatePct[category]) / 100m); notes.Add($"Χρηματικό ποσό: αυτοτελής φορολόγηση {era.MoneyRatePct[category]}%."); }
        else if (parental && era.ParentalAsInheritance)
        {
            // ν.3634/2008 άρθρο 44 παρ.2: η γονική παροχή φορολογείται με τις διατάξεις της κληρονομιάς (άρθρο 29 παρ.2–6, 8)
            decimal Inh(decimal amount)
            {
                if (amount <= 0m) return 0m;
                var est = asset == DonationAsset.RealEstate ? new[] { new Models.PropertyItem { Kind = Models.PropKind.Building, ObjectiveValue = (double)amount, OwnershipPct = 100 } } : Array.Empty<Models.PropertyItem>();
                return inh.Calculate(date, est, 0m, asset == DonationAsset.RealEstate ? 0m : amount, 0m, new[] { new Heir { Name = "Τέκνο", Category = category, SharePct = 100 } }).TotalTax;
            }
            tax = Math.Max(0m, Inh(prior + net) - Inh(prior));
            notes.Add($"Γονική παροχή 29.1.2008–22.4.2010 (ν.3634/2008 άρθρο 44 παρ.2): υπολογίστηκε όπως η κληρονομιά της ίδιας ημερομηνίας (ακίνητα {inh.RegimeFor(date).RealEstateRatePct.GetValueOrDefault(category)}% μετά το αφορολόγητο της κατηγορίας). Οι προγενέστερες παροχές συνυπολογίζονται ως ίδιου είδους.");
        }
        else
        {
            var sc = scales[category];
            tax = Math.Max(0m, InheritanceCalculator.ScaleTax(sc, prior + net) - InheritanceCalculator.ScaleTax(sc, prior));
            if (era.TaxCreditFromRegime && rgE.TaxCredit.Count > 0 && prior == 0m) { decimal cr = Money.D(rgE.TaxCredit.GetValueOrDefault(category)); tax = Math.Max(0m, tax - cr); notes.Add($"Μείωση φόρου (tax credit) {cr:N2} € (ν.1473/1984, όπως ίσχυε)."); }
            if (parental && era.ParentalHalfLimit > 0)
            {
                // ν.3091/2002 άρθρο 12 παρ.6–7 (ν.2961/2001 άρθρα 34 Β΄, 44 παρ.1): μισός φόρος μέχρι 90.000 € ανά γονέα (130.000 € αν ο άλλος γονέας έχει αποβιώσει)· στο όριο συνυπολογίζονται οι προγενέστερες παροχές
                decimal limit = Money.D(deceased ? era.ParentalHalfLimitOneDeceased : era.ParentalHalfLimit), room = Math.Max(0m, limit - prior), x = Math.Min(net, room);
                decimal part = Math.Max(0m, InheritanceCalculator.ScaleTax(sc, prior + x) - InheritanceCalculator.ScaleTax(sc, prior)), relief = Money.R(part / 2m);
                tax = Math.Max(0m, tax - relief);
                notes.Add($"Γονική παροχή (ν.1329/1983 άρθρο δεύτερο, όπως ίσχυε – ν.3091/2002 άρθρο 12 παρ.6–7 για 2003–2005): μισός φόρος για αξία έως {room:N0} € (όριο {limit:N0} € ανά γονέα{(deceased ? ", ο άλλος γονέας έχει αποβιώσει" : "")}) → μείωση {relief:N2} €· το υπερβάλλον φορολογείται κανονικά. Η παροχή αφορά ΕΝΑΝ γονέα· για δύο γονείς υπολογίστε χωριστά τη μερίδα του καθενός.");
            }
            else if (parental && era.Id == "2961-2001") notes.Add("Γονική παροχή 2002: η μείωση στο μισό του φόρου θεσπίστηκε από 1.1.2003 (ν.3091/2002) — για το 2002 ισχύει ο πλήρης φόρος δωρεών.");
            if (era.DisabilityPct > 0) notes.Add($"Αναπηρία ≥67%: μείωση {era.DisabilityPct}% του φόρου έως {era.DisabilityLimit:N0} € – δεν υπολογίζεται αυτόματα.");
        }
        notes.Add("Ενδεικτικός υπολογισμός: εκπτώσεις άρθρων 41/43, αλλοδαπός φόρος, ειδικές απαλλαγές δεν περιλαμβάνονται.");
        return new DonationResult(tax, net, fhEx, notes);
    }
}
