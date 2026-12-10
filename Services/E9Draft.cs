using System.IO;
using System.Text;
using EnfiaPro.Models;
namespace EnfiaPro.Services;

public static class E9Draft
{
    // Quote text fields and neutralize spreadsheet formula prefixes, including
    // prefixes hidden after leading whitespace. Numeric fields remain numeric.
    internal static string Text(string? value)
    {
        value??="";
        var first=value.TrimStart();
        if(first.Length>0&&first[0] is '=' or '+' or '-' or '@')value="'"+value;
        return "\""+value.Replace("\"","\"\"")+"\"";
    }
    /// Προσχέδιο Ε9 (CSV). ΔΕΝ είναι επίσημο αρχείο υποβολής – η υποβολή γίνεται μέσω myPROPERTY/Ε9 στο myAADE.
    public static void Export(string path, IEnumerable<PropertyItem> props, string owner, string afm)
    {
        var sb = new StringBuilder("ΑΦΜ;Ιδιοκτήτης;Περιγραφή;Είδος;Εμβαδόν;Βοηθ.χώροι;Έτος;Όροφος;Ποσοστό%;Τιμή ζώνης;Αντικ.αξία;Εμπορική αξία;Ασφαλισμένο;Ελεγχόμενο ΕΓΣΑ87\n");
        foreach (var p in props)
        {
            var culture=System.Globalization.CultureInfo.GetCultureInfo("el-GR");
            string N(double value)=>value.ToString("0.00",culture);
            var cells=new[]{Text(afm),Text(owner),Text(p.Description),Text(p.Kind.ToString()),N(p.Area),N(p.AuxArea),
                p.BuildYear.ToString(culture),Text(p.Floor.ToString()),N(p.OwnershipPct),p.ZonePrice.ToString(culture),
                N(p.ObjectiveValue),N(p.CommercialValue),p.Insured.ToString(),Text(p.TopoVertices.Count+"κορυφές")};
            sb.AppendLine(string.Join(";",cells));
        }
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
    }
}
