using EnfiaPro.Models;
namespace EnfiaPro.Services;

public record ResidenceInput(decimal ZonePrice, decimal MainArea, decimal AuxArea, int Floor, double CommercialityCoef, Frontage Frontage, int AgeYears,
    bool Preserved = false, bool Expropriable = false, bool Unfinished = false, double OwnershipPct = 100);
public enum PlotCondition { Normal, NotBuildableNoFix, NotBuildableFixable, Expropriable, BuildingSuspended }
/// Σ.Ο.: συντελεστής οικοπέδου, StartPrice: συνολική τιμή εκκίνησης (€/τ.μ.) – και τα δύο από τους πίνακες Α.Π.Α.Α.· Sao: συντελεστής αξιοποίησης οικοπέδου
public record PlotInput(double PlotCoef, decimal StartPrice, decimal PlotArea, Frontage Frontage, PlotCondition Condition, double Sao, decimal BuiltArea, double OwnershipPct = 100);
public record ResidenceValueResult(decimal Value, List<string> Steps);

/// Φορολογητέα (αντικειμενική) αξία κατοικίας/διαμερίσματος/μονοκατοικίας εντός συστήματος Α.Π.Α.Α. (ΚΦΠ άρθρο 6 παρ.8.1). Ενδεικτική εκτίμηση – η επίσημη τιμή είναι της ΑΑΔΕ.
public class ResidenceValueService
{
    readonly Rules R; public ResidenceValueService(Rules r) { R = r; }

    public ResidenceValueResult Calculate(ResidenceInput i)
    {
        var v = R.ResidenceValue; var st = new List<string>();
        if (v.Floor.Count == 0) throw new InvalidOperationException("Λείπουν οι συντελεστές αξίας κατοικίας από τη βάση κανόνων.");
        decimal fr = Money.D(i.Frontage switch { Frontage.None => v.FrontageNone, Frontage.One => v.FrontageOne, _ => v.FrontageTwoPlus });
        var row = v.Floor.Where(f => i.CommercialityCoef >= f.MinSe).Last();
        int idx = i.Floor < 0 ? 0 : Math.Min(i.Floor, 6) + 1;   // 0 υπόγειο, 1 ισόγειο, 2 = 1ος … 7 = 6ος και άνω
        decimal fl = Money.D(row.Coef[Math.Min(idx, row.Coef.Count - 1)]);
        decimal ar = Money.D((v.Area.FirstOrDefault(b => (double)i.MainArea <= b.UpTo) ?? v.Area.Last()).Rate);
        decimal ag = Money.D((v.Age.FirstOrDefault(b => i.AgeYears <= b.UpTo) ?? v.Age.Last()).Rate);
        decimal sp = (i.Preserved ? Money.D(v.Preserved) : 1m) * (i.Expropriable ? Money.D(v.Expropriable) : 1m) * (i.Unfinished ? Money.D(v.Unfinished) : 1m);
        decimal co = i.OwnershipPct < 100 ? Money.D(v.CoOwnership) : 1m, share = Money.D(i.OwnershipPct) / 100m;
        decimal area = i.MainArea + i.AuxArea * Money.D(v.AuxAreaPct) / 100m;
        decimal val = Money.R(i.ZonePrice * area * fr * fl * ar * ag * sp * co * share);
        st.Add($"τιμή ζώνης {i.ZonePrice:N2} €/τ.μ. × επιφάνεια {area:N2} τ.μ. (κύριοι {i.MainArea:N2} + {v.AuxAreaPct}% × βοηθητικοί {i.AuxArea:N2})");
        st.Add($"× Σ.Πρόσοψης {fr} × Σ.Ορόφου {fl} (Σ.Ε. {i.CommercialityCoef:0.##}) × Σ.Επιφάνειας {ar} × Σ.Παλαιότητας {ag} ({i.AgeYears} έτη)" + (sp != 1m ? $" × Σ.Ειδ.Συνθ. {sp}" : "") + (co != 1m ? $" × Σ.Συνιδιοκτησίας {co}" : "") + $" × ποσοστό {share:P0}");
        st.Add("Δεν περιλαμβάνεται η αξία οικοπέδου (άρθρο 6 παρ.8.3). Εκτίμηση – ελέγξτε με το πιστοποιητικό αντικειμενικής αξίας της ΑΑΔΕ.");
        return new ResidenceValueResult(val, st);
    }

    /// Φορολογητέα αξία οικοπέδου (άρθρο 6 παρ.8.3). Αν υπάρχει κτίσμα, εφαρμόζεται το Σ.Π.Α.Ο. = 1 − κτισμένη/(επιφάνεια × Σ.Α.Ο.)· αρνητικό → δεν υπολογίζεται αξία οικοπέδου.
    public ResidenceValueResult Plot(PlotInput i)
    {
        var v = R.ResidenceValue; var st = new List<string>();
        decimal fr = Money.D(i.Frontage switch { Frontage.None => v.PlotFrontageNone, Frontage.One => v.PlotFrontageOne, _ => v.PlotFrontageTwoPlus });
        decimal sp = Money.D(i.Condition switch { PlotCondition.NotBuildableNoFix => v.PlotNotBuildableNoFix, PlotCondition.NotBuildableFixable => v.PlotNotBuildableFixable, PlotCondition.Expropriable => v.PlotExpropriable, PlotCondition.BuildingSuspended => v.PlotBuildingSuspended, _ => 1.0 });
        decimal spao = 1m;
        if (i.BuiltArea > 0)
        {
            decimal cap = i.PlotArea * Money.D(i.Sao);
            if (cap <= 0) { st.Add("Δεν δόθηκε Σ.Α.Ο. – δεν υπολογίστηκε αξία οικοπέδου."); return new ResidenceValueResult(0m, st); }
            spao = 1m - i.BuiltArea / cap;
            if (spao <= 0) { st.Add("Ο Σ.Α.Ο. έχει εξαντληθεί (αρνητικό αποτέλεσμα) – δεν υπολογίζεται αξία οικοπέδου (παρ.8.3.3)."); return new ResidenceValueResult(0m, st); }
        }
        decimal co = i.OwnershipPct < 100 ? Money.D(v.CoOwnership) : 1m, share = Money.D(i.OwnershipPct) / 100m;
        decimal val = Money.R(Money.D(i.PlotCoef) * i.StartPrice * fr * i.PlotArea * sp * spao * co * share);
        st.Add($"Σ.Ο. {i.PlotCoef} × τιμή εκκίνησης {i.StartPrice:N2} €/τ.μ. × Σ.Πρόσοψης {fr} × επιφάνεια {i.PlotArea:N2} τ.μ." + (sp != 1m ? $" × Σ.Ειδ.Συνθ. {sp}" : "") + (spao != 1m ? $" × Σ.Π.Α.Ο. {spao:0.####}" : "") + (co != 1m ? $" × Σ.Συνιδιοκτησίας {co}" : "") + $" × ποσοστό {share:P0}");
        return new ResidenceValueResult(val, st);
    }

    /// Αποθήκη ή γεωργικό κτίσμα (άρθρο 6 παρ.8.4). Floor: −1 υπόγειο, 0 ισόγειο, 1…6+ όροφος.
    public ResidenceValueResult Storage(ResidenceInput i)
    {
        var v = R.ResidenceValue; var st = new List<string>();
        if (v.StorageFloor.Count == 0) throw new InvalidOperationException("Λείπουν οι συντελεστές αποθήκης από τη βάση κανόνων.");
        decimal se = Money.D(i.CommercialityCoef), pos;
        if (i.Floor < 0) pos = se * Money.D(v.StorageBasement);
        else if (i.Floor == 0) pos = se * Money.D(v.StorageGround);
        else { var row = v.StorageFloor.Where(f => i.CommercialityCoef >= f.MinSe).Last(); pos = Money.D(row.Coef[Math.Min(i.Floor, 6) - 1]); }
        decimal ag = Money.D((v.StorageAge.FirstOrDefault(b => i.AgeYears <= b.UpTo) ?? v.StorageAge.Last()).Rate);
        decimal sp = (i.Preserved ? Money.D(v.Preserved) : 1m) * (i.Expropriable ? Money.D(v.Expropriable) : 1m) * (i.Unfinished ? Money.D(v.StorageUnfinished) : 1m);
        decimal co = i.OwnershipPct < 100 ? Money.D(v.CoOwnership) : 1m, share = Money.D(i.OwnershipPct) / 100m;
        decimal area = i.MainArea + i.AuxArea * Money.D(v.AuxAreaPct) / 100m;
        decimal val = Money.R(i.ZonePrice * area * pos * ag * sp * co * share);
        st.Add($"τιμή ζώνης {i.ZonePrice:N2} × επιφάνεια {area:N2} τ.μ. × Σ.Θέσης {pos:0.####} (Σ.Ε. {i.CommercialityCoef:0.##}) × Σ.Παλαιότητας {ag}" + (sp != 1m ? $" × Σ.Ειδ.Συνθ. {sp}" : "") + (co != 1m ? $" × Σ.Συνιδιοκτησίας {co}" : "") + $" × ποσοστό {share:P0}");
        return new ResidenceValueResult(val, st);
    }
}
