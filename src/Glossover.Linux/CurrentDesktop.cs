namespace Glossover.Linux;

/// <summary>Which desktop the user has.</summary>
public static class CurrentDesktop
{
    // For example "KDE" or "ubuntu:GNOME"
    private static readonly string Names = Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP") ?? "";

    public static bool IsCosmic => Is("COSMIC");

    public static bool IsPlasma => Is("KDE");

    public static bool IsGnome => Is("GNOME");

    public static bool IsWayland => Environment.GetEnvironmentVariable("WAYLAND_DISPLAY") is { Length: > 0 };

    /// <summary>To show to the user.</summary>
    public static string Name => IsPlasma ? "KDE Plasma" : IsGnome ? "GNOME" : Names.Split(':')[^1];

    private static bool Is(string name) => Names.Split(':').Contains(name, StringComparer.OrdinalIgnoreCase);
}
