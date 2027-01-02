using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Threading;
using Glossover.App.Live;
using Glossover.App.Preferences;
using Glossover.App.Reply;
using Glossover.App.Snapshot;
using Glossover.App.Tray;
using Glossover.App.Tutorial;
using Glossover.Core.Imaging;
using Glossover.Core.Overlay;
using Glossover.Core.Screen;
using Glossover.Core.Translation;
using Glossover.Services;
using Glossover.Windows;
using NotifyIcon = System.Windows.Forms.NotifyIcon;

namespace Glossover.App;

/// <summary>Runs in the tray and connects the hotkey, the panel and the translation.</summary>
public partial class App : Application
{
    // Time for a closed window to disappear from the screen
    private const int CloseDelay = 150;

    // A shortcut held longer than this is only for a quick look
    private static readonly TimeSpan PressTime = TimeSpan.FromMilliseconds(350);
    private static readonly TimeSpan KeyCheck = TimeSpan.FromMilliseconds(20);

    private static readonly TimeSpan IdleTime = TimeSpan.FromMinutes(2);

    private readonly Mutex _instance = new(false, "Glossover.SingleInstance");

    // Set by a second copy, which then quits
    private readonly EventWaitHandle _openPanel = new(false, EventResetMode.AutoReset, "Glossover.OpenPanel");
    private Settings _settings = new();
    private OnlineEngine _online = null!;
    private TranslationService _translation = null!;
    private ReplyTranslator _replies = null!;
    private UpdateService _updates = null!;
    private NotifyIcon _icon = null!;
    private HwndSource _messages = null!;
    private Hotkey? _snapshotKey;
    private Hotkey? _againKey;
    private Hotkey? _liveKey;
    private Hotkey? _originalKey;
    private Hotkey? _replyKey;
    private DispatcherTimer? _gamepadTimer;
    private ForegroundWatcher? _foreground;
    private AppProfiles _profiles = null!;
    private readonly GlossaryStore _glossaries = new();
    private readonly TranslationHistory _history = new(TimeProvider.System);
    private SnapshotWindow? _snapshot;
    private LiveGroup? _live;
    private TextWindow? _textWindow;

    // What was marked last, to translate it again
    private Target? _lastPlace;

    // The program under the live translation. Its languages may differ from the settings.
    private IAppWindow? _liveApp;
    private (string From, string To) _liveLanguages;

    // Live translation was turned off in this window, so it must not start there by itself
    private IAppWindow? _stoppedApp;
    private bool _isStarting;
    private TrayPanel? _panel;
    private SettingsWindow? _settingsWindow;
    private GlossaryWindow? _glossaryWindow;
    private HistoryWindow? _historyWindow;
    private OnlineWindow? _onlineWindow;
    private ReplyWindow? _replyWindow;
    private TutorialWindow? _tutorial;
    private string _status = Strings.Loading;

    /// <summary>Do not open the panel, because the app was not started by the user.</summary>
    public bool IsQuiet { get; init; }

    private (string From, string To) Languages =>
        _live is null ? (_settings.From, _settings.To) : _liveLanguages;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        AppDomain.CurrentDomain.UnhandledException += (_, problem) => ErrorReport.Save(problem.ExceptionObject);
        if (!_instance.WaitOne(0))
        {
            _openPanel.Set();
            Shutdown();
            return;
        }

        _settings = Settings.Load();
        Strings.Use(_settings.InterfaceLanguage);
        // The same character may look different in Chinese and Japanese, so WPF has to know the language
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement), new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(Strings.Language)));
        _online = new OnlineEngine(TimeProvider.System);
        var modelsFolder = _settings.ModelsFolder ?? Settings.DefaultModelsFolder;
        _translation = new TranslationService(modelsFolder, IdleTime, _glossaries, _online, LanguageDetector.Detect)
        {
            IsAccurate = _settings.IsAccurate,
        };
        _replies = new ReplyTranslator(modelsFolder, IdleTime, _glossaries, _online);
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

        _glossaries.Changed += async () =>
        {
            await _translation.RefreshAsync();
            _live?.Restart();
        };
        _online.Changed += async () =>
        {
            await _replies.RefreshAsync();
            await _translation.RefreshAsync();
            _live?.Restart();
        };
        _profiles = new AppProfiles();
        _profiles.Changed += ShowApp;
        _foreground = new ForegroundWatcher();
        _foreground.Changed += StartInRememberedApp;
        UpdateGamepadShortcut();

        Prepare();
        NetworkChange.NetworkAvailabilityChanged += (_, e) => Dispatcher.BeginInvoke(() =>
        {
            if (e.IsAvailable && _translation.Status == Strings.Offline) Prepare();
        });
        StartInRememberedApp();
        if (IsQuiet) return;
        if (_settings.HasSeenTutorial) TogglePanel();
        else OpenTutorial();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _live?.Close();
        ReleaseShortcuts();
        _gamepadTimer?.Stop();
        _foreground?.Dispose();
        _messages?.Dispose();
        _icon?.Dispose();
        _translation?.Dispose();
        _replies?.Dispose();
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
        else if (_againKey?.Matches(message, wParam) == true)
        {
            handled = true;
            TranslateAgain();
        }
        else if (_liveKey?.Matches(message, wParam) == true)
        {
            handled = true;
            ToggleLive();
        }
        else if (_originalKey?.Matches(message, wParam) == true)
        {
            handled = true;
            ShowOriginal(_originalKey);
        }
        else if (_replyKey?.Matches(message, wParam) == true)
        {
            handled = true;
            OpenReply();
        }

        return 0;
    }

    private Hotkey? Register(Shortcut? shortcut) =>
        shortcut is null ? null : Hotkey.TryRegister(_messages.Handle, shortcut.Modifiers, shortcut.Key);

    private void RegisterShortcuts()
    {
        ReleaseShortcuts();
        _snapshotKey = Register(_settings.AreaShortcut);
        _liveKey = Register(_settings.LiveShortcut);
        _replyKey = Register(_settings.ReplyShortcut);
        _againKey = Register(_settings.AgainShortcut);
        _originalKey = Register(_settings.OriginalShortcut);
    }

    private void ReleaseShortcuts()
    {
        _snapshotKey?.Dispose();
        _againKey?.Dispose();
        _liveKey?.Dispose();
        _originalKey?.Dispose();
        _replyKey?.Dispose();
        _snapshotKey = _againKey = _liveKey = _originalKey = _replyKey = null;
    }

    private void UpdateGamepadShortcut()
    {
        _gamepadTimer?.Stop();
        _gamepadTimer = null;
        var action = _settings.GamepadAction;
        if (action is not (GamepadAction.Again or GamepadAction.Live)) return;

        var gamepads = new XInputGamepads();
        _gamepadTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(40) };
        _gamepadTimer.Tick += (_, _) =>
        {
            if (!gamepads.ShortcutPressed() || _settingsWindow?.IsActive == true) return;
            _panel?.Close();
            if (action == GamepadAction.Again) TranslateAgain();
            else ToggleLive();
        };
        _gamepadTimer.Start();
    }

    private (string From, string To) LanguagesInFront() =>
        _live is null && _profiles.Find(DesktopWindow.Foreground()?.Program) is { } profile
            ? (profile.From, profile.To)
            : Languages;

    private async void TranslateAgain()
    {
        if (_snapshot is not null)
        {
            _snapshot.Close();
            await Task.Delay(CloseDelay);
        }

        // The window may have been closed, minimised or covered since then
        var area = _lastPlace?.CurrentArea ?? default;
        area = area.Intersect(ScreenCapture.MonitorOf(area));
        var isInView = !area.IsEmpty && _lastPlace?.Window?.IsInView(area) != false;
        TakeSnapshot(isForLive: false, isInView ? _lastPlace : null);
    }

    private void TakeSnapshot(bool isForLive, Target? place = null, bool isAdding = false)
    {
        if (_snapshot is not null) return;

        var (from, to) = LanguagesInFront();

        // Load the models while the user is still selecting
        Prepare(from, to);
        var monitor = place is null ? ScreenCapture.CurrentMonitor() : ScreenCapture.MonitorOf(place.CurrentArea);
        _snapshot = new SnapshotWindow(
            monitor,
            ScreenCapture.Take(monitor),
            $"{from.ToUpperInvariant()} → {to.ToUpperInvariant()}",
            DesktopWindow.All(),
            isForLive,
            async (picture, token) =>
            {
                var result = await _translation.TranslateAsync(picture, from, to, token);
                Remember(result);
                if (result.Count > 0) _tutorial?.Complete(TutorialStep.Area);
                return result;
            },
            (text, start, length, token) => _translation.ExplainAsync(text, start, length, from, to, token),
            place)
        {
            Look = _settings.Look,
        };
        _snapshot.Chosen += target => _lastPlace = target;
        _snapshot.Corrected += term =>
        {
            var source = _translation.Resolve(from);
            try
            {
                _glossaries.Save(source, to, _glossaries.Load(source, to).With([term]));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                ShowStatus(Strings.FileFailed);
            }
        };
        _snapshot.LiveRequested += target =>
        {
            _stoppedApp = null;
            StartLive(isAdding && _live is not null ? LiveGroup.Add(_live.Places, target) : [target], (from, to));
        };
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
        if (_live is not null)
        {
            _live.Close();
            return;
        }

        // In a remembered program the same place is turned on again
        _stoppedApp = null;
        StartInRememberedApp();
        if (!_isStarting) TakeSnapshot(isForLive: true);
    }

    // Pressing the keys switches, and holding them switches back at the end
    private async void ShowOriginal(Hotkey key)
    {
        if (_live is not { } live) return;

        live.ShowsOriginal = !live.ShowsOriginal;
        var watch = Stopwatch.StartNew();
        while (key.IsHeld) await Task.Delay(KeyCheck);
        if (watch.Elapsed > PressTime) live.ShowsOriginal = !live.ShowsOriginal;
    }

    private async void StartLive(IReadOnlyList<Target> places, (string From, string To) languages)
    {
        var stopped = _stoppedApp;
        _live?.Close();
        _stoppedApp = stopped;
        _isStarting = true;
        await Task.Delay(CloseDelay);
        _isStarting = false;
        if (_live is not null) return;

        _liveLanguages = languages;
        _liveApp = places[0].Window ?? DesktopWindow.At(places[0].Area);
        var group = _live = new LiveGroup(places, place => new LiveWindow(place, (live, frame, token) => _translation.RunAsync(
            _liveLanguages.From, _liveLanguages.To,
            (reader, translator) =>
            {
                live.Process(frame, reader, translator, token);
                return true;
            },
            token)))
        {
            Look = _settings.Look,
            IsInWindow = _settings.IsLiveInWindow,
        };
        _live.ShownChanged += () =>
        {
            UpdateTextWindow(group);
            _textWindow?.BringToFront();
        };
        _live.WindowRequested += () => ShowLiveInWindow(!_settings.IsLiveInWindow);
        _live.ShowShortcuts(_settings.LiveShortcut?.ToString(), _settings.OriginalShortcut?.ToString());
        _live.Translated += blocks =>
        {
            var added = blocks.ToList();
            Remember(added);
            if (added.Count > 0) _tutorial?.Complete(TutorialStep.Live);
            _replyWindow?.BringToFront();
        };
        _live.RememberChanged += isRemembered =>
        {
            if (isRemembered) Remember(group.Places);
            else if (_liveApp?.Program is { } app) _profiles.Remove(app);
        };
        _live.AddRequested += () => TakeSnapshot(isForLive: true, isAdding: true);
        _live.PlaceRemoved += () =>
        {
            if (_profiles.Find(_liveApp?.Program) is not null) Remember(group.Places);
        };
        _live.Closed += async () =>
        {
            _live = null;
            _stoppedApp = _liveApp;

            // A splash screen may have closed after the main window was opened
            await Task.Delay(CloseDelay);
            StartInRememberedApp();

            // The same window stays when another place is added
            if (!_isStarting) ShowTextWindow();
        };

        // The user has chosen a new place in a program that is already remembered
        if (_profiles.Find(_liveApp?.Program) is not null) Remember(places);
        else ShowApp();
        _live.Show();
        ShowTextWindow();
    }

    private void ShowLiveInWindow(bool isInWindow)
    {
        _settings = _settings with { IsLiveInWindow = isInWindow };
        _settings.Save();
        if (_live is not null) _live.IsInWindow = isInWindow;
        ShowTextWindow();
    }

    // Opens or closes the window with the translations
    private void ShowTextWindow()
    {
        var isNeeded = _live is not null && _settings.IsLiveInWindow;
        if (isNeeded == _textWindow is not null) return;
        if (!isNeeded)
        {
            var open = _textWindow;
            _textWindow = null;
            open?.Close();
            return;
        }

        var window = _textWindow = new TextWindow(
            _settings.LiveWindow,
            _live!.Places[0].CurrentArea,
            (text, start, length, token) => _translation.ExplainAsync(
                text, start, length, _liveLanguages.From, _liveLanguages.To, token))
        {
            Look = _settings.Look,
        };
        window.PlaceChanged += changed =>
        {
            _settings = _settings with { LiveWindow = changed };
            _settings.Save();
        };
        window.OverTextRequested += () => ShowLiveInWindow(false);
        window.Show();
        UpdateTextWindow(_live);
    }

    private void UpdateTextWindow(LiveGroup live) =>
        _textWindow?.Update(live.Shown, [.. live.Places.Select(place => place.CurrentArea)]);

    private void Remember(IEnumerable<TranslatedBlock> blocks)
    {
        // The top one ends up first in the list
        foreach (var block in blocks.Reverse()) _history.Add(block.Source.Text, block.Translation);
    }

    private void Remember(IReadOnlyList<Target> places)
    {
        if (_liveApp is not { Program: { } app, ProgramName: { } name } window) return;

        // Another program may be translated at the same time
        var parts = places
            .Where((place, i) => i == 0 || window.Equals(place.Window ?? DesktopWindow.At(place.Area)))
            .Select(place => place.Window is null ? RelativeRect.Of(place.Area, window.Bounds) : place.Part)
            .ToList();
        _profiles.Set(new AppProfile(app, name, _liveLanguages.From, _liveLanguages.To, parts[0])
        {
            OtherParts = parts.Count > 1 ? parts[1..] : null,
        });
    }

    private void ShowApp()
    {
        if (_liveApp is { Program: { } app, ProgramName: { } name })
            _live?.ShowApp(name, _profiles.Find(app) is not null);
    }

    private void StartInRememberedApp()
    {
        if (_isStarting || _snapshot is not null || _profiles.All.Count == 0) return;
        if (DesktopWindow.Foreground() is not { } window || window.Equals(_stoppedApp)) return;
        if (_profiles.Find(window.Program) is not { } profile || window.Bounds.IsEmpty) return;

        // Do not replace a translation that the user has started somewhere else
        if (_live is not null && (_profiles.Find(_liveApp?.Program) is not { } current || current == profile)) return;
        StartLive(profile.PlacesIn(window), (profile.From, profile.To));
    }

    private void TogglePanel()
    {
        if (_panel is not null) return;

        var (from, to) = Languages;
        _panel = new TrayPanel(_settings with { From = from, To = to }, _status, _live is not null);
        _panel.Closed += (_, _) => _panel = null;
        _panel.QuitRequested += Shutdown;
        _panel.SettingsRequested += OpenSettings;
        _panel.ReplyRequested += OpenReply;
        _panel.HistoryRequested += OpenHistory;
        _panel.OnlineRequested += OpenOnline;
        _panel.GlossaryRequested += () => OpenGlossary(_translation.Resolve(Languages.From), Languages.To);
        _panel.UpdateRequested += () =>
        {
            _updates.InstallAfterExit(Autostart.QuietArgument);
            Shutdown();
        };
        _panel.LanguagesChanged += (from, to) =>
        {
            ChangeLanguages(from, to);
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

    private void ChangeLanguages(string from, string to)
    {
        _liveLanguages = (from, to);
        if (_live is not null && _profiles.Find(_liveApp?.Program) is { } profile)
        {
            _profiles.Set(profile with { From = from, To = to });
        }
        else
        {
            _settings = _settings with { From = from, To = to };
            _settings.Save();
            _tutorial?.ShowSettings(_settings);
        }

        _live?.Restart();
        Prepare();
    }

    private void OfferUpdate()
    {
        if (_updates.ReadyVersion is { } version) _panel?.OfferUpdate(version);
    }

    private void OpenGlossary(string from, string to)
    {
        if (_glossaryWindow is { } open && (open.From != from || open.To != to)) open.Close();
        if (_glossaryWindow is null)
        {
            _glossaryWindow = new GlossaryWindow(_glossaries, from, to);
            _glossaryWindow.Closed += (_, _) => _glossaryWindow = null;
            PauseLiveUnder(_glossaryWindow);
            _glossaryWindow.Show();
        }

        _glossaryWindow.Activate();
    }

    private void OpenReply()
    {
        if (_replyWindow is not null)
        {
            _replyWindow.Activate();
            return;
        }

        // From the language of the user to the language of the program in front
        var (other, from) = LanguagesInFront();
        var to = _translation.Resolve(other);
        _replyWindow = new ReplyWindow(
            $"{from} → {to}".ToUpperInvariant(),
            (text, download, token) => _replies.TranslateAsync(text, from, to, download, token));
        _replyWindow.Closed += (_, _) => _replyWindow = null;
        _replyWindow.Show();
    }

    private void OpenTutorial()
    {
        if (_tutorial is null)
        {
            _tutorial = new TutorialWindow(_settings, _status);
            _tutorial.LanguagesChanged += ChangeLanguages;
            _tutorial.TranslateRequested += () => TakeSnapshot(isForLive: false);
            _tutorial.LiveRequested += ToggleLive;
            _tutorial.ReplyRequested += OpenReply;
            _tutorial.PracticeEnded += () =>
            {
                if (_liveApp is null) _live?.Close();
            };

            // This also shows where the panel is
            _tutorial.Finished += TogglePanel;
            _tutorial.Closed += (_, _) =>
            {
                _tutorial = null;
                _settings = _settings with { HasSeenTutorial = true };
                _settings.Save();
            };
            PauseLiveUnder(_tutorial);
            _tutorial.Show();
        }

        _tutorial.Activate();
    }

    private void OpenHistory()
    {
        if (_historyWindow is null)
        {
            _historyWindow = new HistoryWindow(_history);
            _historyWindow.Closed += (_, _) => _historyWindow = null;
            PauseLiveUnder(_historyWindow);
            _historyWindow.Show();
        }

        _historyWindow.Activate();
    }

    private void OpenOnline()
    {
        if (_onlineWindow is null)
        {
            _onlineWindow = new OnlineWindow(_online);
            _onlineWindow.Closed += (_, _) => _onlineWindow = null;
            PauseLiveUnder(_onlineWindow);
            _onlineWindow.Show();
        }

        _onlineWindow.Activate();
    }

    // The live translation lies on top of everything, so it would cover the window. One without
    // another app was started in a window of this app, where the user is trying it.
    private void PauseLiveUnder(Window window)
    {
        void Pause(bool isPaused)
        {
            if (_live is not null && _snapshot is null) _live.IsPaused = isPaused && _liveApp is not null;
        }

        window.Activated += (_, _) => Pause(true);
        window.Deactivated += (_, _) => Pause(false);
        window.Closed += (_, _) => Pause(false);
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
        }, _profiles);
        window.RecordingChanged += isRecording =>
        {
            if (isRecording) ReleaseShortcuts();
            else UseNewShortcuts();
        };
        window.Changed += ApplySettings;
        window.TutorialRequested += OpenTutorial;
        window.Closed += (_, _) =>
        {
            _settingsWindow = null;

            // The window may have been closed while it was waiting for keys
            UseNewShortcuts();
        };
        PauseLiveUnder(window);
        window.Show();
        window.Activate();
    }

    private void UseNewShortcuts()
    {
        RegisterShortcuts();
        _live?.ShowShortcuts(_settings.LiveShortcut?.ToString(), _settings.OriginalShortcut?.ToString());
        _tutorial?.ShowSettings(_settings);
        ShowStatus(_translation.Status);
    }

    private void ApplySettings(Settings settings)
    {
        var previous = _settings;

        // The languages may have been changed in the tray panel in the meantime
        _settings = settings with
        {
            From = previous.From,
            To = previous.To,
            HasSeenTutorial = previous.HasSeenTutorial,
            IsLiveInWindow = previous.IsLiveInWindow,
            LiveWindow = previous.LiveWindow,
        };
        _settings.Save();
        if (settings.GamepadAction != previous.GamepadAction) UpdateGamepadShortcut();

        if (settings.InterfaceLanguage != previous.InterfaceLanguage)
        {
            Strings.Use(settings.InterfaceLanguage);
            _settingsWindow?.Close();
            OpenSettings();
            Prepare();
        }

        _updates.IsEnabled = settings.ChecksForUpdates;
        if (_live is not null) _live.Look = settings.Look;
        _textWindow?.Look = settings.Look;
        if (settings.IsAccurate != previous.IsAccurate)
        {
            _translation.IsAccurate = settings.IsAccurate;
            _live?.Restart();
            Prepare();
        }
    }

    private void Prepare() => Prepare(Languages.From, Languages.To);

    // Problems are shown as the status in the panel.
    private async void Prepare(string from, string to)
    {
        try
        {
            await _translation.PrepareAsync(from, to);
        }
        catch (Exception)
        {
        }
    }

    private void ShowStatus(string status)
    {
        var taken = _snapshotKey is null ? _settings.AreaShortcut : null;
        taken ??= _againKey is null ? _settings.AgainShortcut : null;
        taken ??= _liveKey is null ? _settings.LiveShortcut : null;
        taken ??= _originalKey is null ? _settings.OriginalShortcut : null;
        taken ??= _replyKey is null ? _settings.ReplyShortcut : null;
        _status = taken is not null && status == Strings.Ready ? Strings.ShortcutTaken(taken.ToString()) : status;
        _panel?.ShowStatus(_status);
        _tutorial?.ShowStatus(_status);
    }
}
