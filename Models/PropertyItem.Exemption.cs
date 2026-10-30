namespace EnfiaPro.Models;

// Απαλλαγές ΕΝΦΙΑ ανά περιοχή/καταστροφή και διατηρητέα/μνημεία (βλ. Data\rules.json: enfiaExemptions, heritageRule).
public partial class PropertyItem
{
    string _ExemptionProgram = ""; public string ExemptionProgram { get => _ExemptionProgram; set => Set(ref _ExemptionProgram, value ?? ""); }   // id από rules.enfiaExemptions
    int _DisasterYear; public int DisasterYear { get => _DisasterYear; set => Set(ref _DisasterYear, value); }                                        // έτος καταστροφής (πρόγραμμα kfp_disaster)
    string _Heritage = ""; public string Heritage { get => _Heritage; set => Set(ref _Heritage, value ?? ""); }                                      // "" | "monument100" | "preserved1940"
}
