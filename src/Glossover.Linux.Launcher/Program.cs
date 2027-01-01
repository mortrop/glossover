using System.Runtime.InteropServices;

namespace Glossover.Linux.Launcher;

/// <summary>
/// The first program in the AppImage. Every shortcut starts it, and loading the whole .NET from a
/// packed file takes long. So when the app already runs, this small native program is enough.
/// </summary>
internal static partial class Program
{
    private static int Main(string[] arguments)
    {
        var command = arguments switch
        {
            [] => AppCommand.Panel,
            [var only] when AppCommand.All.Contains(only) => only,
            _ => null,
        };
        if (command is not null && CommandSocket.TrySend(command)) return 0;

        var app = Path.Combine(AppContext.BaseDirectory, "glossover");
        _ = Replace(app, [app, .. arguments, null]);
        var problem = Marshal.GetLastPInvokeErrorMessage();
        Console.Error.WriteLine($"{app}: {problem}");
        return 1;
    }

    /// <summary>Goes on as another program. Returns only when it cannot be started.</summary>
    [LibraryImport("libc", EntryPoint = "execv", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int Replace(string path, string?[] arguments);
}
