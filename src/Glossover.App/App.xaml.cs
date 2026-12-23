using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Glossover.App.Live;
using Glossover.App.Services;
using Glossover.App.Snapshot;
using Glossover.App.Tray;
using Glossover.Windows;
using NotifyIcon = System.Windows.Forms.NotifyIcon;

namespace Glossover.App;

/// <summary>Runs in the tray and connects the hotkey, the panel and the translation.</summary>
public partial class App : Application
{
    private const int KeyQ = 0x51;
    private const int KeyW = 0x57;

    // Time for a closed window to disappear from the screen
    private const int CloseDelay = 150;

    private static readonly TimeSpan IdleTime = TimeSpan.FromMinutes(2);

    private readonly Mutex _instance = new(false, "Glossover.SingleInstance");
    private Settings _settings = new();
    private TranslationService _translation = null!;
    private NotifyIcon _icon = null!;
    private HwndSource _messages = null!;
    private Hotkey? _snapshotKey;
    private Hotkey? _liveKey;
    private SnapshotWindow? _snapshot;
    private LiveWindow? _live;
    private TrayPanel? _panel;
    private string _status = Strings.Loading;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (!_instance.WaitOne(0))
        {
            Shutdown();
            return;
        }

        _settings = Settings.Load();
        _translation = new TranslationService(_settings.ModelsFolder, IdleTime);
        _translation.StatusChanged += status => Dispatcher.BeginInvoke(() => ShowStatus(status));

        using var stream = GetResourceStream(new Uri("Glossover.ico", UriKind.Relative)).Stream;
        _icon = new NotifyIcon { Icon = new(stream), Text = "Glossover", Visible = true };
        _icon.MouseUp += (_, _) => Dispatcher.BeginInvoke(TogglePanel);

        _messages = new HwndSource(new HwndSourceParameters("Glossover.Messages") { WindowStyle = 0 });
        _messages.AddHook(OnMessage);
        _snapshotKey = Hotkey.TryRegister(_messages.Handle, HotkeyModifiers.Alt, KeyQ);
        _liveKey = Hotkey.TryRegister(_messages.Handle, HotkeyModifiers.Alt, KeyW);

        Prepare();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _live?.Close();
        _snapshotKey?.Dispose();
        _liveKey?.Dispose();
        _messages?.Dispose();
        _icon?.Dispose();
        _translation?.Dispose();
        _instance.Dispose();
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
        _live.Closed += (_, _) => _live = null;
        _live.Show();
    }

    private void TogglePanel()
    {
        if (_panel is not null) return;

        _panel = new TrayPanel(_settings, _status, _live is not null);
        _panel.Closed += (_, _) => _panel = null;
        _panel.QuitRequested += Shutdown;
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
        _panel.Show();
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
        _status = (_snapshotKey is null || _liveKey is null) && status == Strings.Ready ? Strings.HotkeyTaken : status;
        _panel?.ShowStatus(_status);
    }
}
