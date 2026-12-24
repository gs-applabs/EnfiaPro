using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
namespace EnfiaPro.Models;

public enum PropKind { Building, Land, Field }
public enum FloorKind { Basement, Ground1, F2_3, F4_5, F6Plus, Detached }
public enum Frontage { None, One, TwoPlus }
/// Περιορισμός χρήσης ακινήτου (άρθρο 10 παρ.2α ΚΦΠ): μείωση φόρου 30% εκτός σχεδίου, 60% εντός σχεδίου
/// Χρήση γηπέδου (άρθρο 11 Ενότητα Β΄ παρ.2β ΚΦΠ): συντελεστής χρήσης 0,1 / 0,5 / 2 / 5 / 8
public enum FieldUse { Cultivation, Forest, Pasture, Mine, Outdoor }
/// Κατοικία εντός γηπέδου: συντελεστής κατοικίας 5 (δεν εφαρμόζεται αν δεν έχετε άλλη κατοικία και η κατοικία έχει κύριους χώρους <150 τ.μ.)
public enum FieldHouse { None, WithHouse, WithHouseExempt }
public enum UseBan { None, PartialOutsidePlan, PartialInsidePlan, Full }
public enum LandClass { ArtioInside, ArtioOutside, AnartioInside, AnartioOutside }

public class Notifier : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void Set<T>(ref T f, T v, [CallerMemberName] string? n = null)
    { f = v; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n)); }
}

public partial class PropertyItem : Notifier
{
    string _d = "", _r = "", _u = "", _m = "", _c = "";
    PropKind _k; double _a, _aux, _zp, _uv, _pct = 100, _ov, _cv; int _y = 2000;
    FloorKind _fl = FloorKind.Ground1; Frontage _fr; bool _ins; LandClass _lc;
    public string Description { get => _d; set => Set(ref _d, value); }
    public PropKind Kind { get => _k; set => Set(ref _k, value); }
    public double Area { get => _a; set => Set(ref _a, value); }
    public double AuxArea { get => _aux; set => Set(ref _aux, value); }
    public double ZonePrice { get => _zp; set => Set(ref _zp, value); }
    public double UnitValue { get => _uv; set => Set(ref _uv, value); }
    public int BuildYear { get => _y; set => Set(ref _y, value); }
    public FloorKind Floor { get => _fl; set => Set(ref _fl, value); }
    public Frontage Frontage { get => _fr; set => Set(ref _fr, value); }
    public double OwnershipPct { get => _pct; set => Set(ref _pct, value); }
    public bool Insured { get => _ins; set => Set(ref _ins, value); }
    public LandClass LandClass { get => _lc; set => Set(ref _lc, value); }
    public string Region { get => _r; set => Set(ref _r, value); }
    public string Unit { get => _u; set => Set(ref _u, value); }
    public string Municipality { get => _m; set => Set(ref _m, value); }
    public string Community { get => _c; set => Set(ref _c, value); }
    public double ObjectiveValue { get => _ov; set => Set(ref _ov, value); }
    public double CommercialValue { get => _cv; set => Set(ref _cv, value); }
    bool _mr, _sv, _sv27, _unf, _ex, _spb, _agr, _cs, _lease, _bus, _vac, _zt; double _cx, _cy, _aba; UseBan _ub; FieldUse _fu; FieldHouse _fh;
    public bool IsMainResidence { get => _mr; set => Set(ref _mr, value); }
    public bool SmallVillage { get => _sv; set => Set(ref _sv, value); } // οικισμός ≤1.500 κατ. (≤1.700 σε παραμεθόριες περιοχές)
    public bool SmallVillage2027 { get => _sv27; set => Set(ref _sv27, value); } // 1.501–2.000 κατ. (1.701–2.200 παραμεθόριες): απαλλαγή από 2027
    public bool Exempt { get => _ex; set => Set(ref _ex, value); }       // απαλλαγή βάσει άρθρων 10/17 ΚΦΠ (π.χ. πληγείσες περιοχές, Δ. Σουφλίου)
    public double FieldBaseValue { get => _aba; set => Set(ref _aba, value); }     // ελάχιστη Αρχική Βασική Αξία (Α.Β.Α.) €/τ.μ. Δημοτικής Ενότητας (αποφάσεις ΥΠΕΘΟ άρθρου 5)
    public FieldUse FieldUsage { get => _fu; set => Set(ref _fu, value); }
    public FieldHouse HouseOnField { get => _fh; set => Set(ref _fh, value); }
    public bool SpecialBuilding { get => _spb; set => Set(ref _spb, value); }   // ειδικό κτήριο (βιομηχανικό, ξενοδοχείο, νοσοκομείο κ.λπ. – άρθρο 11 Ενότητα Α΄ παρ.1γ): απομείωση επιφάνειας, Σ.Ε.Κ. 0,5
    public bool AgriculturalUse { get => _agr; set => Set(ref _agr, value); }     // ειδικό κτήριο αγροτικής χρήσης: Σ.Ε.Κ. και Σ.Β.Χ. = 0 (άρθρο 11 Ενότητα Α΄ παρ.2θ)
    public bool ZoneTransition { get => _zt; set => Set(ref _zt, value); }       // μεταβατική κατάταξη ζωνών 2→1 και 3→2 (ΕΝΦΙΑ 2022–2024, ν.4916/2022 άρθρο 43)
    public bool VacantUnpowered { get => _vac; set => Set(ref _vac, value); }     // κενό και μη ηλεκτροδοτούμενο όλο το προηγούμενο έτος – μείωση 20% στον ΕΝΦΙΑ 2014–2015 (άρθρο 3 παρ.5 ν.4223/2013)
    public bool CreditSurcharge { get => _cs; set => Set(ref _cs, value); }       // υπόχρεος: πιστωτικό ίδρυμα / servicer / συνδεδεμένο – προσαύξηση 100% (Ενότητα ΣΤ΄, έτη 2026–2028)
    public bool LeasedSixMonths { get => _lease; set => Set(ref _lease, value); } // μισθωμένο ≥6 μήνες το προηγούμενο έτος (εξαιρεί από την προσαύξηση ΣΤ΄)
    public bool BusinessOwnUse { get => _bus; set => Set(ref _bus, value); }      // νομικό πρόσωπο: ιδιοχρησιμοποιείται για επιχειρηματική δραστηριότητα (συμπληρωματικός φόρος 1‰)
    public UseBan PartialBan { get => _ub; set => Set(ref _ub, value); }  // μερική απαγόρευση χρήσης (ρυμοτομικό, αρχαιολογικός χώρος κ.λπ.)
    public bool Unfinished { get => _unf; set => Set(ref _unf, value); }   // ημιτελές κτίσμα (συντελεστής 0,4)
    /// Έγγραφα που συνέδεσε ο χρήστης με το ακίνητο (R45-ENF-03).
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<EvidenceLink>? Evidence { get; set; }
    public double CoordX { get => _cx; set => Set(ref _cx, value); }   // ΕΓΣΑ87 E
    public double CoordY { get => _cy; set => Set(ref _cy, value); }   // ΕΓΣΑ87 N
    [JsonIgnore] public List<(double X, double Y)> TopoVertices { get; set; } = new(); // ΕΓΣΑ87 / EPSG:2100
    /// Μορφή αποθήκευσης των κορυφών στο αρχείο .enfia ([[X,Y],…]).
    [JsonPropertyName("topoPoints")]
    public List<double[]> TopoPoints
    {
        get => TopoVertices.Select(v => new[] { v.X, v.Y }).ToList();
        set => TopoVertices = (value ?? new()).Where(a => a.Length >= 2).Select(a => (a[0], a[1])).ToList();
    }
}

/// Σύνδεση ακινήτου με σελίδα εγγράφου του χρήστη. Κρατά διαδρομή και αποτύπωμα, όχι αντίγραφο του αρχείου.
public class EvidenceLink
{
    public string Path { get; set; } = "";
    public int Page { get; set; }                 // 0 = όλο το έγγραφο
    public string Note { get; set; } = "";
    public string Sha256 { get; set; } = "";
    public string LinkedAt { get; set; } = "";
}

public record PropertyResult(string Description, decimal Value, decimal MainTax, decimal AdditionalTax, List<string> Notes);
public record EnfiaResult(List<PropertyResult> Items, decimal TotalValue, decimal MainTax, decimal AdditionalTax,
    decimal DiscountPct, decimal SurchargePct, decimal Insurance, decimal Final, List<string> Warnings, List<string>? Steps = null, decimal LowIncomePct = 0);

/// Στοιχεία νοικοκυριού για τις μειώσεις χαμηλού εισοδήματος (άρθρο 13 ΚΦΠ). Provided=false → δεν υπολογίζεται μείωση.
public class HouseholdInfo
{
    public int EntityKind { get; set; }             // 0 φυσικό πρόσωπο, 1 νομικό πρόσωπο/οντότητα (συμπληρωματικός φόρος), 2 μη κερδοσκοπικό Ν.Π.Δ.Δ./Ν.Π.Ι.Δ. (3,5‰)
    public bool Provided { get; set; }
    public decimal FamilyIncome { get; set; }       // συνολικό φορολογητέο οικογενειακό εισόδημα τελευταίου φορολογικού έτους
    public bool Married { get; set; }               // έγγαμος ή μέρος συμφώνου συμβίωσης
    public int Children { get; set; }               // εξαρτώμενα τέκνα
    public int OtherDependents { get; set; }        // λοιπά εξαρτώμενα μέλη
    public bool Disability80 { get; set; }          // αναπηρία ≥80% σε μέλος της οικογένειας
    public bool TaxResident { get; set; } = true;   // όλοι φορολογικοί κάτοικοι Ελλάδας
}
