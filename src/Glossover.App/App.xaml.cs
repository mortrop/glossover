using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Glossover.App.Live;
using Glossover.App.Preferences;
using Glossover.App.Services;
using Glossover.App.Snapshot;
using Glossover.App.Tray;
using Glossover.Windows;
using NotifyIcon = System.Windows.Forms.NotifyIcon;

namespace Glossover.App;

/// <summary>Runs in the tray and connects the hotkey, the panel and the translation.</summary>
public partial class App : Application
{
    // Time for a closed window to disappear from the screen
    private const int CloseDelay = 150;

    private static readonly TimeSpan IdleTime = TimeSpan.FromMinutes(2);

    private readonly Mutex _instance = new(false, "Glossover.SingleInstance");

    // Set by a second copy, which then quits
    private readonly EventWaitHandle _openPanel = new(false, EventResetMode.AutoReset, "Glossover.OpenPanel");
    private Settings _settings = new();
    private TranslationService _translation = null!;
    private UpdateService _updates = null!;
    private NotifyIcon _icon = null!;
    private HwndSource _messages = null!;
    private Hotkey? _snapshotKey;
    private Hotkey? _liveKey;
    private SnapshotWindow? _snapshot;
    private LiveWindow? _live;
    private TrayPanel? _panel;
    private SettingsWindow? _settingsWindow;
    private string _status = Strings.Loading;

    /// <summary>Do not open the panel, because the app was not started by the user.</summary>
    public bool IsQuiet { get; init; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (!_instance.WaitOne(0))
        {
            _openPanel.Set();
            Shutdown();
            return;
        }

        _settings = Settings.Load();
        Strings.Use(_settings.InterfaceLanguage);
        _translation = new TranslationService(_settings.ModelsFolder, IdleTime) { IsAccurate = _settings.IsAccurate };
        _translation.StatusChanged += status => Dispatcher.BeginInvoke(() => ShowStatus(status));

        using var stream = GetResourceStream(new Uri("Glossover.ico", UriKind.Relative)).Stream;
        _icon = new NotifyIcon { Icon = new(stream), Text = "Glossover", Visible = true };
        _icon.MouseUp += (_, _) => Dispatcher.BeginInvoke(TogglePanel);

        _messages = new HwndSource(new HwndSourceParameters("Glossover.Messages") { WindowStyle = 0 });
        _messages.AddHook(OnMessage);
        RegisterShortcuts();

        _updates = new UpdateService { IsEnabled = _settings.ChecksForUpdates };
        _updates.Ready += () => Dispatcher.BeginInvoke(OfferUpdate);

        ThreadPool.RegisterWaitForSingleObject(
            _openPanel, (_, _) => Dispatcher.BeginInvoke(TogglePanel), null, Timeout.Infinite, executeOnlyOnce: false);

        Prepare();
        if (!IsQuiet) TogglePanel();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _live?.Close();
        ReleaseShortcuts();
        _messages?.Dispose();
        _icon?.Dispose();
        _translation?.Dispose();
        _updates?.Dispose();
        _instance.Dispose();
        _openPanel.Dispose();
        base.OnExit(e);
    }

    private nint OnMessage(nint window, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (_snapshotKey?.Matches(message, wParam) == true)
        {
            handled = true;
            TakeSnapshot(isForLive: false);
        }
        else if (_liveKey?.Matches(message, wParam) == true)
        {
            handled = true;
            ToggleLive();
        }

        return 0;
    }

    private Hotkey? Register(Shortcut? shortcut) =>
        shortcut is null ? null : Hotkey.TryRegister(_messages.Handle, shortcut.Modifiers, shortcut.VirtualKey);

    private void RegisterShortcuts()
    {
        ReleaseShortcuts();
        _snapshotKey = Register(_settings.AreaShortcut);
        _liveKey = Register(_settings.LiveShortcut);
    }

    private void ReleaseShortcuts()
    {
        _snapshotKey?.Dispose();
        _liveKey?.Dispose();
        _snapshotKey = _liveKey = null;
    }

    private void TakeSnapshot(bool isForLive)
    {
        if (_snapshot is not null) return;

        // Load the models while the user is still selecting
        Prepare();
        var monitor = ScreenCapture.CurrentMonitor();
        var (from, to) = (_settings.From, _settings.To);
        _snapshot = new SnapshotWindow(
            monitor,
            ScreenCapture.Take(monitor),
            $"{from.ToUpperInvariant()} → {to.ToUpperInvariant()}",
            DesktopWindow.All(),
            isForLive,
            (picture, token) => _translation.TranslateAsync(picture, from, to, token));
        _snapshot.LiveRequested += StartLive;
        _snapshot.Closed += (_, _) =>
        {
            _snapshot = null;
            if (_live is not null) _live.IsPaused = false;
        };

        // Live translation must not read the frozen picture
        if (_live is not null) _live.IsPaused = true;
        _snapshot.Show();
    }

    private void ToggleLive()
    {
        if (_live is null) TakeSnapshot(isForLive: true);
        else _live.Close();
    }

    private async void StartLive(Target target)
    {
        _live?.Close();
        await Task.Delay(CloseDelay);
        if (_live is not null) return;

        _live = new LiveWindow(target, (live, frame, token) => _translation.RunAsync(
            _settings.From, _settings.To,
            (reader, translator) =>
            {
                live.Process(frame, reader, translator);
                return true;
            },
            token));
        _live.ShowShortcut(_settings.LiveShortcut?.ToString());
        _live.Closed += (_, _) => _live = null;
        _live.Show();
    }

    private void TogglePanel()
    {
        if (_panel is not null) return;

        _panel = new TrayPanel(_settings, _status, _live is not null);
        _panel.Closed += (_, _) => _panel = null;
        _panel.QuitRequested += Shutdown;
        _panel.SettingsRequested += OpenSettings;
        _panel.UpdateRequested += () =>
        {
            _updates.InstallAfterExit();
            Shutdown();
        };
        _panel.LanguagesChanged += (from, to) =>
        {
            _settings = _settings with { From = from, To = to };
            _settings.Save();
            _live?.Restart();
            Prepare();
        };
        // Wait until the panel is gone from the screen before taking a picture of it
        _panel.TranslateRequested += async () =>
        {
            await Task.Delay(CloseDelay);
            TakeSnapshot(isForLive: false);
        };
        _panel.LiveRequested += async () =>
        {
            await Task.Delay(CloseDelay);
            ToggleLive();
        };
        OfferUpdate();
        _panel.Show();
    }

    private void OfferUpdate()
    {
        if (_updates.ReadyVersion is { } version) _panel?.OfferUpdate(version);
    }

    private void OpenSettings()
    {
        if (_settingsWindow is not null)
        {
            _settingsWindow.Activate();
            return;
        }

        var window = _settingsWindow = new SettingsWindow(_settings, shortcut =>
        {
            using var hotkey = Register(shortcut);
            return hotkey is not null;
        });
        window.RecordingChanged += isRecording =>
        {
            if (isRecording) ReleaseShortcuts();
            else UseNewShortcuts();
        };
        window.Changed += ApplySettings;
        window.Closed += (_, _) =>
        {
            _settingsWindow = null;

            // The window may have been closed while it was waiting for keys
            UseNewShortcuts();
        };
        window.Show();
        window.Activate();
    }

    private void UseNewShortcuts()
    {
        RegisterShortcuts();
        _live?.ShowShortcut(_settings.LiveShortcut?.ToString());
        ShowStatus(_translation.Status);
    }

    private void ApplySettings(Settings settings)
    {
        var previous = _settings;

        // The languages may have been changed in the tray panel in the meantime
        _settings = settings with { From = previous.From, To = previous.To };
        _settings.Save();

        if (settings.InterfaceLanguage != previous.InterfaceLanguage)
        {
            Strings.Use(settings.InterfaceLanguage);
            _settingsWindow?.Close();
            OpenSettings();
            Prepare();
        }

        _updates.IsEnabled = settings.ChecksForUpdates;
        if (settings.IsAccurate != previous.IsAccurate)
        {
            _translation.IsAccurate = settings.IsAccurate;
            _live?.Restart();
            Prepare();
        }
    }

    // Problems are shown as the status in the panel.
    private async void Prepare()
    {
        try
        {
            await _translation.PrepareAsync(_settings.From, _settings.To);
        }
        catch (Exception)
        {
        }
    }

    private void ShowStatus(string status)
    {
        var taken = _snapshotKey is null ? _settings.AreaShortcut : null;
        taken ??= _liveKey is null ? _settings.LiveShortcut : null;
        _status = taken is not null && status == Strings.Ready ? Strings.ShortcutTaken(taken.ToString()) : status;
        _panel?.ShowStatus(_status);
    }
}
