using System.IO;
using System.Text.Json.Nodes;
using EnfiaPro.Services;
using Xunit;

namespace EnfiaPro.Tests;

public class RuleDraftPersistenceTests
{
    [Fact]
    public void SameDayDraftsPreserveExistingEditorialWorkAndNeverActivateRules()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            const string rules = "{\"version\":\"1\",\"tax\":123}";
            var now = new DateTime(2026, 12, 14, 12, 0, 0);
            var first = RuleDraft.SaveSnapshot(rules, new[]{new LawAlert("a","test","ΕΝΦΙΑ","review","https://example.org/a")}, dir.FullName, now);
            File.WriteAllText(first, "manually edited draft");
            var second = RuleDraft.SaveSnapshot(rules, new[]{new LawAlert("b","test","Ε9","review","https://example.org/b")}, dir.FullName, now);
            Assert.NotEqual(first, second);
            Assert.Equal("manually edited draft", File.ReadAllText(first));
            var parsed = JsonNode.Parse(File.ReadAllText(second))!;
            Assert.Equal("1-draft", parsed["version"]!.GetValue<string>());
            Assert.Equal(123, parsed["tax"]!.GetValue<int>());
            Assert.Equal("b", parsed["pendingReview"]![0]!["id"]!.GetValue<string>());
            Assert.Equal(2, Directory.GetFiles(dir.FullName).Length);
            Assert.False(File.Exists(Path.Combine(dir.FullName,"rules.json")));
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public void InvalidInputLeavesNoDraftOrTemporaryFile()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            Assert.ThrowsAny<System.Text.Json.JsonException>(() =>
                RuleDraft.SaveSnapshot("{broken", Array.Empty<LawAlert>(), dir.FullName, DateTime.Now));
            Assert.Empty(Directory.GetFiles(dir.FullName));
        }
        finally { dir.Delete(true); }
    }
}
