using System.IO;
using ClosedXML.Excel;
using EnfiaPro.Services;
using Xunit;

namespace EnfiaPro.Tests;

public class E9ImportSafetyTests
{
    [Fact]
    public void DataOnlyWorkbookIsReadable()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".xlsx");
        try
        {
            using (var workbook = new XLWorkbook())
            {
                var sheet = workbook.AddWorksheet("E9");
                sheet.Cell(1,1).Value = "έτους 2026";
                workbook.SaveAs(path);
            }
            Assert.NotNull(E9Import.FromExcel(path));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void RepeatedPrintHeaderRowsFromClosedXmlAreReadable()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".xlsx");
        try
        {
            using (var workbook = new XLWorkbook())
            {
                var sheet = workbook.AddWorksheet("Πίνακας 1");
                sheet.Cell(1,1).Value = "έτους 2026";
                sheet.PageSetup.SetRowsToRepeatAtTop(3, 5);
                workbook.SaveAs(path);
            }
            Assert.NotNull(E9Import.FromExcel(path));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void FormulaWorkbookIsRejected()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".xlsx");
        try
        {
            using (var workbook = new XLWorkbook())
            {
                var sheet = workbook.AddWorksheet("E9");
                sheet.Cell(1,1).FormulaA1 = "1+1";
                workbook.SaveAs(path);
            }
            Assert.Throws<InvalidDataException>(() => E9Import.FromExcel(path));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void OversizeWorkbookIsRejectedBeforeParsing()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".xlsx");
        try
        {
            using (var stream = File.Create(path)) stream.SetLength(16 * 1024 * 1024 + 1);
            Assert.Throws<InvalidDataException>(() => E9Import.FromExcel(path));
        }
        finally { File.Delete(path); }
    }
}
