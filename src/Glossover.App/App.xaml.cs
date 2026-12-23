using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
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

    private static readonly TimeSpan IdleTime = TimeSpan.FromMinutes(2);

    private readonly Mutex _instance = new(false, "Glossover.SingleInstance");
    private Settings _settings = new();
    private TranslationService _translation = null!;
    private NotifyIcon _icon = null!;
    private HwndSource _messages = null!;
    private Hotkey? _hotkey;
    private SnapshotWindow? _snapshot;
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
        _hotkey = Hotkey.TryRegister(_messages.Handle, HotkeyModifiers.Alt, KeyQ);

        Prepare();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hotkey?.Dispose();
        _messages?.Dispose();
        _icon?.Dispose();
        _translation?.Dispose();
        _instance.Dispose();
        base.OnExit(e);
    }

    private nint OnMessage(nint window, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (_hotkey?.Matches(message, wParam) == true)
        {
            handled = true;
            TakeSnapshot();
        }

        return 0;
    }

    private void TakeSnapshot()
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
            (picture, token) => _translation.TranslateAsync(picture, from, to, token));
        _snapshot.Closed += (_, _) => _snapshot = null;
        _snapshot.Show();
    }

    private void TogglePanel()
    {
        if (_panel is not null) return;

        _panel = new TrayPanel(_settings, _status);
        _panel.Closed += (_, _) => _panel = null;
        _panel.QuitRequested += Shutdown;
        _panel.LanguagesChanged += (from, to) =>
        {
            _settings = _settings with { From = from, To = to };
            _settings.Save();
            Prepare();
        };
        // Wait until the panel is gone from the screen before taking a picture of it
        _panel.TranslateRequested += async () =>
        {
            await Task.Delay(100);
            TakeSnapshot();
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
        _status = _hotkey is null && status == Strings.Ready ? Strings.HotkeyTaken : status;
        _panel?.ShowStatus(_status);
    }
}
