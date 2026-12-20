using System.IO;
using System.IO.Compression;
using EnfiaPro.Models;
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
    [Fact]
    public void ActualWorkbookRoundTripPreservesIdentityAndDetectsFieldChanges()
    {
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".xlsx");
        try
        {
            var original=new PropertyItem {Kind=PropKind.Field,Atak="000123456",Kaek="001234567890",Unit="ΑΧΑΪΑ",
                Municipality="ΕΡΥΜΑΝΘΟΣ",Street="ΔΟΚΙΜΗ",Area=2345.67,FieldAreaType="11",OwnershipPct=50,
                FieldIrrigated=true,FieldRoadCode="1",RightCode="1"};
            E9Excel.Export(path,new[]{original},"ΔΟΚΙΜΗ","012345678",new E9Header{Year="2025"});
            var imported=E9Import.FromExcel(path).Declaration;
            var row=Assert.Single(imported.Properties);
            Assert.Equal(original.Atak,row.Atak);Assert.Equal(original.Kaek,row.Kaek);
            Assert.Equal(original.Area,row.Area,2);Assert.Equal(original.OwnershipPct,row.OwnershipPct);
            Assert.Equal("11",row.FieldAreaType);Assert.True(row.FieldIrrigated);
            Assert.Equal(2025,imported.Year);
            Assert.Empty(E9Tools.Compare(new[]{original},new[]{row}));
            row.FieldIrrigated=false;
            Assert.Equal("2",Assert.Single(E9Tools.Compare(new[]{original},new[]{row})).Code);
            Assert.Throws<InvalidOperationException>(()=>E9Tools.Compare(new[]{original,original},new[]{row}));
        }
        finally{File.Delete(path);}
    }

    [Theory]
    [InlineData("100", "200", false)]
    [InlineData("100", "-1", true)]
    [InlineData("0", "200", false)]
    [InlineData("100", "", false)]
    public void FieldAreaImportNeverSilentlyDiscardsAdditionalCategories(string first, string second, bool rejected)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".xlsx");
        try
        {
            using (var wb = new XLWorkbook())
            {
                var sheet = wb.AddWorksheet("Πίνακας 2");
                for (int i = 0; i < E9Excel.Table2.Length; i++)
                    sheet.Cell(1, i + 1).Value = "(" + E9Excel.Table2[i].No + ")";
                sheet.Cell(2, 1).Value = "000123";
                sheet.Cell(2, 12).Value = first;
                sheet.Cell(2, 13).Value = second;
                wb.SaveAs(path);
            }
            if (rejected)
            {
                var error = Assert.Throws<InvalidDataException>(() => E9Import.FromExcel(path));
                Assert.Contains("μη αποδεκτή επιφάνεια", error.Message);
            }
            else
            {
                var item = Assert.Single(E9Import.FromExcel(path).Declaration.Properties);
                if (first == "100" && second == "200")
                {
                    Assert.Equal(300, item.Area);
                    Assert.Equal("", item.FieldAreaType);
                    Assert.Equal(new decimal[] { 100, 200, 0, 0, 0, 0, 0 }, item.E9FieldAreas);
                    var projected = E9Excel.Row2(item);
                    Assert.Equal("100,00", projected[11]);
                    Assert.Equal("200,00", projected[12]);
                    var snapshot = new ProjectData { E9Declarations = new() { new E9Declaration { Properties = new() { item } } } };
                    var restored = ProjectFile.Deserialize(ProjectFile.Serialize(snapshot));
                    Assert.Equal(2, restored.SchemaVersion);
                    var archived = Assert.Single(Assert.Single(restored.E9Declarations).Properties);
                    Assert.Equal(item.E9FieldAreas, archived.E9FieldAreas);
                    Assert.Empty(E9Tools.Compare(new[] { item }, new[] { archived }));
                    E9Excel.Export(path, new[] { archived }, "ΔΟΚΙΜΗ", "012345678", new E9Header { Year = "2025" });
                    Assert.Equal(item.E9FieldAreas, Assert.Single(E9Import.FromExcel(path).Declaration.Properties).E9FieldAreas);
                    Assert.Throws<InvalidDataException>(() => ProjectFile.Serialize(new ProjectData { Properties = new() { item } }));
                }
                else
                {
                    Assert.Equal(first == "0" ? 200 : 100, item.Area);
                    Assert.Equal(first == "0" ? "11" : "10", item.FieldAreaType);
                    Assert.Null(item.E9FieldAreas);
                }
            }
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData("=1+1","\"'=1+1\"")]
    [InlineData("  @x","\"'  @x\"")]
    [InlineData("Α;Β","\"Α;Β\"")]
    [InlineData("A\"B","\"A\"\"B\"")]
    public void DraftSpreadsheetTextCannotBreakColumnsOrBecomeFormula(string input,string expected)
        =>Assert.Equal(expected,E9Draft.Text(input));

}
