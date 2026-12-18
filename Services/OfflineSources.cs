using System.IO;
using System.Text.Json;
namespace EnfiaPro.Services;

/// Νομικές πηγές που συνοδεύουν την εφαρμογή (Data/sources) ώστε οι υπολογισμοί να τεκμηριώνονται και χωρίς σύνδεση στο διαδίκτυο.
public record SourceDoc(string File, string Title, string Use, string Pdf = "", string Kind = "builtin", string Source = "");
public static class OfflineSources
{
    public static string Folder => Path.Combine(AppContext.BaseDirectory, "Data", "sources");
    public static List<SourceDoc> List()
    {
        try
        {
            var idx = Path.Combine(Folder, "index.json"); if (!File.Exists(idx)) return new();
            var items = JsonSerializer.Deserialize<List<Dictionary<string, string>>>(File.ReadAllText(idx)) ?? new();
            return items.Where(i => File.Exists(Path.Combine(Folder, i["file"]))).Select(i => new SourceDoc(i["file"], i["title"], i.GetValueOrDefault("use") ?? "", i.GetValueOrDefault("pdf") ?? "", i.GetValueOrDefault("kind") ?? "builtin", i.GetValueOrDefault("source") ?? "")).ToList();
        }
        catch { return new(); }
    }
    public static string Read(SourceDoc d) => File.ReadAllText(Path.Combine(Folder, d.File));
}
