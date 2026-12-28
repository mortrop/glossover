using System.Reflection;

namespace Glossover.Services;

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
    /// <param name="system">Written by <see cref="Describe"/>.</param>
    public static string Address(Settings settings, string system) => Address(
        Assembly.GetExecutingAssembly().GetName().Version!.ToString(3),
        settings.From,
        settings.To,
        system);

    /// <summary>The names of the answers are the same as in .github/ISSUE_TEMPLATE/bug_report.yml.</summary>
    public static string Address(string version, string from, string to, string system) =>
        $"{Form}&version={Uri.EscapeDataString(version)}"
        + $"&languages={Uri.EscapeDataString($"{from} → {to}")}"
        + $"&system={Uri.EscapeDataString(system)}";

    /// <summary>For example "Windows 11 (26100), 2560×1440, 125%".</summary>
    /// <param name="system">The name of the operating system.</param>
    /// <param name="monitors">Their sizes in physical pixels.</param>
    /// <param name="scale">Physical pixels per unit of the interface on the monitor in use.</param>
    public static string Describe(string system, IEnumerable<(int Width, int Height)> monitors, double scale) =>
        $"{system}, "
        + $"{string.Join(" + ", monitors.Select(monitor => $"{monitor.Width}×{monitor.Height}"))}, "
        + $"{Math.Round(scale * 100)}%";

    /// <summary>For example "Windows 11 (26100)". Windows 11 calls itself 10 and differs only in the build.</summary>
    public static string WindowsName(int build) => $"Windows {(build >= FirstWindows11 ? 11 : 10)} ({build})";
}
