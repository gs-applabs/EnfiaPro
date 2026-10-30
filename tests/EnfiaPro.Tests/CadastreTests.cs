using System.IO.Compression;
using System.Text;
using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

/// Συνθετικό shapefile (.shp + .dbf) με δύο γεωτεμάχια· ελέγχει την εύρεση πολυγώνου ανά ΚΑΕΚ.
public class CadastreTests
{
    static byte[] Be(int v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };

    static (string shp, string dbf) Make(string dir, params (string kaek, double[][] ring)[] parcels)
    {
        Directory.CreateDirectory(dir);
        string shp = Path.Combine(dir, "geo.shp"), dbf = Path.Combine(dir, "geo.dbf");
        using (var ms = new MemoryStream())
        using (var w = new BinaryWriter(ms))
        {
            w.Write(new byte[100]);
            int n = 1;
            foreach (var (_, ring) in parcels)
            {
                int pts = ring.Length; int contentBytes = 4 + 32 + 4 + 4 + 4 + pts * 16;
                w.Write(Be(n++)); w.Write(Be(contentBytes / 2));
                w.Write(5); w.Write(new byte[32]); w.Write(1); w.Write(pts); w.Write(0);
                foreach (var p in ring) { w.Write(p[0]); w.Write(p[1]); }
            }
            File.WriteAllBytes(shp, ms.ToArray());
        }
        const int klen = 20, recLen = 1 + klen; int hdrLen = 32 + 32 + 1;
        using (var ms = new MemoryStream())
        using (var w = new BinaryWriter(ms))
        {
            var head = new byte[32]; head[0] = 3; BitConverter.GetBytes(parcels.Length).CopyTo(head, 4); BitConverter.GetBytes((ushort)hdrLen).CopyTo(head, 8); BitConverter.GetBytes((ushort)recLen).CopyTo(head, 10);
            w.Write(head);
            var fd = new byte[32]; Encoding.ASCII.GetBytes("KAEK").CopyTo(fd, 0); fd[11] = (byte)'C'; fd[16] = klen; w.Write(fd); w.Write((byte)0x0D);
            foreach (var (k, _) in parcels) { w.Write((byte)' '); w.Write(Encoding.ASCII.GetBytes(k.PadRight(klen))); }
            File.WriteAllBytes(dbf, ms.ToArray());
        }
        return (shp, dbf);
    }
    static double[][] Rect(double x, double y, double w, double h) => new[] { new[] { x, y }, new[] { x, y + h }, new[] { x + w, y + h }, new[] { x + w, y }, new[] { x, y } };
    static string Tmp() => Path.Combine(Path.GetTempPath(), "cad_" + Guid.NewGuid().ToString("N"));

    [Fact] public void Finds_SecondParcel_ByKaek_WithAreaAndPerimeter()
    {
        var (shp, _) = Make(Tmp(), ("050123456789", Rect(478000, 4205000, 10, 10)), ("050987654321", Rect(479000, 4206000, 20, 30)));
        var p = CadastreService.FindByKaek(shp, "05 0987654321")!;
        Assert.NotNull(p); Assert.Equal(600, p.Area, 3); Assert.Equal(100, p.Perimeter, 3); Assert.Equal(4, p.Ring.Count); Assert.Equal(2, p.RecordNumber);
    }
    [Fact] public void Unknown_Kaek_ReturnsNull()
    {
        var (shp, _) = Make(Tmp(), ("050123456789", Rect(0, 0, 5, 5)));
        Assert.Null(CadastreService.FindByKaek(shp, "999999999999"));
    }
    [Fact] public void Works_From_Zip()
    {
        string dir = Tmp(); var (shp, dbf) = Make(dir, ("111111111111", Rect(1, 1, 3, 3)), ("222222222222", Rect(100, 100, 8, 5)));
        string zipPath = dir + ".zip";
        using (var z = ZipFile.Open(zipPath, ZipArchiveMode.Create)) { z.CreateEntryFromFile(shp, "attiki/geo.shp"); z.CreateEntryFromFile(dbf, "attiki/geo.dbf"); }
        var p = CadastreService.FindByKaek(zipPath, "222222222222")!;
        Assert.Equal(40, p.Area, 3);
    }
    [Fact] public void ShortKaek_Throws() => Assert.Throws<ArgumentException>(() => CadastreService.FindByKaek("x.shp", "123"));
}
