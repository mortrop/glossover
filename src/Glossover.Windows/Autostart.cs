using Microsoft.Win32;

namespace Glossover.Windows;

/// <summary>Starts the app when the user signs in to Windows.</summary>
public static class Autostart
{
    /// <summary>Tells the app that nobody is waiting for it, so it should not open its panel.</summary>
    public const string QuietArgument = "--quiet";

    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Name = "Glossover";

    private static string Command => $"\"{Environment.ProcessPath}\" {QuietArgument}";

    /// <summary>False also when the entry leads to another copy of the app.</summary>
    public static bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(Name) as string == Command;
        }

        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (value) key.SetValue(Name, Command);
            else key.DeleteValue(Name, throwOnMissingValue: false);
        }
    }
}
