using System.Runtime.InteropServices;
using Glossover.Linux.X11;

namespace Glossover.Linux.Wayland;

/// <summary>
/// Takes the keyboard from a program that is not an X11 one, which X11 cannot do. The compositor
/// gives it to an invisible point on the screen, and the keys are passed on to the overlay in use.
/// </summary>
internal sealed class BorrowedKeyboard : IDisposable
{
    // Shift, Ctrl, Alt, Super and Caps Lock. Holding them does not write anything.
    private static readonly HashSet<uint> Modifiers = [29, 42, 54, 56, 58, 97, 100, 125, 126];

    private readonly WaylandConnection _connection;
    private readonly uint _surface;
    private readonly uint _layer;
    private readonly uint _keyboard;
    private readonly SharedPicture _point;
    private readonly Lock _lock = new();
    private readonly Timer _repeat;
    private int _repeatDelay = 500;
    private int _repeatInterval = 40;
    private uint _held;
    private uint _state;

    public BorrowedKeyboard(WaylandConnection connection, uint compositor, uint sharedMemory, uint layers, uint seat)
    {
        const uint anyOutput = 0, overlay = 3, transparent = 0, topLeft = 5, exclusive = 1;
        const int setSize = 0, setAnchor = 1, setKeyboard = 4, setInputRegion = 5, commit = 6;
        _connection = connection;
        _repeat = new Timer(_ => Repeat());
        _point = new SharedPicture(connection, sharedMemory, 1, 1, transparent);
        _keyboard = connection.Create(seat, 1, OnKeyboardEvent);
        _surface = connection.Create(compositor, 0, null);

        var name = MemoryMarshal.Cast<byte, uint>("glossover\0\0\0"u8);
        _layer = connection.Create(layers, 0, OnLayerEvent, [_surface, anyOutput, overlay, 10, .. name]);
        connection.Send(_layer, setSize, 1, 1);
        connection.Send(_layer, setAnchor, topLeft);
        connection.Send(_layer, setKeyboard, exclusive);

        // The mouse goes through
        var region = connection.Create(compositor, 1, null);
        connection.Send(_surface, setInputRegion, region);
        connection.Send(region, 0);
        connection.Forget(region);
        connection.Send(_surface, commit);
    }

    public void Dispose()
    {
        lock (_lock) _held = 0;
        _repeat.Dispose();
        const int destroyLayer = 7, release = 0;
        _connection.Send(_layer, destroyLayer);
        _connection.Forget(_layer);
        _connection.Send(_surface, 0);
        _connection.Forget(_surface);
        _connection.Send(_keyboard, release);
        _connection.Forget(_keyboard);
        _point.Dispose();
    }

    private void OnLayerEvent(int code, WaylandArguments arguments)
    {
        const int configure = 0, acknowledge = 6, attach = 1, commit = 6;
        if (code != configure) return;
        _connection.Send(_layer, acknowledge, arguments.ReadUInt());
        _connection.Send(_surface, attach, _point.Buffer, 0, 0);
        _connection.Send(_surface, commit);
    }

    private void OnKeyboardEvent(int code, WaylandArguments arguments)
    {
        const int leave = 2, key = 3, modifiers = 4, repeat = 5;
        lock (_lock)
        {
            switch (code)
            {
                case leave:
                    _held = 0;
                    break;
                case key:
                    arguments.ReadUInt();
                    arguments.ReadUInt();
                    var number = arguments.ReadUInt();
                    var isPressed = arguments.ReadUInt() != 0;
                    XWindow.SendKey(number, _state, isPressed);
                    if (isPressed && !Modifiers.Contains(number) && _repeatInterval > 0)
                    {
                        _held = number;
                        _repeat.Change(_repeatDelay, _repeatInterval);
                    }
                    else if (number == _held) _held = 0;

                    break;
                case modifiers:
                    arguments.ReadUInt();
                    var active = arguments.ReadUInt() | arguments.ReadUInt() | arguments.ReadUInt();

                    // X11 keeps the layout of the keyboard in the same number
                    _state = active & 0xff | arguments.ReadUInt() << 13;
                    break;
                case repeat:
                    var perSecond = arguments.ReadInt();
                    _repeatInterval = perSecond > 0 ? 1000 / perSecond : 0;
                    _repeatDelay = arguments.ReadInt();
                    break;
            }
        }
    }

    private void Repeat()
    {
        lock (_lock)
        {
            if (_held != 0) XWindow.SendKey(_held, _state, isPressed: true);
            else _repeat.Change(Timeout.Infinite, Timeout.Infinite);
        }
    }
}
