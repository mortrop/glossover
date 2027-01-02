using System.Runtime.InteropServices;
using Glossover.Core.Input;

namespace Glossover.Windows;

/// <summary>Reads XInput controllers without taking input away from the game.</summary>
public sealed partial class XInputGamepads
{
    private const ushort LeftStick = 0x0040;
    private const ushort RightStick = 0x0080;

    private readonly Slot[] _slots = [new(), new(), new(), new()];

    public bool ShortcutPressed()
    {
        var pressed = false;
        var now = Environment.TickCount64;
        for (var index = 0; index < _slots.Length; index++)
        {
            var slot = _slots[index];
            if (now < slot.NextProbe) continue;
            if (GetState((uint)index, out var state) != 0)
            {
                slot.Chord.Reset();
                slot.NextProbe = now + 1000;
                continue;
            }

            var buttons = state.Buttons;
            pressed |= slot.Chord.Pressed((buttons & LeftStick) != 0, (buttons & RightStick) != 0);
        }

        return pressed;
    }

    private sealed class Slot
    {
        public readonly GamepadChord Chord = new();
        public long NextProbe;
    }

    // XINPUT_STATE with the nested XINPUT_GAMEPAD fields laid out inline.
    [StructLayout(LayoutKind.Sequential)]
    private struct State
    {
        public uint Packet;
        public ushort Buttons;
        public byte LeftTrigger;
        public byte RightTrigger;
        public short LeftX;
        public short LeftY;
        public short RightX;
        public short RightY;
    }

    [LibraryImport("xinput1_4.dll", EntryPoint = "XInputGetState")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial uint GetState(uint index, out State state);
}
