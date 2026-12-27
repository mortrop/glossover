using System.Reflection;

namespace Glossover.App.Services;

/// <summary>
/// Opens the form for reports with the answers that the app knows. The user sees them in the
/// browser and sends the form. It contains no texts from the screen.
/// </summary>
public static class ProblemReport
{
    private const string Form = "https://github.com/mortrop/glossover/issues/new?template=bug_report.yml";
    private const int FirstWindows11 = 22000;

    /// <summary>The address of the form for this computer.</summary>
    /// <param name="settings">For the languages.</param>
    /// <param name="scale">Physical pixels per WPF unit on the monitor in use.</param>
    public static string Address(Settings settings, double scale) => Address(
        Assembly.GetExecutingAssembly().GetName().Version!.ToString(3),
        settings.From,
        settings.To,
        Describe(
            Environment.OSVersion.Version.Build,
            System.Windows.Forms.Screen.AllScreens.Select(screen => (screen.Bounds.Width, screen.Bounds.Height)),
            scale));

    /// <summary>The names of the answers are the same as in .github/ISSUE_TEMPLATE/bug_report.yml.</summary>
    public static string Address(string version, string from, string to, string system) =>
        $"{Form}&version={Uri.EscapeDataString(version)}"
        + $"&languages={Uri.EscapeDataString($"{from} → {to}")}"
        + $"&system={Uri.EscapeDataString(system)}";

    /// <summary>For example "Windows 11 (26100), 2560×1440, 125%".</summary>
    public static string Describe(int build, IEnumerable<(int Width, int Height)> monitors, double scale) =>
        $"Windows {(build >= FirstWindows11 ? 11 : 10)} ({build}), "
        + $"{string.Join(" + ", monitors.Select(monitor => $"{monitor.Width}×{monitor.Height}"))}, "
        + $"{Math.Round(scale * 100)}%";
}
