using System.Windows.Controls;
using System.Windows.Data;
using EnfiaPro.Models;
using EnfiaPro.Services;
namespace EnfiaPro.Tests;

public class GreekNumberTests
{
    [Theory]
    [InlineData("85,5", "85.5")]
    [InlineData("85.5", "85.5")]
    [InlineData("1.200", "1200")]
    [InlineData("12.000", "12000")]
    [InlineData("150.000,50", "150000.50")]
    [InlineData("1,234.56", "1234.56")]
    [InlineData("1.234.567", "1234567")]
    [InlineData(" 12 000 € ", "12000")]
    [InlineData("0.125", "0.125")]
    [InlineData("-3,5", "-3.5")]
    public void ReadsGreekInput(string text, string expected) =>
        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), GreekNumber.Parse(text));

    [Theory]
    [InlineData("abc")]
    [InlineData("1..2")]
    [InlineData("12.34.5")]
    public void RejectsInvalidInput(string text) => Assert.False(GreekNumber.TryParse(text, out _));

    [Theory]
    [InlineData(1200.0)]
    [InlineData(85.125)]
    [InlineData(0.333333)]
    public void FormattedValueReadsBackUnchanged(double value) => Assert.Equal(value, (double)GreekNumber.Parse(GreekNumber.Format(value)));

    [Fact]
    public void BoundTextBoxDoesNotMultiplyByTen()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var p = new PropertyItem { Area = 10 };
                var box = new TextBox { DataContext = p };
                box.SetBinding(TextBox.TextProperty, new Binding("Area") { Converter = GreekNumberConverter.Instance, UpdateSourceTrigger = UpdateSourceTrigger.Explicit });
                void Type(string text) { box.Text = text; box.GetBindingExpression(TextBox.TextProperty).UpdateSource(); }
                Type("85,5"); Assert.Equal(85.5, p.Area);
                Type("1.200"); Assert.Equal(1200, p.Area);
                Type("λάθος"); Assert.Equal(1200, p.Area);
                Type("-5"); Assert.Equal(1200, p.Area);
            }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA); thread.Start(); thread.Join();
        if (error != null) throw error;
    }
}
