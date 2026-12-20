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
    public const int CurrentSchema = 2;
    public const string Extension = ".enfia";
    static readonly JsonSerializerOptions Opt = new()
    {
        WriteIndented = true, PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string Serialize(ProjectData d)
    {
        // Older versions must refuse rather than silently discard mixed E9 areas.
        if (d.E9Declarations.Any(e => e.Properties.Any(p => p.HasMixedE9FieldAreas)))
            d.SchemaVersion = Math.Max(d.SchemaVersion, 2);
        Validate(d);
        return JsonSerializer.Serialize(d, Opt);
    }

    public static ProjectData Deserialize(string json)
    {
        var d = JsonSerializer.Deserialize<ProjectData>(json, Opt) ?? throw new InvalidDataException("Κενό αρχείο.");
        if (d.SchemaVersion > CurrentSchema)
            throw new InvalidDataException($"Το αρχείο δημιουργήθηκε από νεότερη έκδοση (σχήμα {d.SchemaVersion}). Ενημερώστε την εφαρμογή.");
        Validate(d);
        return d;
    }

    private static void Validate(ProjectData d)
    {
        if (d.SchemaVersion < 1) throw new InvalidDataException("Μη έγκυρη έκδοση σχήματος φακέλου.");
        if (d.Properties is null || d.Household is null || d.E9 is null || d.E9Declarations is null ||
            d.Properties.Any(p => p is null) || d.E9Declarations.Any(e => e is null || e.Properties is null || e.Properties.Any(p => p is null)))
            throw new InvalidDataException("Ο φάκελος περιέχει ελλιπή δομή δεδομένων. Δεν φορτώθηκε.");
        if (d.SchemaVersion > CurrentSchema)
            throw new InvalidDataException("Μη υποστηριζόμενη έκδοση σχήματος φακέλου.");
        if (d.Properties.Any(p => p.HasMixedE9FieldAreas))
            throw new InvalidDataException("Οι μικτές εκτάσεις Ε9 διατηρούνται μόνο στο ιστορικό δηλώσεων.");
        foreach (var p in d.E9Declarations.SelectMany(e => e.Properties).Where(p => p.HasMixedE9FieldAreas))
        {
            var areas = p.E9FieldAreas!;
            if (d.SchemaVersion < 2 || p.Kind != PropKind.Field || areas.Length != 7 ||
                areas.Any(a => a < 0) || areas.Count(a => a > 0) < 2 ||
                p.Area != areas.Sum(a => (double)a) || !string.IsNullOrEmpty(p.FieldAreaType))
                throw new InvalidDataException("Μη έγκυρη αποθηκευμένη κατανομή εκτάσεων Ε9.");
        }
    }

    public static void Save(string path, ProjectData d)
    {
        d.AppVersion = AppSettings.Version; d.SavedAt = DateTime.Now.ToString("s");
        AtomicLocalFile.WriteText(path, Serialize(d));
    }

    /// Βαθύ αντίγραφο ακινήτου (μέσω JSON).
    public static PropertyItem Clone(PropertyItem p) => JsonSerializer.Deserialize<PropertyItem>(JsonSerializer.Serialize(p, Opt), Opt)!;

    public static ProjectData Load(string path) => Deserialize(File.ReadAllText(path));
}
