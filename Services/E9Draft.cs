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
        value=NeutralizeSpreadsheetText(value);
        return "\""+value.Replace("\"","\"\"")+"\"";
    }
    // Shared only by the spreadsheet-bound text exports. Do not modify the
    // stored property, original identifier or actual calculation inputs.
    internal static string NeutralizeSpreadsheetText(string value)
    {
        var first=value.TrimStart();
        if(value.Length>0&&(value[0] is '\t' or '\r' or '\n' ||
            first.Length>0&&first[0] is '=' or '+' or '-' or '@' or '＝' or '＋' or '－' or '＠'))
            return "'"+value;
        return value;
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
        // Stage beside the explicitly chosen destination. A failed write
        // must not truncate an earlier export. Only the final move replaces it.
        var target=Path.GetFullPath(path);
        var temp=Path.Combine(Path.GetDirectoryName(target)!, $".enfia-e9-{Guid.NewGuid():N}.tmp");
        bool created=false;
        try
        {
            using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                created=true;
                using(var writer=new StreamWriter(stream,new UTF8Encoding(true),1024,leaveOpen:true))
                    writer.Write(sb.ToString());
                stream.Flush(flushToDisk:true);
            }
            File.Move(temp,target,overwrite:true);
        }
        finally
        {
            if(created&&File.Exists(temp))File.Delete(temp);
        }
    }
}
