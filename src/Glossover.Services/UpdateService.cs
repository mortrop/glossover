using System.Reflection;
using Velopack;
using Velopack.Sources;

namespace Glossover.Services;

/// <summary>
/// Looks for a new version once a day and downloads it. It is installed when the user
/// asks for it, or when the app starts the next time.
/// </summary>
public sealed class UpdateService : IDisposable
{
    private static readonly TimeSpan FirstCheck = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan Interval = TimeSpan.FromDays(1);

    private readonly UpdateManager _manager;
    private readonly Timer _timer;
    private VelopackAsset? _ready;
    private bool _isEnabled;

    public UpdateService()
    {
        var source = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(attribute => attribute.Key == "UpdateSource").Value!;
        _manager = source.StartsWith("https://github.com/", StringComparison.Ordinal)
            ? new UpdateManager(new GithubSource(source, accessToken: null, prerelease: false))
            : new UpdateManager(source);
        _timer = new Timer(async _ => await CheckAsync());
    }

    /// <summary>Raised on any thread when a new version has been downloaded.</summary>
    public event Action? Ready;

    /// <summary>The downloaded version, or null.</summary>
    public string? ReadyVersion => _ready?.Version.ToString();

    /// <summary>Does nothing in a copy that was not installed, such as a build from the sources.</summary>
    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            if (value == _isEnabled) return;
            _isEnabled = value;
            if (_manager.IsInstalled) _timer.Change(value ? FirstCheck : Timeout.InfiniteTimeSpan, Interval);
        }
    }

    /// <summary>Installs the new version and starts it as soon as this process ends.</summary>
    /// <param name="argument">Given to the new version.</param>
    public void InstallAfterExit(string argument) =>
        _manager.WaitExitThenApplyUpdates(_ready!, silent: true, restart: true, [argument]);

    public void Dispose() => _timer.Dispose();

    private async Task CheckAsync()
    {
        try
        {
            if (await _manager.CheckForUpdatesAsync() is not { } update) return;
            if (update.TargetFullRelease.Version == _ready?.Version) return;

            await _manager.DownloadUpdatesAsync(update);
            _ready = update.TargetFullRelease;
            Ready?.Invoke();
        }
        catch (Exception)
        {
            // No connection, for example. The next check comes tomorrow.
        }
    }
}
