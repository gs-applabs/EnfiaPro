using System.Windows.Input;

namespace EnfiaPro.Tests;

public class ShortcutRoutingTests
{
    [Theory]
    [InlineData(Key.E, ModifierKeys.Control, false, true)]
    [InlineData(Key.E, ModifierKeys.Control | ModifierKeys.Shift, false, true)]
    [InlineData(Key.E, ModifierKeys.Control | ModifierKeys.Alt, false, false)]
    [InlineData(Key.S, ModifierKeys.Control | ModifierKeys.Windows, false, false)]
    [InlineData(Key.F4, ModifierKeys.Alt, false, false)]
    [InlineData(Key.F4, ModifierKeys.None, false, true)]
    [InlineData(Key.F4, ModifierKeys.None, true, false)]
    [InlineData(Key.D, ModifierKeys.Control | ModifierKeys.Shift, false, false)]
    [InlineData(Key.D1, ModifierKeys.Control | ModifierKeys.Shift, false, false)]
    [InlineData(Key.Delete, ModifierKeys.Control, true, false)]
    [InlineData(Key.Z, ModifierKeys.Control, true, false)]
    [InlineData(Key.K, ModifierKeys.Control, true, false)]
    [InlineData(Key.S, ModifierKeys.Control, true, true)]
    [InlineData(Key.S, ModifierKeys.Control | ModifierKeys.Shift, true, true)]
    [InlineData(Key.N, ModifierKeys.Control, true, false)]
    public void ExactLocalGesturesPreserveEditorAndSystemInput(Key key, ModifierKeys modifiers, bool editor, bool expected) =>
        Assert.Equal(expected, MainWindow.IsApplicationShortcut(key, modifiers, editor));
}
