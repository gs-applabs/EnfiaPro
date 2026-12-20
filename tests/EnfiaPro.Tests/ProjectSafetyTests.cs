using EnfiaPro.Models;
using EnfiaPro.Services;

namespace EnfiaPro.Tests;

public class ProjectSafetyTests
{
    [Theory]
    [InlineData("{\"SchemaVersion\":0}")]
    [InlineData("{\"SchemaVersion\":3}")]
    [InlineData("{\"Properties\":null}")]
    [InlineData("{\"Properties\":[null]}")]
    [InlineData("{\"Household\":null}")]
    [InlineData("{\"E9\":null}")]
    [InlineData("{\"E9Declarations\":null}")]
    [InlineData("{\"E9Declarations\":[{\"Properties\":null}]}")]
    public void InvalidProjectRejectedBeforeUiMutation(string json) =>
        Assert.Throws<InvalidDataException>(() => ProjectFile.Deserialize(json));

    [Fact]
    public void DefaultProjectAndMetadataOnlyRoundTrip()
    {
        var p = new ProjectData { Owner = "Δοκιμή", E9 = new E9Header { Notes = "Σημείωση" } };
        var restored = ProjectFile.Deserialize(ProjectFile.Serialize(p));
        Assert.Empty(restored.Properties);
        Assert.Equal("Δοκιμή", restored.Owner);
        Assert.Equal("Σημείωση", restored.E9.Notes);
    }

    [Fact]
    public void FailedAtomicWritePreservesOriginalAndCleansTemporary()
    {
        var dir = Path.Combine(Path.GetTempPath(), "enfia-project-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "client.enfia");
            File.WriteAllText(path, "old");
            Assert.Throws<IOException>(() => AtomicLocalFile.Write(path, stream =>
            {
                stream.WriteByte(42);
                throw new IOException("test");
            }));
            Assert.Equal("old", File.ReadAllText(path));
            Assert.Single(Directory.GetFiles(dir));
            AtomicLocalFile.WriteText(path, "νέο");
            Assert.Equal("νέο", File.ReadAllText(path));
            Assert.Single(Directory.GetFiles(dir));
        }
        finally { Directory.Delete(dir, true); }
    }
}
