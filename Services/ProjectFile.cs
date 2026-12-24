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
    public List<Scenario> Scenarios { get; set; } = new();
    public List<AuditEntry> Audit { get; set; } = new();
}

/// Αποθηκευμένη, αμετάβλητη εναλλακτική των ακινήτων για σύγκριση (R5 ENF-02). Δεν υποβάλλεται πουθενά.
public class Scenario
{
    public string Name { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public List<PropertyItem> Properties { get; set; } = new();
    public override string ToString() => $"{Name} ({CreatedAt:dd/MM/yyyy HH:mm}, {Properties.Count} ακίνητα)";
}

/// Τοπικό ιστορικό ενεργειών του φακέλου (σενάρια, σύνδεση εγγράφων, πακέτα). Ενημερωτικό, όχι απαραβίαστο.
public class AuditEntry
{
    public DateTime At { get; set; } = DateTime.Now;
    public string Action { get; set; } = "";
    public override string ToString() => $"{At:dd/MM/yyyy HH:mm}  {Action}";
}

public static class ProjectFile
{
    public const int CurrentSchema = 3;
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
        // Ομοίως για σενάρια, ιστορικό και συνδέσεις εγγράφων: παλαιότερη έκδοση θα τα έσβηνε σιωπηρά.
        if (d.Scenarios.Count > 0 || d.Audit.Count > 0 ||
            d.Properties.Concat(d.E9Declarations.SelectMany(e => e.Properties)).Any(p => p.Evidence is { Count: > 0 }))
            d.SchemaVersion = Math.Max(d.SchemaVersion, 3);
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
            d.Properties.Any(p => p is null) || d.E9Declarations.Any(e => e is null || e.Properties is null || e.Properties.Any(p => p is null)) ||
            d.Scenarios is null || d.Audit is null || d.Scenarios.Any(s => s is null || s.Properties is null || s.Properties.Any(p => p is null || p.HasMixedE9FieldAreas)) ||
            d.Audit.Any(a => a is null))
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

    public static void Save(string path, ProjectData d, string? password = null)
    {
        d.AppVersion = AppSettings.Version; d.SavedAt = DateTime.Now.ToString("s");
        var json = Serialize(d);
        AtomicLocalFile.WriteText(path, password == null ? json : ProjectCrypto.Encrypt(json, password));
    }

    /// Βαθύ αντίγραφο ακινήτου (μέσω JSON).
    public static PropertyItem Clone(PropertyItem p) => JsonSerializer.Deserialize<PropertyItem>(JsonSerializer.Serialize(p, Opt), Opt)!;

    public static ProjectData Load(string path, string? password = null)
    {
        var text = File.ReadAllText(path);
        if (!ProjectCrypto.IsEncrypted(text)) return Deserialize(text);
        if (password == null) throw new InvalidDataException("Ο φάκελος προστατεύεται με κωδικό.");
        return Deserialize(ProjectCrypto.Decrypt(text, password));
    }
}
