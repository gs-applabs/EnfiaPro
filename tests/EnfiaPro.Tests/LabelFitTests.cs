using System.Text.RegularExpressions;
using Xunit;
namespace EnfiaPro.Tests;

/// C8: ετικέτες με σταθερό πλάτος δεν πρέπει να κόβονται (εκτίμηση ~7,5 px ανά χαρακτήρα στο 14pt).
public class LabelFitTests
{
    static string Root() { var d = new DirectoryInfo(AppContext.BaseDirectory); while (d != null && !File.Exists(Path.Combine(d.FullName, "EnfiaPro.csproj"))) d = d.Parent; return d!.FullName; }
    [Fact] public void FixedWidthLabels_Fit()
    {
        var bad = new List<string>();
        foreach (var f in Directory.GetFiles(Root(), "*.xaml"))
            foreach (Match m in Regex.Matches(File.ReadAllText(f), "<TextBlock[^>]*>"))
            {
                var t = Regex.Match(m.Value, "Text=\"([^\"{]+)\""); var w = Regex.Match(m.Value, "[ \"]Width=\"([0-9]+)\"");
                if (t.Success && w.Success && !m.Value.Contains("TextWrapping") && t.Groups[1].Value.Length * 7.5 > int.Parse(w.Groups[1].Value)) bad.Add($"{Path.GetFileName(f)}: «{t.Groups[1].Value}» ({w.Groups[1].Value}px)");
            }
        Assert.True(bad.Count == 0, string.Join("\n", bad));
    }
}
