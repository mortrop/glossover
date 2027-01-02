using System.Runtime.InteropServices;
using Glossover.Core.Input;

namespace Glossover.Linux;

/// <summary>Reads SDL-mapped controllers without claiming the device.</summary>
public sealed partial class SdlGamepads : IDisposable
{
    private const string Library = "libSDL2-2.0.so.0";
    private const uint GameController = 0x2000;
    private const int LeftStick = 7;
    private const int RightStick = 8;

    private readonly Dictionary<int, (nint Handle, GamepadChord Chord)> _controllers = [];
    private long _nextScan;
    private bool _isDisposed;

    private SdlGamepads()
    {
    }

    public static bool IsInstalled()
    {
        if (!NativeLibrary.TryLoad(Library, out var library)) return false;
        NativeLibrary.Free(library);
        return true;
    }

    public static SdlGamepads? TryOpen()
    {
        try
        {
            SetHint("SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS", "1");
            if (Init(GameController) != 0) return null;

            // We read the current state ourselves, so there is no event queue to drain.
            SetControllerEvents(0);
            SetJoystickEvents(0);
            return new SdlGamepads();
        }
        catch (DllNotFoundException)
        {
            return null;
        }
    }

    public bool ShortcutPressed()
    {
        Update();
        var now = Environment.TickCount64;
        if (now >= _nextScan)
        {
            FindControllers();
            _nextScan = now + 1000;
        }

        var pressed = false;
        foreach (var (id, (handle, chord)) in _controllers)
        {
            if (IsAttached(handle) == 0)
            {
                Close(handle);
                _controllers.Remove(id);
                continue;
            }

            pressed |= chord.Pressed(Button(handle, LeftStick) != 0, Button(handle, RightStick) != 0);
        }

        return pressed;
    }

    private void FindControllers()
    {
        // Keep device indices stable while a device is opened.
        LockJoysticks();
        try
        {
            var count = Count();
            for (var index = 0; index < count; index++)
            {
                var id = DeviceId(index);
                if (id < 0 || _controllers.ContainsKey(id) || IsController(index) == 0) continue;
                var handle = Open(index);
                if (handle != 0) _controllers.Add(id, (handle, new GamepadChord()));
            }
        }
        finally
        {
            UnlockJoysticks();
        }
    }

    public void Dispose()
    {
        if (_isDisposed) return;
        _isDisposed = true;
        foreach (var (handle, _) in _controllers.Values) Close(handle);
        _controllers.Clear();
        Quit(GameController);
    }

    [LibraryImport(Library, EntryPoint = "SDL_SetHint", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int SetHint(string name, string value);

    [LibraryImport(Library, EntryPoint = "SDL_InitSubSystem")]
    private static partial int Init(uint flags);

    [LibraryImport(Library, EntryPoint = "SDL_QuitSubSystem")]
    private static partial void Quit(uint flags);

    [LibraryImport(Library, EntryPoint = "SDL_GameControllerEventState")]
    private static partial int SetControllerEvents(int state);

    [LibraryImport(Library, EntryPoint = "SDL_JoystickEventState")]
    private static partial int SetJoystickEvents(int state);

    [LibraryImport(Library, EntryPoint = "SDL_GameControllerUpdate")]
    private static partial void Update();

    [LibraryImport(Library, EntryPoint = "SDL_LockJoysticks")]
    private static partial void LockJoysticks();

    [LibraryImport(Library, EntryPoint = "SDL_UnlockJoysticks")]
    private static partial void UnlockJoysticks();

    [LibraryImport(Library, EntryPoint = "SDL_NumJoysticks")]
    private static partial int Count();

    [LibraryImport(Library, EntryPoint = "SDL_JoystickGetDeviceInstanceID")]
    private static partial int DeviceId(int index);

    [LibraryImport(Library, EntryPoint = "SDL_IsGameController")]
    private static partial int IsController(int index);

    [LibraryImport(Library, EntryPoint = "SDL_GameControllerOpen")]
    private static partial nint Open(int index);

    [LibraryImport(Library, EntryPoint = "SDL_GameControllerGetAttached")]
    private static partial int IsAttached(nint handle);

    [LibraryImport(Library, EntryPoint = "SDL_GameControllerGetButton")]
    private static partial byte Button(nint handle, int button);

    [LibraryImport(Library, EntryPoint = "SDL_GameControllerClose")]
    private static partial void Close(nint handle);
}
