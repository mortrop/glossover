using System.Net.Sockets;
using Avalonia;
using Velopack;

namespace Glossover.Linux.App;

internal static class Program
{
    // The app is started again for every shortcut, so nothing else may be loaded before the command is sent
    private static int Main(string[] args)
    {
        var isQuiet = args.Contains(Autostart.QuietArgument);
        var command = args.FirstOrDefault(argument => !argument.StartsWith('-'));
        if (args.Contains("--help") || (command is not null && !AppCommand.All.Contains(command)))
        {
            Console.Error.WriteLine($"glossover [{string.Join(" | ", AppCommand.All)}] [{Autostart.QuietArgument}]");
            return 2;
        }

        command ??= isQuiet ? "" : AppCommand.Panel;
        if (CommandSocket.TrySend(command) || command == AppCommand.Quit) return 0;

        // Installs an update that has been downloaded. Then this call never returns.
        VelopackApp.Build().Run();

        try
        {
            using var socket = CommandSocket.Open();
            return Start(socket, command);
        }
        catch (SocketException)
        {
            // Two copies were started at the same moment
            return CommandSocket.TrySend(command) ? 0 : 1;
        }
    }

    private static int Start(CommandSocket socket, string command) =>
        AppBuilder.Configure(() => new LinuxApp(socket, command))
            .UsePlatformDetect()
            .With(new X11PlatformOptions { WmClass = LinuxApp.WindowClass })
            .StartWithClassicDesktopLifetime([], Avalonia.Controls.ShutdownMode.OnExplicitShutdown);
}
