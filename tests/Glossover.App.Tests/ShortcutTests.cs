using System.Windows.Input;
using Glossover.App.Services;
using Glossover.Windows;

namespace Glossover.App.Tests;

public class ShortcutTests
{
    [Theory]
    [InlineData("Alt+Q")]
    [InlineData("Ctrl+Shift+F9")]
    [InlineData("Win+Alt+3")]
    [InlineData("F8")]
    public void Survives_being_written_and_read(string text) =>
        Assert.Equal(text, Shortcut.TryParse(text)?.ToString());

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("Alt+")]
    [InlineData("Hyper+Q")]
    [InlineData("Alt+44")]
    public void Nonsense_is_no_shortcut(string? text) => Assert.Null(Shortcut.TryParse(text));

    [Theory]
    [InlineData("Alt+Q", ShortcutProblem.None)]
    [InlineData("F8", ShortcutProblem.None)]
    [InlineData("Q", ShortcutProblem.NeedsModifier)]
    [InlineData("Shift+Q", ShortcutProblem.NeedsModifier)]
    [InlineData("Ctrl+Alt+A", ShortcutProblem.TypesLetters)]
    [InlineData("Alt+F4", ShortcutProblem.Reserved)]
    [InlineData("Alt+Tab", ShortcutProblem.Reserved)]
    public void Refuses_shortcuts_that_would_get_in_the_way(string text, ShortcutProblem problem) =>
        Assert.Equal(problem, Shortcut.TryParse(text)!.Problem);

    [Fact]
    public void Default_is_the_letter_Q_with_Alt() =>
        Assert.Equal(new Shortcut(HotkeyModifiers.Alt, Key.Q), new Settings().AreaShortcut);
}
