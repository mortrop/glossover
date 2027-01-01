using Glossover.Core.Input;

namespace Glossover.Core.Tests;

public sealed class GamepadChordTests
{
    [Fact]
    public void Holding_both_sticks_fires_once_until_both_are_released()
    {
        var chord = new GamepadChord();
        Assert.False(chord.Pressed(left: false, right: false));
        Assert.False(chord.Pressed(left: true, right: false));
        Assert.True(chord.Pressed(left: true, right: true));
        Assert.False(chord.Pressed(left: true, right: true));
        Assert.False(chord.Pressed(left: false, right: true));
        Assert.False(chord.Pressed(left: true, right: true));
        Assert.False(chord.Pressed(left: false, right: false));
        Assert.True(chord.Pressed(left: true, right: true));
    }

    [Fact]
    public void A_controller_connected_while_pressed_must_release_first()
    {
        var chord = new GamepadChord();
        Assert.False(chord.Pressed(left: true, right: true));
        Assert.False(chord.Pressed(left: false, right: false));
        chord.Reset();
        Assert.False(chord.Pressed(left: true, right: true));
        Assert.False(chord.Pressed(left: false, right: false));
        Assert.True(chord.Pressed(left: true, right: true));
    }
}
