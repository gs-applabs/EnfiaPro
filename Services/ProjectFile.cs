using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using EnfiaPro.Models;
namespace EnfiaPro.Services;

/// Αρχείο φακέλου πελάτη (.enfia): JSON με έκδοση σχήματος. Περιέχει προσωπικά δεδομένα – αποθηκεύεται μόνο τοπικά.
public class ProjectData
{
    public int SchemaVersion { get; set; } = 1;
    public string AppVersion { get; set; } = "";
    public string RulesVersion { get; set; } = "";
    public string SavedAt { get; set; } = "";
    public int TaxYear { get; set; } = 2026;
    public string Owner { get; set; } = "";
    public string Afm { get; set; } = "";
    public List<PropertyItem> Properties { get; set; } = new();
    public HouseholdInfo Household { get; set; } = new();
    public E9Header E9 { get; set; } = new();
    public List<E9Declaration> E9Declarations { get; set; } = new();   // τοπικές εικόνες Ε9 ανά έτος (δεν συνδέονται με το myAADE)
}

public static class ProjectFile
{
    public const int CurrentSchema = 1;
    public const string Extension = ".enfia";
    static readonly JsonSerializerOptions Opt = new()
    {
        WriteIndented = true, PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string Serialize(ProjectData d) => JsonSerializer.Serialize(d, Opt);

    public static ProjectData Deserialize(string json)
    {
        var d = JsonSerializer.Deserialize<ProjectData>(json, Opt) ?? throw new InvalidDataException("Κενό αρχείο.");
        if (d.SchemaVersion > CurrentSchema)
            throw new InvalidDataException($"Το αρχείο δημιουργήθηκε από νεότερη έκδοση (σχήμα {d.SchemaVersion}). Ενημερώστε την εφαρμογή.");
        return d;
    }

    public static void Save(string path, ProjectData d)
    {
        d.AppVersion = AppSettings.Version; d.SavedAt = DateTime.Now.ToString("s");
        var tmp = path + ".tmp";                       // ασφαλής εγγραφή: πρώτα προσωρινό, μετά αντικατάσταση
        File.WriteAllText(tmp, Serialize(d));
        File.Move(tmp, path, true);
    }

    /// Βαθύ αντίγραφο ακινήτου (μέσω JSON).
    public static PropertyItem Clone(PropertyItem p) => JsonSerializer.Deserialize<PropertyItem>(JsonSerializer.Serialize(p, Opt), Opt)!;

    public static ProjectData Load(string path) => Deserialize(File.ReadAllText(path));
}
