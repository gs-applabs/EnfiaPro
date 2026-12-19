namespace EnfiaPro.Tests;

public class UndoHistoryTests
{
    static Stack<string> Of(int count, int size) => new(Enumerable.Range(0, count).Select(i => i + new string('x', size)));

    [Fact]
    public void KeepsNewestSteps()
    {
        var h = Of(150, 10); EnfiaPro.MainWindow.TrimUndo(h);
        Assert.Equal(100, h.Count); Assert.StartsWith("149", h.Peek()); Assert.StartsWith("50x", h.Last());
    }

    [Fact]
    public void LargeSnapshotsAreLimitedBySizeButNeverBelowFive()
    {
        var h = Of(40, 1000); EnfiaPro.MainWindow.TrimUndo(h, maxChars: 10_100); Assert.Equal(10, h.Count);
        h = Of(40, 1000); EnfiaPro.MainWindow.TrimUndo(h, maxChars: 100); Assert.Equal(5, h.Count); Assert.StartsWith("39", h.Peek());
    }
}
