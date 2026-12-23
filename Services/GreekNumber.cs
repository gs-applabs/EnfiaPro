using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Data;
namespace EnfiaPro.Services;

/// Αριθμοί όπως τους γράφει Έλληνας χρήστης: «85,5», «1.200», «1.234,56», αλλά και «85.5».
/// Η τελεία θεωρείται διαχωριστικό χιλιάδων μόνο σε ομάδες τριών ψηφίων («12.000»).
public static partial class GreekNumber
{
    [GeneratedRegex(@"^[+-]?[1-9]\d{0,2}(\.\d{3})+$")] private static partial Regex Grouped();

    /// Μετατρέπει σε αμετάβλητη μορφή (τελεία για δεκαδικά, χωρίς χιλιάδες).
    static string Normalize(string s)
    {
        s = s.Replace(" ", "").Replace("\u00a0", "").Replace("\u202f", "").Replace("€", "").Replace("%", "");
        int comma = s.LastIndexOf(','), dot = s.LastIndexOf('.');
        if (comma >= 0 && dot >= 0) return comma > dot ? s.Replace(".", "").Replace(',', '.') : s.Replace(",", "");
        if (comma >= 0) return s.IndexOf(',') == comma ? s.Replace(',', '.') : s.Replace(",", "");
        return Grouped().IsMatch(s) ? s.Replace(".", "") : s;
    }

    public static bool TryParse(string? s, out decimal value)
    {
        value = 0;
        return s != null && decimal.TryParse(Normalize(s), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value);
    }

    /// Έγκυρη μη αρνητική τιμή εισόδου. Το κενό θεωρείται έγκυρο (= 0) εκτός αν ζητηθεί διαφορετικά από τον καλούντα.
    public static bool IsValidInput(string? s, bool integer = false) =>
        string.IsNullOrWhiteSpace(s) || (TryParse(s, out var v) && v >= 0 && (!integer || (v == decimal.Truncate(v) && v <= int.MaxValue)));

    /// Κενό ή μη έγκυρο κείμενο δίνει 0 (πεδία υπολογιστών).
    public static decimal Parse(string? s) => TryParse(s, out var v) ? v : 0m;

    /// Για πεδία που ξαναδιαβάζονται: υποδιαστολή με κόμμα, χωρίς χιλιάδες, ώστε να μη διαβάζεται ποτέ διαφορετικά.
    public static string Format(decimal value) => value.ToString("0.############", CultureInfo.InvariantCulture).Replace('.', ',');
    public static string Format(double value) => value.ToString("0.############", CultureInfo.InvariantCulture).Replace('.', ',');
}

/// Δέσμευση αριθμητικών ιδιοτήτων: το WPF διαβάζει από προεπιλογή με en-US, όπου το «85,5» γίνεται 855.
public sealed class GreekNumberConverter : IValueConverter
{
    public static readonly GreekNumberConverter Instance = new();

    public static bool Handles(Type type) => (Nullable.GetUnderlyingType(type) ?? type) is var t && (t == typeof(double) || t == typeof(decimal) || t == typeof(int));

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value switch
    {
        double d => GreekNumber.Format(d),
        decimal m => GreekNumber.Format(m),
        null => "",
        _ => value.ToString() ?? ""
    };

    public object? ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var s = (value as string ?? "").Trim();
        var type = Nullable.GetUnderlyingType(targetType) ?? targetType;
        if (s == "") return Nullable.GetUnderlyingType(targetType) != null ? null : System.Convert.ChangeType(0, type, CultureInfo.InvariantCulture);
        // μη έγκυρη τιμή: μένει η παλιά και το πεδίο σημειώνεται ως λάθος
        if (!GreekNumber.TryParse(s, out var v) || v < 0 || (type == typeof(int) && (v != decimal.Truncate(v) || v < int.MinValue || v > int.MaxValue))) return DependencyProperty.UnsetValue;
        return System.Convert.ChangeType(v, type, CultureInfo.InvariantCulture);
    }
}
