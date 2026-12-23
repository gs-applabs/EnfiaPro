using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
namespace EnfiaPro.Services;

public class Band { public double UpTo { get; set; } public double Rate { get; set; } }
public class AgeC { public int MaxAgeYears { get; set; } public double Coef { get; set; } }
public class AreaC { public double UpToSqm { get; set; } public double Coef { get; set; } }
public class PctBand { public double UpTo { get; set; } public double Pct { get; set; } public bool Verify { get; set; } }
public class Marg { public double UpTo { get; set; } public double RatePct { get; set; } }
public class AddTax { public double Threshold { get; set; } public double MinTotalValue { get; set; } public List<Marg> Marginal { get; set; } = new(); }
public class FineStep { public double MinPct { get; set; } public double MaxPct { get; set; } public double FinePct { get; set; } }
public class Pen
{
    public double LateInterestPerMonthPct { get; set; } public double LateE9FineEur { get; set; } public double InaccurateE9FineEur { get; set; }
    public double InaccurateE9FinePctOfDifference { get; set; }
    public List<FineStep> InaccurateScale { get; set; } = new();
    public double DigitalFeePct { get; set; }
    public int AmnestyToYear { get; set; } public string AmnestyNote { get; set; } = "";
    public int E9DeadlineMonth { get; set; } = 1; public int E9DeadlineDay { get; set; } = 31;
    public bool Verify { get; set; } public bool InterestVerify { get; set; }
}
public class Change { public string Date { get; set; } = ""; public string Text { get; set; } = ""; }

public class Rules
{
    public List<E9Form> E9Forms { get; set; } = new();
    public int EnfiaValidFromYear { get; set; } = 2026;
    public string EnfiaYearNote { get; set; } = "";
    public string Version { get; set; } = ""; public string UpdatedAt { get; set; } = "";
    public List<string> Sources { get; set; } = new();
    public List<Band> BaseTaxBuildings { get; set; } = new();
    public List<AgeC> AgeCoefficients { get; set; } = new();
    public Dictionary<string, double> FloorCoefficients { get; set; } = new();
    public Dictionary<string, double> FrontageCoefficients { get; set; } = new();
    public double AuxiliarySpaceFactor { get; set; }
    public List<AreaC> AreaCoefficients { get; set; } = new();
    public List<Band> LandBase { get; set; } = new();
    public bool LandBaseVerify { get; set; }
    public AgeSpecialRule AgeSpecial { get; set; } = new();
    public double UnfinishedBuildingFactor { get; set; } = 1;
    public List<PctBand> DiscountByTotalValue { get; set; } = new();
    public List<PctBand> SurchargeByTotalValue { get; set; } = new();
    public AddTax AdditionalTaxPerProperty { get; set; } = new();
    public Dictionary<string, double> InsuranceDiscountPct { get; set; } = new();
    public Pen Penalties { get; set; } = new();
    public List<Change> Changelog { get; set; } = new();
    public InhTax InheritanceTax { get; set; } = new();
    public SmallVillageRule SmallVillage { get; set; } = new();
    public DatedNote Crypto { get; set; } = new();
    public TxTax TransactionTax { get; set; } = new();
    public UsufructRule Usufruct { get; set; } = new();
    public LawWatchRule LawWatch { get; set; } = new();
    public LowIncomeRule LowIncome { get; set; } = new();
    public UseBanRule UseBan { get; set; } = new();
    public DonationRule Donation { get; set; } = new();
    public FieldTaxRule FieldTax { get; set; } = new();
    public SpecialBuildingRule SpecialBuilding { get; set; } = new();
    public ResidenceValueRule ResidenceValue { get; set; } = new();
    public CreditSurchargeRule CreditSurcharge { get; set; } = new();
    public SupplementaryRule Supplementary { get; set; } = new();
    public List<EnfiaEra> EnfiaEras { get; set; } = new();
    public ZoneTransitionRule ZoneTransition { get; set; } = new();
    public VatRule Vat { get; set; } = new();
    public ObjectiveValuesRule ObjectiveValues { get; set; } = new();
    public List<EnfiaExemption> EnfiaExemptions { get; set; } = new();
    public AgriInheritanceRule AgriInheritance { get; set; } = new();   // γεωργικά αφορολόγητα κληρονομιών 1992–2004 (ν.814/1978 άρθρο 40, ν.2065/1992, ν.2520/1997, ν.2873/2000, ν.2961/2001 άρθρο 26)
    public HeritageRule HeritageRule { get; set; } = new();
    /// Περίοδος του παλαιού καθεστώτος ΕΝΦΙΑ (2014–2021) για το έτος· null = ισχύον καθεστώς (ν.4916/2022, από 2022, και ΚΦΠ από 2026).
    public EnfiaEra? EraFor(int year) => EnfiaEras.FirstOrDefault(e => year >= e.FromYear && year <= e.ToYear);
}
public class ZoneTransitionRule { public int FromYear { get; set; } = 2022; public int ToYear { get; set; } = 2024; public double MaxAboveEur { get; set; } = 50; public string Note { get; set; } = ""; }
public class EnfiaLegal { public double GeneralPerMille { get; set; } public double NonProfitPerMille { get; set; } public double BusinessOwnUsePerMille { get; set; } }
public class EnfiaEra
{
    public string Id { get; set; } = ""; public int FromYear { get; set; } public int ToYear { get; set; }
    public string Law { get; set; } = ""; public string Note { get; set; } = "";
    public List<Band> BaseTaxBuildings { get; set; } = new();
    public List<Band> LandBase { get; set; } = new();
    public List<Marg> Supplementary { get; set; } = new();          // συμπληρωματικός φόρος φυσικών προσώπων (κλιμακωτά, ανά κλιμάκιο)
    public List<PctBand> DiscountByTotalValue { get; set; } = new();
    public EnfiaLegal Legal { get; set; } = new();
    public double VacantReductionPct { get; set; }                   // μείωση ΕΝΦΙΑ κενών/μη ηλεκτροδοτούμενων κατοικιών (2014–2015)
}
public class AgeFraction { public int OverAge { get; set; } public double Fraction { get; set; } }
public class UsufructRule
{
    public bool Verify { get; set; } public string Note { get; set; } = "";
    public List<AgeFraction> LifeScale { get; set; } = new();
    public double TermFractionPerYear { get; set; } public double TermMaxFraction { get; set; }
}
public class Regime
{
    public string Id { get; set; } = ""; public string From { get; set; } = ""; public string To { get; set; } = "";
    public string Type { get; set; } = "missing"; public bool Verify { get; set; }
    public string? SpouseMinorExemptionFrom { get; set; }
    public Dictionary<string, string> CategoryMap { get; set; } = new();      // αντιστοίχιση κατηγοριών εφαρμογής → κατηγορίες του καθεστώτος (π.χ. 2002: C→D, B2→C)
    public double DisabilityPct { get; set; } = -1;                           // μείωση φόρου λόγω αναπηρίας ≥67% (%)· −1 = γενική τιμή (10%)
    public double DisabilityLimit { get; set; }                               // 0 = σε όλο τον φόρο· αλλιώς μόνο στον φόρο που αναλογεί σε αξία μέχρι το όριο (€)
    public double DisabilityFlat { get; set; }                                // σταθερή μείωση φόρου € (ν.3634/2008: 2.000 € για Α/Β)
    public double UnlistedSharesRateA { get; set; }                           // ν.3634/2008: μη εισηγμένες μετοχές Α΄ %
    public double UnlistedSharesRateB { get; set; }
    public string Law { get; set; } = "";
    public bool FirstHomeSupported { get; set; } = true;
    public List<DatedFirstHome> FirstHomeEras { get; set; } = new();          // ποσά απαλλαγής πρώτης κατοικίας που αλλάζουν μέσα στο καθεστώς (ανά ημερομηνία θανάτου)
    /// Κανόνας απαλλαγής πρώτης κατοικίας για την ημερομηνία (null = δεν υπάρχει υλοποίηση για την ημερομηνία).
    public FirstHomeRule? FirstHomeAt(DateTime d)
    {
        if (FirstHomeEras.Count == 0) return FirstHome;
        return FirstHomeEras.Where(e => DateTime.Parse(e.From, System.Globalization.CultureInfo.InvariantCulture) <= d).OrderBy(e => e.From).LastOrDefault();
    }
    public bool FirstHomeAvailable(DateTime d) => FirstHomeSupported && (FirstHomeEras.Count == 0 || FirstHomeAt(d) != null);
    public FirstHomeRule? FirstHome { get; set; }                             // ποσά απαλλαγής πρώτης κατοικίας της περιόδου (αν διαφέρουν από τα ισχύοντα)
    public double SpouseMinorExemption { get; set; }                          // αφορολόγητο σύζυγου/ανηλίκων σε καθεστώτα αυτοτελούς φορολόγησης (ν.3634/2008: 300.000 €)
    public Dictionary<string, double> MoneyRatePct { get; set; } = new();       // ν.3815/2010 παρ.4: χρηματικά ποσά αυτοτελώς (Α΄ 10%, Β΄ 20%)
    public double MinorLimit60 { get; set; } public double MinorLimit30 { get; set; }   // μείωση φόρου ανηλίκων τέκνων: 60% έως όριο1, 30% έως όριο2 (€)
    public bool AutonomousShares { get; set; }                                // ν.3815/2010: μετοχές αυτοτελώς εντός προοδευτικής κλίμακας
    public double DisabilityPctC { get; set; } = -1; public double DisabilityLimitC { get; set; }   // ειδική μείωση αναπηρίας Γ΄ κατηγορίας (ν.3815/2010: 60% έως 165.000 €)
    public Dictionary<string, List<Marg>> Scales { get; set; } = new();
    public Dictionary<string, double> Exempt { get; set; } = new();
    public Dictionary<string, double> RealEstateRatePct { get; set; } = new();
    public Dictionary<string, double> ListedSharesRatePct { get; set; } = new();
    public Dictionary<string, double> OtherRatePct { get; set; } = new();
    public Dictionary<string, string> RelationMap { get; set; } = new();           // σχέση → κατηγορία του καθεστώτος (πριν το 1992: οι κατηγορίες Α–Ε δεν ακολουθούν τη σημερινή κατάταξη)
    public Dictionary<string, double> TaxCredit { get; set; } = new();             // 1984–1990: μείωση φόρου (tax credit) σε € ανά κατηγορία
    public Dictionary<string, double> DisabilityTaxCredit { get; set; } = new();   // 1984–1990: μείωση φόρου αναπήρων ≥67% (αντί του tax credit της κατηγορίας) σε € ανά κατηγορία
    public List<double> MinorTaxCredits { get; set; } = new();                     // 1984–1990: μείωση φόρου ανηλίκων τέκνων ανά ηλικία (≤13, 14, 15, 16, 17, 18) σε €
    public List<double> MinorDeductions { get; set; } = new();                     // 1990–1991: αφαίρεση από την αξία μερίδας ανηλίκων τέκνων ανά ηλικία σε €
    public Dictionary<string, double> DisabilityDeductions { get; set; } = new();  // 1990–1991: πρόσθετο αφορολόγητο αναπήρων ≥67% ανά κατηγορία σε €
    public string Note { get; set; } = "";
    public bool Covers(DateTime d) => d.Date >= DateTime.Parse(From, System.Globalization.CultureInfo.InvariantCulture)
                                   && d.Date <= DateTime.Parse(To, System.Globalization.CultureInfo.InvariantCulture);
}
public class InhTax
{
    public List<Regime> Regimes { get; set; } = new();
    public string PropertyValueRule { get; set; } = "max(objective,commercial)";
    public double LateFilingInterestPerMonthPct { get; set; }
    public double LateFilingFineEur { get; set; }
    public FirstHomeRule FirstHome { get; set; } = new();
}
public class DatedFirstHome : FirstHomeRule { public string From { get; set; } = ""; public string Note { get; set; } = ""; }
public class FirstHomeRule
{
    public bool Verify { get; set; }
    public double HouseSingle { get; set; } public double HouseMarried { get; set; } public double HouseChildFirstTwo { get; set; } public double HouseChildThirdPlus { get; set; }
    public double PlotSingle { get; set; } public double PlotMarried { get; set; } public double PlotChildFirstTwo { get; set; } public double PlotChildThirdPlus { get; set; }
    public double DisabilityPctForReduction { get; set; } public double DisabilityReductionPct { get; set; }
}

public class AgeSpecialRule { public int BuiltBeforeYear { get; set; } public double BuiltBeforeYearCoef { get; set; } = 1; public int OlderThanYears { get; set; } = 1000; public double OlderThanYearsCoef { get; set; } = 1; }
/// Σημείωση που εμφανίζεται για γεγονότα από την ημερομηνία From και μετά.
public class DatedNote
{
    public string From { get; set; } = ""; public string Note { get; set; } = "";
    public bool Applies(DateTime date) => Note != "" && DateTime.TryParse(From, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var f) && date >= f;
}

public class SmallVillageRule
{
    public double DiscountPct { get; set; } public int ReductionYear { get; set; } public int FullExemptionFromYear { get; set; } = 9999;
    public double MaxResidenceValue { get; set; } public int MaxPopulation { get; set; } public int BorderMaxPopulation { get; set; } public bool Verify { get; set; }
    /// Όρια πληθυσμού για την πλήρη απαλλαγή (από FullExemptionFromYear), αν διαφέρουν από της μείωσης.
    public int MaxPopulationFromExemption { get; set; } public int BorderMaxPopulationFromExemption { get; set; }
}

public class FloorSe { public double MinSe { get; set; } public List<double> Coef { get; set; } = new(); }   // Coef: υπόγειο, ισόγειο, 1ος … 5ος, 6ος+
public class ResidenceValueRule
{
    public List<FloorSe> Floor { get; set; } = new();
    public List<Band> Area { get; set; } = new();              // UpTo = ανώτατο (συμπεριλαμβανόμενο) εμβαδόν κυρίων χώρων → Σ. Επιφάνειας
    public List<Band> Age { get; set; } = new();               // UpTo = ανώτατη (συμπεριλαμβανόμενη) παλαιότητα σε έτη → Σ. Παλαιότητας
    public double FrontageNone { get; set; } = 0.80;
    public double FrontageOne { get; set; } = 1.00;
    public double FrontageTwoPlus { get; set; } = 1.05;
    public double Preserved { get; set; } = 0.80;
    public double Expropriable { get; set; } = 0.75;
    public double Unfinished { get; set; } = 0.40;
    public double CoOwnership { get; set; } = 0.90;
    public List<FloorSe> StorageFloor { get; set; } = new();     // Coef: 1ος … 5ος, 6ος+
    public double StorageGround { get; set; } = 0.30;
    public double StorageBasement { get; set; } = 0.15;
    public List<Band> StorageAge { get; set; } = new();
    public double StorageUnfinished { get; set; } = 0.80;
    public double PlotFrontageNone { get; set; } = 0.80;
    public double PlotFrontageOne { get; set; } = 1.00;
    public double PlotFrontageTwoPlus { get; set; } = 1.08;
    public double PlotNotBuildableNoFix { get; set; } = 0.60;
    public double PlotNotBuildableFixable { get; set; } = 0.80;
    public double PlotExpropriable { get; set; } = 0.80;
    public double PlotBuildingSuspended { get; set; } = 0.90;
    public double AuxAreaPct { get; set; } = 20;
    public string ValidFrom { get; set; } = "2025-07-18";
    public string Note { get; set; } = "";
}

public class SupplementaryRule { public double RatePerMille { get; set; } = 5.5; public double BusinessRatePerMille { get; set; } = 1; public double NonProfitRatePerMille { get; set; } = 3.5; public string Note { get; set; } = ""; }

public class CreditSurchargeRule { public double Pct { get; set; } = 100; public int FromYear { get; set; } = 2026; public int ToYear { get; set; } = 2028; public string Note { get; set; } = ""; }

public class SpecialBuildingRule { public double Coef { get; set; } = 0.5; public List<Band> AreaReduction { get; set; } = new(); public string Note { get; set; } = ""; }

public class FieldTaxRule
{
    public double BaseRatePerSqm { get; set; } = 0.001;
    public List<Band> PositionCoef { get; set; } = new();     // UpTo = ανώτατη (αποκλειστική) Α.Β.Α., Rate = Σ.Θ.
    public Dictionary<string, double> UseCoef { get; set; } = new();
    public double IrrigationCoef { get; set; } = 1.1;
    public double ExpropriationCoef { get; set; } = 0.75;
    public double HouseCoef { get; set; } = 5;
    public double HouseMaxAreaSqm { get; set; } = 10000;
    public string Note { get; set; } = "";
}

public class DonationEra { public string Id { get; set; } = ""; public string From { get; set; } = ""; public string To { get; set; } = ""; public string Kind { get; set; } = "missing"; public Dictionary<string, List<Marg>> Scales { get; set; } = new(); public Dictionary<string, double> MoneyRatePct { get; set; } = new(); public double DisabilityPct { get; set; } public double DisabilityLimit { get; set; } public bool ScalesFromInheritance { get; set; } public double ParentalHalfLimit { get; set; } public double ParentalHalfLimitOneDeceased { get; set; } public bool ParentalAsInheritance { get; set; } public string ScalesRegime { get; set; } = ""; public bool TaxCreditFromRegime { get; set; } public FirstHomeRule? FirstHome { get; set; } public bool Verify { get; set; } public string Note { get; set; } = ""; }
/// Απαλλαγή ΕΝΦΙΑ ανά περιοχή/φυσική καταστροφή: ισχύει για τα έτη της λίστας (Years: επαληθευμένα από νόμο· UnverifiedYears: παρατάσεις από δευτερογενείς πηγές).
public class EnfiaExemption { public string Id { get; set; } = ""; public string Label { get; set; } = ""; public List<int> Years { get; set; } = new(); public List<int> UnverifiedYears { get; set; } = new(); public bool Dynamic { get; set; } public string Law { get; set; } = ""; public string Needs { get; set; } = ""; public bool Verified { get; set; } }
public class HeritageRule { public int FirstYearMonument100 { get; set; } = 2016; public int FirstYearPreserved1940 { get; set; } = 2022; public string Law { get; set; } = ""; public string Note { get; set; } = ""; }
public class ObjectiveValuesRule { public int ValidUntilYear { get; set; } = 2026; public bool Verify { get; set; } public string Note { get; set; } = ""; }
public class VatEra { public string From { get; set; } = ""; public string To { get; set; } = ""; public double RatePct { get; set; } }
public class VatSuspension { public string From { get; set; } = ""; public string To { get; set; } = ""; public string Law { get; set; } = ""; }
public class VatRule { public string PermitFrom { get; set; } = "2006-01-01"; public List<VatEra> Eras { get; set; } = new(); public VatSuspension Suspension { get; set; } = new(); public string Note { get; set; } = ""; }

public class DonationRule { public List<DonationEra> Eras { get; set; } = new(); public string FromDate { get; set; } = "2025-07-18"; public double CategoryAExempt { get; set; } = 800000; public double CategoryARatePct { get; set; } = 10; public Dictionary<string, double> MoneyRatePct { get; set; } = new() { ["A"] = 10, ["B"] = 20, ["C"] = 40 }; public string Note { get; set; } = ""; }

public class E9Form { public int FromYear { get; set; } public int ToYear { get; set; } public string Decision { get; set; } = ""; public bool Implemented { get; set; } public string Note { get; set; } = ""; }

public class UseBanRule { public double OutsidePlanPct { get; set; } = 30; public double InsidePlanPct { get; set; } = 60; public int SurchargeExcludesFromYear { get; set; } = 2022; public string Note { get; set; } = ""; }

public class TxTax
{
    public string MunicipalLevyFrom { get; set; } = "0001-01-01";   // 3% υπέρ δήμων/κοινοτήτων (β.δ. 24/9–20/10/1958, ισχύς 20.10.1958)
    public double NonEuHomeRatePct { get; set; } public string NonEuHomeFrom { get; set; } = "";
    public double FmaRatePct { get; set; } public double MunicipalLevyPctOnTax { get; set; } public double OtherLevyPctOnTax { get; set; }
    public string SaleBasis { get; set; } = ""; public string AuctionBasis { get; set; } = "";
    public Dictionary<string, double> ReducedFactors { get; set; } = new();
    public TxFirstHome FirstHome { get; set; } = new();
    public string FromDate { get; set; } = "2025-07-18";
    public string RateFromDate { get; set; } = "2014-01-01";
    public List<TxRateEra> RateEras { get; set; } = new();
    public string DateNote { get; set; } = "";
}

/// Ειδική απαλλαγή ΦΜΑ για αγορά πρώτης κατοικίας/οικοπέδου (ΚΦΠ ν.5219/2025 άρθρα 40–44)
public class TxRateEra { public string From { get; set; } = ""; public string To { get; set; } = ""; public List<Marg> Tiers { get; set; } = new(); public List<Marg> AltTiers { get; set; } = new(); public string AltLabel { get; set; } = ""; public string Note { get; set; } = ""; }

/// Γεωργικά αφορολόγητα κληρονομιών ανά περίοδο (ημερομηνία θανάτου). Ποσά σε €.
public class AgriInheritanceRule { public List<AgriEra> Eras { get; set; } = new(); }
public class AgriEra
{
    public string From { get; set; } = ""; public string To { get; set; } = ""; public string Note { get; set; } = "";
    public AgriOld? Old { get; set; }          // Β.1 – αγρότες κληρονόμοι (ν.814/1978 άρθρο 40 παρ.1)
    public AgriYoung? Young { get; set; }      // Β.2 – νέοι αγρότες (ν.2520/1997 άρθρο 4)
    public double FarmerMultiple { get; set; } // Γ΄ – πρόσθετη έκπτωση = πολλαπλάσιο του αφορολόγητου (κληρονόμος ανήλικος ή αγρότης)
    public double YoungMultiple { get; set; }  // Γ΄ – κληρονόμος νέος αγρότης
    public int UseYears { get; set; }          // έτη αδιάλειπτης αγροτικής χρήσης που απαιτεί ο νόμος της περιόδου (0 = δεν ορίζεται)
    public bool CreditDouble { get; set; }     // 1984–1990: διπλασιασμός του tax credit Α΄/Β΄ κατηγορίας για αγρότες (ν.1473/1984 άρθρο 16 παρ.2, ν.1828/1989 άρθρο 23 παρ.3)
    public bool GrandchildOk { get; set; }     // από 28.1.2004 (ν.3220/2004): και εγγόνια στην απαλλαγή Β΄
}
public class AgriOld { public double ValuePerStremmaCap { get; set; } public double ExemptPerStremma { get; set; } public double TotalCap { get; set; } public double MaxStremmata { get; set; } }
public class AgriYoung { public double Pct { get; set; } public double TotalCap { get; set; } public double MaxStremmata { get; set; } }

public class TxFirstHomeEra { public string From { get; set; } = ""; public string To { get; set; } = ""; public double HomeSingle { get; set; } public double HomeMarried { get; set; } public double HomeMarriedDisabled { get; set; } public double HomeChild12 { get; set; } public double HomeChild3 { get; set; } public double PlotSingle { get; set; } public double PlotMarried { get; set; } public double PlotChild12 { get; set; } public double PlotChild3 { get; set; } public int HomeChildFirstCount { get; set; } = 2; public double HomeOutsidePct { get; set; } public double PlotOutside { get; set; } public bool OutsideMarriedOnly { get; set; } public string Note { get; set; } = ""; }

public class TxFirstHome
{
    public List<TxFirstHomeEra> Eras { get; set; } = new();
    public double HomeSingle { get; set; } = 200000;
    public double HomeMarried { get; set; } = 250000;
    public double HomeMarriedDisabled { get; set; } = 275000;
    public double HomeChild12 { get; set; } = 25000;
    public double HomeChild3 { get; set; } = 30000;
    public double PlotSingle { get; set; } = 50000;
    public double PlotMarried { get; set; } = 100000;
    public double PlotChild12 { get; set; } = 10000;
    public double PlotChild3 { get; set; } = 15000;
    public int HomeChildFirstCount { get; set; } = 2;          // πόσα παιδιά παίρνουν το «child12» (ν.1828/1989: 3)
    public double HomeOutsidePct { get; set; }                 // προσαύξηση % για κατοικία εκτός Αττικής/Θεσσαλονίκης (ν.1828/1989: 10)
    public double PlotOutside { get; set; }                    // όριο οικοπέδου εκτός Αττικής/Θεσσαλονίκης (ν.1828/1989: 1.500.000 δρχ.)
    public bool OutsideMarriedOnly { get; set; }               // οι προσαυξήσεις «εκτός Αττικής/Θεσσαλονίκης» ισχύουν μόνο για έγγαμους (1980–1989)
    public double OwnedAreaSqm { get; set; } = 70;
    public double OwnedAreaSqmDisabled { get; set; } = 90;
    public double OwnedAreaChild12 { get; set; } = 25;
    public double OwnedAreaChild3 { get; set; } = 30;
    public int MinPopulation { get; set; } = 3000;
    public int HoldYears { get; set; } = 5;
    public string Note { get; set; } = "";
}

public static class RulesRepository
{
    public static readonly string UserFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EnfiaPro", "rules.json");
    static readonly JsonSerializerOptions Opt = new() { PropertyNameCaseInsensitive = true };

    public static string BundledFile => Path.Combine(AppContext.BaseDirectory, "Data", "rules.json");
    public static string? UserFileOverride { get; set; }
    static string UserPath => UserFileOverride ?? UserFile;

    // Rule releases are year.sequence[.uN], not lexical strings (e.g. .100 > .99).
    internal static int CompareRuleVersions(string left, string right)
    {
        static (int Year, int Sequence, int Revision)? Parse(string value)
        {
            var m = System.Text.RegularExpressions.Regex.Match(value, @"\A([0-9]{1,9})\.([0-9]{1,9})(?:\.u([0-9]{1,9}))?\z");
            return m.Success ? (int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), int.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture), m.Groups[3].Success ? int.Parse(m.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture) : 0) : null;
        }
        var a = Parse(left); var b = Parse(right);
        if (a.HasValue && b.HasValue) return a.Value.CompareTo(b.Value);
        // Preserve compatibility with previously accepted custom version labels.
        return string.CompareOrdinal(left, right);
    }

    /// Ελέγχει ότι το κείμενο είναι πλήρες, μη διφορούμενο και όχι πρόχειρο αρχείο κανόνων· επιστρέφει την έκδοσή του.
    public static string ValidateRulesJson(string json)
    {
        using var doc = JsonDocument.Parse(json.TrimStart('\uFEFF'));
        return ParseActiveRules(doc.RootElement).Version;
    }

    static string VersionOf(string path)
    {
        try { return ReadActiveRules(path).Version; } catch { return ""; }
    }

    /// Ποιο αρχείο κανόνων ισχύει: του χρήστη (ενημέρωση/επεξεργασία) εκτός αν οι ενσωματωμένοι κανόνες της εγκατεστημένης έκδοσης είναι νεότεροι
    /// (έκδοση «2026.65» > «2026.64.u1»). Έτσι μια νέα έκδοση της εφαρμογής δεν μένει με παλιούς κανόνες από παλαιότερη ενημέρωση.
    public static string ActivePath()
    {
        var user = UserPath;
        if (!File.Exists(user)) return BundledFile;
        var userVersion = VersionOf(user);
        if (string.IsNullOrEmpty(userVersion)) return BundledFile;
        if (File.Exists(BundledFile) && CompareRuleVersions(VersionOf(BundledFile), userVersion) > 0) return BundledFile;
        return user;
    }

    public static Rules Load() => ReadActiveRules(ActivePath());

    private static Rules ReadActiveRules(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length is <= 0 or > MaxRulesBytes) throw new InvalidDataException("Invalid rules file size.");
        var bytes = new byte[(int)stream.Length];
        stream.ReadExactly(bytes);
        if (stream.ReadByte() != -1) throw new InvalidDataException("Rules file changed.");
        using var doc = JsonDocument.Parse(bytes.AsMemory(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0));
        return ParseActiveRules(doc.RootElement);
    }

    private static Rules ParseActiveRules(JsonElement root)
    {
        RequireUniqueJsonFields(root);
        if (root.ValueKind != JsonValueKind.Object ||
            root.EnumerateObject().Any(p => p.Name.Equals("pendingReview", StringComparison.OrdinalIgnoreCase) ||
                p.Name.Equals("draftNote", StringComparison.OrdinalIgnoreCase)))
            throw new JsonException("Editorial drafts are not active tax rules.");
        var parsed = root.Deserialize<Rules>(Opt);
        if (parsed == null || string.IsNullOrWhiteSpace(parsed.Version) || parsed.Version.Length > 80 ||
            parsed.Version.Contains("draft", StringComparison.OrdinalIgnoreCase))
            throw new JsonException("Invalid or draft rule version.");
        return parsed;
    }

    /// manifest: {"version":"2026.2","url":"https://.../rules.json","sha256":"..."}
    /// Δεν υπάρχει επίσημο API ΑΑΔΕ για συντελεστές· το manifest το συντηρεί ο φορέας μετά από έλεγχο ΦΕΚ.
    public static async Task<string> TryUpdateAsync(string manifestUrl, Rules cur)
    {
        if (!IsHttpsUrl(manifestUrl)) return "Το manifest πρέπει να είναι διεύθυνση https://. Δεν έγινε ενημέρωση.";
        using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(20) };
        return await TryUpdateCoreAsync(manifestUrl, cur, http, UserPath);
    }

    internal static async Task<string> TryUpdateCoreAsync(string manifestUrl, Rules cur, HttpClient http, string destination)
    {
        if (!IsHttpsUrl(manifestUrl)) return "Το manifest πρέπει να είναι διεύθυνση https://. Δεν έγινε ενημέρωση.";
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        try
        {
            var manifest = await ReadLimitedAsync(http, manifestUrl, MaxManifestBytes, deadline.Token);
            using var doc = JsonDocument.Parse(manifest);
            var m = doc.RootElement;
            RequireUniqueJsonFields(m);
            var ver = m.GetProperty("version").GetString();
            var rulesUrl = m.GetProperty("url").GetString();
            var sha = m.GetProperty("sha256").GetString();
            if (string.IsNullOrWhiteSpace(ver) || ver.Length > 80 || ver.Contains("draft", StringComparison.OrdinalIgnoreCase) || sha is null || sha.Length != 64 || !sha.All(Uri.IsHexDigit))
                return "Μη έγκυρο manifest. Δεν έγινε ενημέρωση.";
            if (CompareRuleVersions(ver, cur.Version) <= 0) return $"Η βάση είναι ενημερωμένη ({cur.Version}).";
            if (!IsHttpsUrl(rulesUrl)) return "Το αρχείο κανόνων του manifest πρέπει να είναι διεύθυνση https://. Δεν έγινε ενημέρωση.";
            var bytes = await ReadLimitedAsync(http, rulesUrl!, MaxRulesBytes, deadline.Token);
            if (!Convert.ToHexString(SHA256.HashData(bytes)).Equals(sha, StringComparison.OrdinalIgnoreCase))
                return "Αποτυχία ελέγχου SHA256. Δεν έγινε ενημέρωση.";
            using var rulesDoc = JsonDocument.Parse(bytes);
            RequireUniqueJsonFields(rulesDoc.RootElement);
            var parsed = ParseActiveRules(rulesDoc.RootElement);
            if (parsed == null || !string.Equals(parsed.Version, ver, StringComparison.Ordinal))
                return "Το αρχείο κανόνων δεν ταιριάζει με το manifest (έκδοση). Δεν έγινε ενημέρωση.";
            destination = Path.GetFullPath(destination);
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            // Serialize commits by cooperating instances. Recheck disk after download
            // so an older concurrent request cannot replace a newer accepted version.
            using var lease = new FileStream(destination + ".update.lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            if (File.Exists(destination))
            {
                using var previous = new FileStream(destination, FileMode.Open, FileAccess.Read, FileShare.Read);
                if (previous.Length > MaxRulesBytes) return "Η υπάρχουσα βάση υπερβαίνει το όριο. Δεν έγινε ενημέρωση.";
                using var existing = await JsonDocument.ParseAsync(previous, cancellationToken: deadline.Token);
                RequireUniqueJsonFields(existing.RootElement);
                var oldVersion = existing.RootElement.Deserialize<Rules>(Opt)?.Version;
                if (string.IsNullOrWhiteSpace(oldVersion)) return "Μη έγκυρη υπάρχουσα βάση. Δεν έγινε ενημέρωση.";
                if (CompareRuleVersions(ver, oldVersion) <= 0) return $"Η βάση είναι ενημερωμένη ({oldVersion}).";
            }
            var tmp = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    await stream.WriteAsync(bytes, deadline.Token);
                    stream.Flush(flushToDisk: true);
                }
                deadline.Token.ThrowIfCancellationRequested();
                File.Move(tmp, destination, overwrite: true);
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
            return $"Ενημερώθηκε στην έκδοση {ver}. Επανυπολογίστε.";
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or JsonException or InvalidOperationException or KeyNotFoundException or OperationCanceledException or UnauthorizedAccessException)
        {
            return "Αποτυχία ασφαλούς ενημέρωσης κανόνων. Δεν έγινε ενημέρωση.";
        }
    }

    private static void RequireUniqueJsonFields(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var property in element.EnumerateObject())
            {
                if (!names.Add(property.Name)) throw new JsonException("Ambiguous rules property.");
                RequireUniqueJsonFields(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
            foreach (var item in element.EnumerateArray()) RequireUniqueJsonFields(item);
    }

    internal const int MaxManifestBytes = 64 * 1024;
    internal static async Task<byte[]> ReadLimitedAsync(HttpClient http, string url, int maxBytes, CancellationToken ct)
    {
        if (!IsHttpsUrl(url) || maxBytes <= 0) throw new IOException("Invalid download request.");
        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode(); // redirects are not followed by the production handler
        if (response.Content.Headers.ContentLength > maxBytes) throw new IOException("Response too large");
        using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var output = new MemoryStream();
        var buffer = new byte[8192];
        int n;
        while ((n = await stream.ReadAsync(buffer.AsMemory(), ct)) != 0)
        {
            if (output.Length + n > maxBytes) throw new IOException("Response too large");
            output.Write(buffer, 0, n);
        }
        return output.ToArray();
    }

    /// Μέγιστο μέγεθος αρχείου κανόνων που δέχεται η αυτόματη ενημέρωση.
    public const int MaxRulesBytes = 10 * 1024 * 1024;

    /// Δέχεται μόνο απόλυτες διευθύνσεις https://.
    public static bool IsHttpsUrl(string? url) => Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps && !string.IsNullOrEmpty(u.Host) && string.IsNullOrEmpty(u.UserInfo);
}

public class LowIncomeStep
{
    public double Pct { get; set; } public double BaseIncome { get; set; } public double PerMember { get; set; } public double MaxAreaSqm { get; set; }
    public double ValueCapSingle { get; set; } public double ValueCapCouple { get; set; } public double ValueCapFamily { get; set; }
    public int MinChildren { get; set; } public double DisabilityPct { get; set; }
}
public class LowIncomeRule { public bool Verify { get; set; } public LowIncomeStep Reduction50 { get; set; } = new(); public LowIncomeStep Reduction100 { get; set; } = new(); }
