using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Xunit;
namespace EnfiaPro.Tests;

/// Σε μικρό παράθυρο το πλαίσιο των αλλαγών (βήμα 3) πρέπει να φτάνεται με κύλιση, όχι να χάνεται.
public class AiUpdateWindowLayoutTests
{
    [Theory]
    [InlineData(760, 560, true)]
    [InlineData(1100, 1000, false)]
    public void ProposedChangesBox_KeepsItsHeight(double width, double height, bool scrolls)
    {
        Exception? ex = null;
        var t = new Thread(() =>
        {
            try
            {
                var w = new AiUpdateWindow { Width = width, Height = height, Left = -4000, Top = -4000, WindowStartupLocation = WindowStartupLocation.Manual, ShowInTaskbar = false, ShowActivated = false };
                w.Show(); w.UpdateLayout();
                w.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                var scroller = ((DockPanel)w.Content).Children.OfType<ScrollViewer>().Single();
                var result = ((StackPanel)scroller.Content).Children.OfType<TextBox>().Last();
                Assert.True(result.ActualHeight >= 160, $"ύψος {result.ActualHeight}");
                Assert.Equal(scrolls, scroller.ScrollableHeight > 0.5);
                w.Close();
            }
            catch (Exception e) { ex = e; }
        });
        t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join();
        Assert.True(ex == null, ex?.ToString());
    }
}
