using Glossover.App.Services;
using Glossover.Windows;
using Velopack;

namespace Glossover.App;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // The installer also starts the app, to let it prepare or clean up. Then this call never returns.
        VelopackApp.Build().OnBeforeUninstallFastCallback(_ => CleanUp()).Run();

        var app = new App { IsQuiet = args.Contains(Autostart.QuietArgument) };
        app.InitializeComponent();
        app.Run();
    }

    // Settings stay, in case the app is installed again
    private static void CleanUp()
    {
        if (Autostart.IsEnabled) Autostart.IsEnabled = false;
        Settings.DeleteDownloadedModels();
    }
}
