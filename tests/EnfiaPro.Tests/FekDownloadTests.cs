using System.IO;
using System.Net.Http;
using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

[Collection("DocLibraryStatic")]
public class FekDownloadTests
{
    class Stub : HttpMessageHandler
    {
        public string? Url; public int Status = 200; public byte[] Body = Array.Empty<byte>();
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) { Url = r.RequestUri!.ToString(); return Task.FromResult(new HttpResponseMessage((System.Net.HttpStatusCode)Status) { Content = new ByteArrayContent(Body) }); }
    }
    static byte[] FakePdf() { var b = new byte[2000]; b[0] = (byte)'%'; b[1] = (byte)'P'; b[2] = (byte)'D'; b[3] = (byte)'F'; return b; }

    [Theory]
    [InlineData("Α΄ 50/1986", "Α 50/1986")] [InlineData("A50/1986", "Α 50/1986")] [InlineData("ΦΕΚ Β΄6492/2024", "Β 6492/2024")] [InlineData("b 12/2001", "Β 12/2001")]
    public void NormalizeFekLabel_Accepts(string input, string expected) => Assert.Equal(expected, DocLibrary.NormalizeFekLabel(input));

    [Theory] [InlineData("")] [InlineData("50/1986")] [InlineData("Ε 5/1986")] [InlineData("Α΄ 50")]
    public void NormalizeFekLabel_Rejects(string input) => Assert.Null(DocLibrary.NormalizeFekLabel(input));

    [Fact] public void Download_UsesEtUrl_ImportsOnce_AndKeepsPdf()
    {
        var prev = DocLibrary.FolderOverride; var dir = Path.Combine(Path.GetTempPath(), "enfia-fekdl-" + Guid.NewGuid().ToString("N")); DocLibrary.FolderOverride = dir;
        try
        {
            var h = new Stub { Body = FakePdf() }; using var http = new HttpClient(h); var lib = new DocLibrary();
            var d = lib.DownloadFekAsync("Α΄ 50/1986", http, _ => "Άρθρο 14 δοκιμή").GetAwaiter().GetResult();
            Assert.Equal("https://ia37rg02wpsa01.blob.core.windows.net/fek/01/1986/19860100050.pdf", h.Url);
            Assert.True(d.HasPdf); Assert.Contains("1986", d.Title); Assert.Contains("Άρθρο 14", lib.Read(d));
            h.Url = null; var d2 = lib.DownloadFekAsync("A 50/1986", http, _ => "x").GetAwaiter().GetResult();
            Assert.Null(h.Url); Assert.Equal(d.File, d2.File);   // δεν ξαναγίνεται λήψη
        }
        finally { DocLibrary.FolderOverride = prev; try { Directory.Delete(dir, true); } catch { } }
    }

    [Fact] public void Download_NotFoundOrNotPdf_Throws()
    {
        var prev = DocLibrary.FolderOverride; var dir = Path.Combine(Path.GetTempPath(), "enfia-fekdl-" + Guid.NewGuid().ToString("N")); DocLibrary.FolderOverride = dir;
        try
        {
            var h = new Stub { Status = 404 }; using var http = new HttpClient(h); var lib = new DocLibrary();
            Assert.Throws<InvalidOperationException>(() => { lib.DownloadFekAsync("Α΄ 9999/1986", http).GetAwaiter().GetResult(); });
            h.Status = 200; h.Body = new byte[2000];
            Assert.Throws<InvalidOperationException>(() => { lib.DownloadFekAsync("Α΄ 9999/1986", http).GetAwaiter().GetResult(); });
            Assert.Throws<ArgumentException>(() => { lib.DownloadFekAsync("xyz", http).GetAwaiter().GetResult(); });
        }
        finally { DocLibrary.FolderOverride = prev; try { Directory.Delete(dir, true); } catch { } }
    }
}
