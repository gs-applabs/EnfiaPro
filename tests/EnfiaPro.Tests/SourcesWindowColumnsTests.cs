namespace EnfiaPro.Tests;

public class SourcesWindowColumnsTests
{
    // Πλάτη όπως τα δίνει το WPF: λίστα + PDF + περιθώρια (24+10+10) αφήνουν τη στήλη κειμένου.
    [Theory]
    [InlineData(1052)]
    [InlineData(1100)]
    [InlineData(1280)]
    [InlineData(1600)]
    public void TextColumnStaysReadable(double width)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var window = new SourcesWindow();
                window.FitColumns(width);
                var (list, pdf) = window.ColumnWidths;
                Assert.True(width - 44 - list - pdf >= 280, $"text column {width - 44 - list - pdf} at {width}");
                if (width >= 1280) Assert.Equal((360d, 520d), (list, pdf));
            }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start(); thread.Join();
        if (error != null) throw error;
    }
}
