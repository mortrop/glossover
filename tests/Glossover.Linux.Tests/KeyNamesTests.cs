using Glossover.Core.Input;
using Glossover.Linux.Shortcuts;

namespace Glossover.Linux.Tests;

public class KeyNamesTests
{
    [Theory]
    [InlineData(HotkeyModifiers.Alt, HotkeyKey.Q, 0x08000051)]
    [InlineData(HotkeyModifiers.Alt | HotkeyModifiers.Shift, HotkeyKey.Q, 0x0a000051)]
    [InlineData(HotkeyModifiers.Control, HotkeyKey.D1, 0x04000031)]
    [InlineData(HotkeyModifiers.None, HotkeyKey.F9, 0x01000038)]
    [InlineData(HotkeyModifiers.Windows, HotkeyKey.NumPad5, 0x30000035)]
    [InlineData(HotkeyModifiers.Alt, HotkeyKey.PageUp, 0x09000016)]
    public void Writes_a_combination_as_a_number_of_Qt(HotkeyModifiers modifiers, HotkeyKey key, int number) =>
        Assert.Equal(number, KeyNames.ToQt(modifiers, key));

    [Fact]
    public void Knows_a_number_of_Qt_for_almost_every_key()
    {
        // This one does not exist on usual keyboards
        var missing = Enum.GetValues<HotkeyKey>().Where(key => KeyNames.ToQt(HotkeyModifiers.None, key) == 0);

        Assert.Equal([HotkeyKey.Oem8], missing);
    }
}
