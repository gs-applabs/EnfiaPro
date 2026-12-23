using System.Windows;
using System.Windows.Controls;
using EnfiaPro.Services;
namespace EnfiaPro.Tests;

public class InvalidInputTests
{
    [Theory]
    [InlineData("", false, true)]
    [InlineData("1.250,50", false, true)]
    [InlineData("abc", false, false)]
    [InlineData("12..5", false, false)]
    [InlineData("-100", false, false)]
    [InlineData("2", true, true)]
    [InlineData("2,5", true, false)]
    public void ValidatesInput(string text, bool integer, bool valid) => Assert.Equal(valid, GreekNumber.IsValidInput(text, integer));

    [Theory]
    [InlineData("https://maps.gsis.gr/a.pdf", true)]
    [InlineData("http://example.gr", true)]
    [InlineData("file:///C:/Windows/System32/calc.exe", false)]
    [InlineData("C:\\Windows\\System32\\calc.exe", false)]
    [InlineData("ms-msdt:id", false)]
    [InlineData("", false)]
    public void OnlyWebLinksAreOpened(string url, bool web) => Assert.Equal(web, Ui.IsWebLink(url, out _));

    [Fact]
    public void CalculatorReportsTheBadFieldInsteadOfUsingZero()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var view = new TransactionView(T.Rules());
                T Find<T>(string name) where T : FrameworkElement => (T)view.FindName(name);
                Find<TextBox>("Price").Text = "εκατό χιλιάδες";
                Find<Button>("CalcButton").RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                var output = Find<TextBox>("Out").Text;
                Assert.Contains("Δεν έγινε υπολογισμός", output); Assert.Contains("Τίμημα", output);
            }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA); thread.Start(); thread.Join();
        if (error != null) throw error;
    }
}
