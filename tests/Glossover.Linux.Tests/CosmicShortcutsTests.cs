using Glossover.Core.Input;
using Glossover.Linux.Shortcuts;

namespace Glossover.Linux.Tests;

public sealed class CosmicShortcutsTests : IDisposable
{
    private const string OfTheUser = """
        {
            (
                modifiers: [
                    Ctrl,
                    Alt,
                ],
                key: "s",
                description: Some("Record, \"now\" {("),
            ): Spawn("/usr/bin/record --now"),
            (
                modifiers: [Super],
                key: "v",
            ): Disable,
        }
        """;

    private static readonly DesktopShortcut Area = new(HotkeyModifiers.Alt, HotkeyKey.Q, "Translate", AppCommand.Area);

    private readonly string _folder = Directory.CreateTempSubdirectory("glossover-").FullName;

    private string FilePath => Path.Combine(_folder, "v1", "custom");

    private CosmicShortcuts Shortcuts => new(FilePath);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Leaves_the_shortcuts_of_the_user_as_they_are()
    {
        Write(OfTheUser);

        Assert.False(Shortcuts.AreAdded);
        Assert.True(Shortcuts.Set([Area]));
        Assert.True(Shortcuts.AreAdded);

        var text = File.ReadAllText(FilePath);
        Assert.Contains("""description: Some("Record, \"now\" {("),""", text, StringComparison.Ordinal);
        Assert.Contains("""Spawn("/usr/bin/record --now")""", text, StringComparison.Ordinal);
        Assert.Contains("): Disable,", text, StringComparison.Ordinal);
        var command = AppCommand.With(AppCommand.Area).Replace("\\", "\\\\", StringComparison.Ordinal);
        Assert.Contains($"Spawn(\"{command}\")", text, StringComparison.Ordinal);

        Assert.True(Shortcuts.Set([]));
        Assert.False(Shortcuts.AreAdded);
        Assert.Contains("/usr/bin/record --now", File.ReadAllText(FilePath), StringComparison.Ordinal);
    }

    [Fact]
    public void Replaces_its_own_shortcuts()
    {
        Shortcuts.Set([Area]);
        Shortcuts.Set([Area with { Key = HotkeyKey.F9 }]);

        var text = File.ReadAllText(FilePath);
        Assert.Contains("key: \"F9\"", text, StringComparison.Ordinal);
        Assert.DoesNotContain("key: \"q\"", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Finds_keys_that_are_already_used()
    {
        Write(OfTheUser);
        Shortcuts.Set([Area]);

        Assert.True(Shortcuts.IsTaken(HotkeyModifiers.Alt | HotkeyModifiers.Control, HotkeyKey.S));
        Assert.True(Shortcuts.IsTaken(HotkeyModifiers.Windows, HotkeyKey.V));
        Assert.False(Shortcuts.IsTaken(HotkeyModifiers.Alt, HotkeyKey.S));
        Assert.False(Shortcuts.IsTaken(Area.Modifiers, Area.Key));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ ( modifiers: [Alt], ")]
    [InlineData("{ (( ): Disable }")]
    public void Does_not_touch_a_file_that_it_does_not_understand(string text)
    {
        Write(text);

        Assert.False(Shortcuts.Set([Area]));
        Assert.Equal(text, File.ReadAllText(FilePath));
    }

    private void Write(string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, text);
    }
}
