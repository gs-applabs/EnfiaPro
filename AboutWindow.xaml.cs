using System.IO;
using System.Text;
using System.Windows;
using EnfiaPro.Services;
namespace EnfiaPro;

public partial class AboutWindow : Window
{
    public AboutWindow(Rules rules)
    {
        InitializeComponent();
        TxtVer.Text = $"Έκδοση εφαρμογής {AppSettings.Version}  •  Έκδοση κανόνων {rules.Version} ({rules.UpdatedAt})";
        var hist = new StringBuilder(Read("changelog.md")).AppendLine("\n\nΙΣΤΟΡΙΚΟ ΑΛΛΑΓΩΝ ΚΑΝΟΝΩΝ (rules.json)");
        foreach (var c in rules.Changelog) hist.AppendLine($" • {c.Date} — {c.Text}");
        TxtHistory.Text = hist.ToString();
        TxtInstr.Text = Read("instructions.md") + Environment.NewLine + Environment.NewLine + new string('═', 40) + Environment.NewLine + Read("enimerosi-me-claude.md"); TxtHelp.Text = Read("help.md"); TxtLicense.Text = Read("license.txt");
    }
    static string Read(string f) { var p = Path.Combine(AppSettings.Data("docs"), f); return File.Exists(p) ? File.ReadAllText(p) : $"(λείπει το αρχείο Data/docs/{f})"; }
    void Close_Click(object s, RoutedEventArgs e) => Close();
}
