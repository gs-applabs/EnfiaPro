using System.IO;
using System.Text;
using EnfiaPro.Models;
namespace EnfiaPro.Services;

public static class E9Draft
{
    /// Προσχέδιο Ε9 (CSV). ΔΕΝ είναι επίσημο αρχείο υποβολής – η υποβολή γίνεται μέσω myPROPERTY/Ε9 στο myAADE.
    public static void Export(string path, IEnumerable<PropertyItem> props, string owner, string afm)
    {
        var sb = new StringBuilder("ΑΦΜ;Ιδιοκτήτης;Περιγραφή;Είδος;Εμβαδόν;Βοηθ.χώροι;Έτος;Όροφος;Ποσοστό%;Τιμή ζώνης;Αντικ.αξία;Εμπορική αξία;Ασφαλισμένο;Ελεγχόμενο ΕΓΣΑ87\n");
        foreach (var p in props)
            sb.AppendLine($"{afm};{owner};{p.Description};{p.Kind};{p.Area:F2};{p.AuxArea:F2};{p.BuildYear};{p.Floor};{p.OwnershipPct};{p.ZonePrice};{p.ObjectiveValue:F2};{p.CommercialValue:F2};{p.Insured};{p.TopoVertices.Count}κορυφές");
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
    }
}
