using Glossover.Core.Imaging;
using Glossover.Core.Screen;

namespace Glossover.Services;

/// <summary>How to translate one program when it opens.</summary>
/// <param name="App">Full path of the program. Many games share a file name like Game.exe.</param>
/// <param name="Name">Name to show to the user.</param>
/// <param name="From">Language of the program.</param>
/// <param name="To">Language of the translation.</param>
/// <param name="Part">The part of its window to translate.</param>
public sealed record AppProfile(string App, string Name, string From, string To, RelativeRect Part)
{
    /// <summary>More parts of the window to translate at the same time. Missing when there are none.</summary>
    public IReadOnlyList<RelativeRect>? OtherParts { get; init; }

    public string Languages => $"{From} → {To}".ToUpperInvariant();

    /// <summary>All the chosen parts of an open window of this program.</summary>
    public IReadOnlyList<Target> PlacesIn(IAppWindow window) =>
        [.. new[] { Part }.Concat(OtherParts ?? []).Select(part => Target.PartOf(window, part))];
}

/// <summary>Programs in which the live translation starts by itself, kept in a JSON file.</summary>
public sealed class AppProfiles
{
    private readonly string _path;
    private List<AppProfile> _profiles;

    public AppProfiles(string? path = null)
    {
        _path = path ?? Path.Combine(Settings.DefaultFolder, "apps.json");
        _profiles = JsonFile.Load<List<AppProfile>>(_path) ?? [];
    }

    /// <summary>Raised after every change.</summary>
    public event Action? Changed;

    public IReadOnlyList<AppProfile> All => _profiles;

    public AppProfile? Find(string? app) => _profiles.Find(profile => IsSame(profile.App, app));

    /// <summary>Adds a profile or replaces the one of the same program.</summary>
    public void Set(AppProfile profile) =>
        Save([.. _profiles.Where(other => !IsSame(other.App, profile.App)), profile]);

    public void Remove(string app) => Save([.. _profiles.Where(profile => !IsSame(profile.App, app))]);

    private static bool IsSame(string? app, string? other) =>
        string.Equals(app, other, StringComparison.OrdinalIgnoreCase);

    private void Save(IEnumerable<AppProfile> profiles)
    {
        _profiles = [.. profiles.OrderBy(profile => profile.Name, StringComparer.CurrentCultureIgnoreCase)];
        JsonFile.Save(_path, _profiles);
        Changed?.Invoke();
    }
}
