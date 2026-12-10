using System;
using System.IO;
using System.IO.Compression;
using ClosedXML.Excel;
using EnfiaPro.Services;
using Xunit;

namespace EnfiaPro.Tests;

public class E9ImportSafetyTests
{
    [Theory]
    [InlineData("xl/externalLinks/externalLink1.xml")]
    [InlineData("xl/vbaProject.bin")]
    public void UnsafeArchiveRejectedBeforeWorkbookParsing(string name)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".xlsx");
        try
        {
            using (var zip = ZipFile.Open(path, ZipArchiveMode.Create))
            using (var output = zip.CreateEntry(name).Open()) output.WriteByte(0);
            Assert.Throws<InvalidDataException>(() => E9Import.FromExcel(path));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void FormulaAndSparseHugeSheetRejected()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".xlsx");
        try
        {
            using (var wb = new XLWorkbook())
            {
                wb.AddWorksheet("E9").Cell("A1").FormulaA1 = "1+1";
                wb.SaveAs(path);
            }
            Assert.Throws<InvalidDataException>(() => E9Import.FromExcel(path));
            using (var wb = new XLWorkbook())
            {
                wb.AddWorksheet("E9").Cell("A20001").Value = "x";
                wb.SaveAs(path);
            }
            Assert.Throws<InvalidDataException>(() => E9Import.FromExcel(path));
        }
        finally { File.Delete(path); }
    }
}
