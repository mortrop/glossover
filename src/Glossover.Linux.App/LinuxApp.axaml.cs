using System.Net.NetworkInformation;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Avalonia.Threading;
using Glossover.Core.Imaging;
using Glossover.Core.Overlay;
using Glossover.Core.Screen;
using Glossover.Core.Translation;
using Glossover.Linux.App.Controls;
using Glossover.Linux.App.Live;
using Glossover.Linux.App.Preferences;
using Glossover.Linux.App.Reply;
using Glossover.Linux.App.Snapshot;
using Glossover.Linux.App.Tray;
using Glossover.Linux.App.Tutorial;
using Glossover.Linux.Shortcuts;
using Glossover.Services;

namespace Glossover.Linux.App;

/// <summary>Runs in the tray and connects the commands, the panel and the translation.</summary>
public sealed partial class LinuxApp : Application
{
    /// <summary>The name by which the desktop knows windows of this app.</summary>
    public const string WindowClass = "glossover";

    // Time for a hidden window to disappear from the screen
    private const int CloseDelay = 100;

    private static readonly TimeSpan IdleTime = TimeSpan.FromMinutes(2);

    private readonly CommandSocket _commands;
    private readonly string _firstCommand;
    private readonly GlossaryStore _glossaries = new();
    private readonly TranslationHistory _history = new(TimeProvider.System);
    private IDesktopShortcuts? _shortcuts;
    private Settings _settings = new();
    private IDesktop? _desktop;
    private OnlineEngine _online = null!;
    private TranslationService _translation = null!;
    private ReplyTranslator _replies = null!;
    private AppProfiles _profiles = null!;
    private UpdateService _updates = null!;
    private TrayIcon _icon = null!;
    private bool _usesShortcuts;
    private SdlGamepads? _gamepads;
    private DispatcherTimer? _gamepadTimer;

    // One on every monitor. Empty when nothing is being chosen.
    private IReadOnlyList<SnapshotWindow> _snapshots = [];
    private bool _isTakingSnapshot;
    private LiveGroup? _live;
    private TextWindow? _textWindow;

    // What was marked last, to translate it again
    private Target? _lastPlace;

    // The program under the live translation. Its languages may differ from the settings.
    // Null when the user is trying the translation in the tutorial.
    private IAppWindow? _liveApp;
    private (string From, string To) _liveLanguages;

    // Live translation was turned off in this window, so it must not start there by itself
    private IAppWindow? _stoppedApp;
    private TrayPanel? _panel;
    private SettingsWindow? _settingsWindow;
    private GlossaryWindow? _glossaryWindow;
    private HistoryWindow? _historyWindow;
    private OnlineWindow? _onlineWindow;
    private ReplyWindow? _replyWindow;
    private TutorialWindow? _tutorial;
    private string _status = "";

    /// <param name="commands">Commands of other copies.</param>
    /// <param name="firstCommand">What to do after the start, or an empty text.</param>
    public LinuxApp(CommandSocket commands, string firstCommand) =>
        (_commands, _firstCommand) = (commands, firstCommand);

    // Whether shortcuts work, or null when this desktop has none for programs
    private bool? ShortcutState => _shortcuts is null ? null : _usesShortcuts;

    private (string From, string To) Languages =>
        _live is null ? (_settings.From, _settings.To) : _liveLanguages;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime lifetime) return;
        lifetime.Exit += (_, _) => CleanUp();
        AppDomain.CurrentDomain.UnhandledException += (_, problem) => ErrorReport.Save(problem.ExceptionObject);

        _settings = Settings.Load();
        Strings.Use(_settings.InterfaceLanguage);
        Strings.Desktop = CurrentDesktop.Name;
        _status = Strings.Loading;
        _shortcuts = Desktop.FindShortcuts(command => Dispatcher.UIThread.Post(() => Run(command)));
        _usesShortcuts = _shortcuts?.AreAdded == true;

        // The app may have been moved since the last start
        if (_usesShortcuts) AddShortcuts();

        _online = new OnlineEngine(TimeProvider.System);
        var modelsFolder = _settings.ModelsFolder ?? Settings.DefaultModelsFolder;
        _translation = new TranslationService(modelsFolder, IdleTime, _glossaries, _online, LanguageDetector.Detect)
        {
            IsAccurate = _settings.IsAccurate,
        };
        _replies = new ReplyTranslator(modelsFolder, IdleTime, _glossaries, _online);
        _translation.StatusChanged += status => Dispatcher.UIThread.Post(() => ShowStatus(status));
        _glossaries.Changed += async () =>
        {
            await _replies.RefreshAsync();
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
        Connect();
        UpdateGamepadShortcut();

        _updates = new UpdateService { IsEnabled = _settings.ChecksForUpdates };
        _updates.Ready += () => Dispatcher.UIThread.Post(OfferUpdate);

        ShowIcon();
        Prepare();
        NetworkChange.NetworkAvailabilityChanged += (_, e) => Dispatcher.UIThread.Post(() =>
        {
            if (e.IsAvailable && _translation.Status == Strings.Offline) Prepare();
        });

        _commands.Received += command => Dispatcher.UIThread.Post(() => Run(command));
        _commands.Start();
        if (_firstCommand == AppCommand.Panel && _desktop is not null && !_settings.HasSeenTutorial) OpenTutorial();
        else Run(_firstCommand);
    }

    private void Connect()
    {
        _desktop = Desktop.Open(WindowClass);
        if (_desktop is not null)
            _desktop.ForegroundChanged += () => Dispatcher.UIThread.Post(StartInRememberedApp);
    }

    private void CleanUp()
    {
        _live?.Close();
        StopGamepadShortcut();
        _icon.Dispose();
        _updates.Dispose();
        _desktop?.Dispose();
        _translation.Dispose();
        _replies.Dispose();
    }

    private void Quit() => (ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown();

    private void ShowIcon()
    {
        NativeMenuItem Item(string text, string command)
        {
            var item = new NativeMenuItem(text);
            item.Click += (_, _) => Run(command);
            return item;
        }

        using var picture = AssetLoader.Open(new Uri("avares://glossover/Glossover.png"));
        _icon ??= new TrayIcon { Icon = new WindowIcon(picture), ToolTipText = "Glossover" };

        // Some desktops open the menu also with the left button
        _icon.Menu =
        [
            Item("Glossover", AppCommand.Panel),
            new NativeMenuItemSeparator(),
            Item(Strings.TranslateArea, AppCommand.Area),
            Item(Strings.TranslateLive, AppCommand.Live),
            Item(Strings.Reply, AppCommand.Reply),
            new NativeMenuItemSeparator(),
            Item(Strings.Quit, AppCommand.Quit),
        ];
        if (_icon.IsVisible && TrayIcon.GetIcons(this) is not null) return;
        _icon.Clicked += (_, _) => Run(AppCommand.Panel);
        TrayIcon.SetIcons(this, [_icon]);
    }

    private void Run(string command)
    {
        // As when the user chooses the command in the panel. Otherwise it would keep the keyboard.
        if (command != AppCommand.Panel) _panel?.Close();

        // Right after login the desktop may have been too busy to answer
        if (_desktop is null && command is not (AppCommand.Quit or ""))
        {
            Connect();
            ShowStatus(_translation.Status);
        }

        switch (command)
        {
            case AppCommand.Area: TakeSnapshot(isForLive: false); break;
            case AppCommand.Again: TranslateAgain(); break;
            case AppCommand.Live: ToggleLive(); break;
            case AppCommand.Original: _live?.ShowsOriginal = !_live.ShowsOriginal; break;
            case AppCommand.Reply: OpenReply(); break;
            case AppCommand.Panel: TogglePanel(); break;
            case AppCommand.Quit: Quit(); break;
        }
    }

    private bool AddShortcuts()
    {
        var wanted = new (Shortcut? Keys, string Name, string Command)[]
        {
            (_settings.AreaShortcut, Strings.TranslateArea, AppCommand.Area),
            (_settings.AgainShortcut, Strings.TranslateAgain, AppCommand.Again),
            (_settings.LiveShortcut, Strings.TranslateLive, AppCommand.Live),
            (_settings.OriginalShortcut, Strings.LiveOriginal, AppCommand.Original),
            (_settings.ReplyShortcut, Strings.Reply, AppCommand.Reply),
        };
        return _shortcuts?.Set([.. wanted.Where(one => one.Keys is not null).Select(one =>
            new DesktopShortcut(one.Keys!.Modifiers, one.Keys.Key, one.Name, one.Command))]) == true;
    }

    private void SwitchShortcuts(bool isOn)
    {
        var isDone = isOn ? AddShortcuts() : _shortcuts?.Set([]) == true;
        if (isDone) _usesShortcuts = isOn;
        else ShowStatus(Strings.FileFailed);
        ShowLiveShortcuts();
        _tutorial?.ShowSettings(_settings, ShortcutState);
    }

    private void UpdateGamepadShortcut()
    {
        StopGamepadShortcut();
        var command = _settings.GamepadAction switch
        {
            GamepadAction.Again => AppCommand.Again,
            GamepadAction.Live => AppCommand.Live,
            _ => null,
        };
        if (command is null) return;

        _gamepads = SdlGamepads.TryOpen();
        _settingsWindow?.ShowGamepadAvailability(_gamepads is not null);
        if (_gamepads is not { } gamepads) return;

        _gamepadTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(40) };
        _gamepadTimer.Tick += (_, _) =>
        {
            if (gamepads.ShortcutPressed() && _settingsWindow?.IsActive != true) Run(command);
        };
        _gamepadTimer.Start();
    }

    private void StopGamepadShortcut()
    {
        _gamepadTimer?.Stop();
        _gamepadTimer = null;
        _gamepads?.Dispose();
        _gamepads = null;
    }

    private (string From, string To) LanguagesInFront() =>
        _live is null && _profiles.Find(_desktop?.Foreground?.Program) is { } profile
            ? (profile.From, profile.To)
            : Languages;

    private async void TranslateAgain()
    {
        if (_desktop is null) return;
        if (_snapshots.Count > 0)
        {
            CloseSnapshots();
            await Task.Delay(CloseDelay);
        }

        // The window may have been closed, minimised or covered since then
        var area = _lastPlace?.CurrentArea ?? default;
        var isInView = !area.IsEmpty && _lastPlace?.Window?.IsInView(area) != false;
        TakeSnapshot(isForLive: false, isInView ? _lastPlace : null);
    }

    private async void TakeSnapshot(bool isForLive, Target? place = null, bool isAdding = false)
    {
        if (_desktop is null)
        {
            TogglePanel();
            return;
        }

        if (_snapshots.Count > 0 || _isTakingSnapshot) return;
        _isTakingSnapshot = true;
        try
        {
            await ShowSnapshotsAsync(_desktop, isForLive, place, isAdding);
        }
        finally
        {
            _isTakingSnapshot = false;
        }
    }

    private async Task ShowSnapshotsAsync(IDesktop desktop, bool isForLive, Target? place, bool isAdding)
    {
        var (from, to) = LanguagesInFront();

        // Load the models while the user is still selecting
        Prepare(from, to);
        var windows = desktop.Windows;
        if (_tutorial is { IsActive: true } && desktop.OwnForeground is { } own) windows = [own, .. windows];
        var monitors = desktop.Monitors;
        if (place is not null) monitors = [.. monitors.Where(monitor => Contains(monitor.Bounds, place.CurrentArea)).Take(1)];

        // The translation must not be in the picture
        if (_live is not null)
        {
            _live.IsPaused = true;
            await Task.Delay(CloseDelay);
        }

        var pictures = await Task.WhenAll(monitors.Select(monitor => Task.Run(() => desktop.Take(monitor))));
        var snapshots = new List<SnapshotWindow>();
        foreach (var (monitor, picture) in monitors.Zip(pictures))
        {
            if (picture is null) continue;
            var snapshot = new SnapshotWindow(
                desktop,
                monitor.Bounds,
                picture,
                $"{from.ToUpperInvariant()} → {to.ToUpperInvariant()}",
                windows,
                isForLive,
                _settings.Look,
                async (part, token) =>
                {
                    var result = await _translation.TranslateAsync(part, from, to, token);
                    Remember(result);
                    if (result.Count > 0) _tutorial?.Complete(TutorialStep.Area);
                    return result;
                },
                (text, start, length, token) => _translation.ExplainAsync(text, start, length, from, to, token));
            snapshot.Chosen += target =>
            {
                _lastPlace = target;
                CloseSnapshots(except: snapshot);
            };
            snapshot.Corrected += term => Correct(term, _translation.Resolve(from), to);
            snapshot.PinRequested += (pinned, area) => new PinnedWindow(pinned, area).Show();
            snapshot.LiveRequested += target =>
            {
                _stoppedApp = null;
                StartLive(target, windows, (from, to), isAdding);
            };
            snapshot.Closed += (_, _) =>
            {
                // Those on the other monitors close when the user has chosen this one
                if (_snapshots.Contains(snapshot)) CloseSnapshots();
            };
            snapshots.Add(snapshot);
        }

        if (snapshots.Count == 0)
        {
            ShowStatus(Strings.Failed);
            if (_live is not null) _live.IsPaused = false;
            return;
        }

        _snapshots = snapshots;
        foreach (var snapshot in snapshots) snapshot.Show();
        if (place is not null) await snapshots[0].SelectAsync(place);
    }

    private static bool Contains(PixelRect monitor, PixelRect area) =>
        !monitor.Intersect(new PixelRect(area.X + area.Width / 2, area.Y + area.Height / 2, 1, 1)).IsEmpty;

    private void CloseSnapshots(SnapshotWindow? except = null)
    {
        var open = _snapshots;
        _snapshots = except is null ? [] : [except];
        foreach (var snapshot in open.Where(snapshot => snapshot != except)) snapshot.Close();
        if (_snapshots.Count == 0 && _live is not null) _live.IsPaused = false;
    }

    private void Correct(Term term, string from, string to)
    {
        try
        {
            _glossaries.Save(from, to, _glossaries.Load(from, to).With([term]));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            ShowStatus(Strings.FileFailed);
        }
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
        if (_live is null) TakeSnapshot(isForLive: true);
    }

    // Only a window can be read without the translations over it, so a place belongs to the one under it
    private void StartLive(Target place, IReadOnlyList<IAppWindow> windows, (string From, string To) languages, bool isAdding)
    {
        if (place.Window is null)
        {
            if (windows.FirstOrDefault(window => Contains(window.Bounds, place.Area)) is not { } window)
            {
                ShowStatus(Strings.LiveNeedsWindow);
                TogglePanel();
                return;
            }

            place = Target.PartOf(window, RelativeRect.Of(place.Area.Intersect(window.Bounds), window.Bounds));
        }

        StartLive(isAdding && _live is not null ? LiveGroup.Add(_live.Places, place) : [place], languages);
    }

    private void StartLive(IReadOnlyList<Target> places, (string From, string To) languages)
    {
        var stopped = _stoppedApp;
        _live?.Close();
        _stoppedApp = stopped;

        _liveLanguages = languages;
        _liveApp = places[0].Window?.Program == WindowClass ? null : places[0].Window;
        var live = _live = new LiveGroup(places, place => new LiveWindow(place, _desktop!, (live, frame, token) => _translation.RunAsync(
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
        ShowLiveShortcuts();
        live.ShownChanged += () =>
        {
            _textWindow?.Update(live.Shown);
            _textWindow?.BringToFront();
        };
        live.WindowRequested += () => ShowLiveInWindow(!_settings.IsLiveInWindow);
        live.Translated += blocks =>
        {
            var added = blocks.ToList();
            Remember(added);
            if (added.Count > 0) _tutorial?.Complete(TutorialStep.Live);
            _replyWindow?.BringToFront();
        };
        live.RememberChanged += isRemembered =>
        {
            if (isRemembered) Remember(live.Places);
            else if (_liveApp?.Program is { } app) _profiles.Remove(app);
        };
        live.AddRequested += () => TakeSnapshot(isForLive: true, isAdding: true);
        live.PlaceRemoved += () =>
        {
            if (_profiles.Find(_liveApp?.Program) is not null) Remember(live.Places);
        };
        live.Closed += () =>
        {
            _live = null;
            _stoppedApp = _liveApp;

            // The same window stays when another place is added
            Dispatcher.UIThread.Post(ShowTextWindow);
        };

        // The user has chosen a new place in a program that is already remembered
        if (_profiles.Find(_liveApp?.Program) is not null) Remember(places);
        else ShowApp();
        live.Show();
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
        window.Closing += (_, e) =>
        {
            // The user has closed it, and not the app, so the translations go back over the text
            if (_textWindow != window || e.CloseReason != WindowCloseReason.WindowClosing) return;
            _textWindow = null;
            ShowLiveInWindow(false);
        };
        window.Show();
        window.Update(_live.Shown);
    }

    private void ShowLiveShortcuts() => _live?.ShowShortcuts(
        _usesShortcuts ? _settings.LiveShortcut?.ToString() : null,
        _usesShortcuts ? _settings.OriginalShortcut?.ToString() : null);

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
            .Where((place, i) => i == 0 || window.Equals(place.Window))
            .Select(place => place.Part)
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
        if (_snapshots.Count > 0 || _isTakingSnapshot || _profiles.All.Count == 0) return;
        if (_desktop?.Foreground is not { } window || window.Equals(_stoppedApp)) return;
        if (_profiles.Find(window.Program) is not { } profile || window.Bounds.IsEmpty) return;

        // Do not replace a translation that the user has started somewhere else
        if (_live is not null && (_profiles.Find(_liveApp?.Program) is not { } current || current == profile)) return;
        StartLive(profile.PlacesIn(window), (profile.From, profile.To));
    }

    private void TogglePanel()
    {
        if (_panel is not null)
        {
            _panel.Activate();
            return;
        }

        var (from, to) = Languages;
        _panel = new TrayPanel(
            _settings with { From = from, To = to }, _status, _live is not null, ShortcutState);
        _panel.Closed += (_, _) => _panel = null;
        _panel.LanguagesChanged += ChangeLanguages;
        _panel.Chosen += async action =>
        {
            // The panel must not be in the picture
            await Task.Delay(CloseDelay);
            Run(action);
        };
        PauseLiveUnder(_panel);
        _panel.Show();
        _panel.Activate();
        OfferUpdate();
    }

    private void OfferUpdate()
    {
        if (_updates.ReadyVersion is { } version) _panel?.OfferUpdate(version);
    }

    private void Run(PanelAction action)
    {
        switch (action)
        {
            case PanelAction.TranslateArea: TakeSnapshot(isForLive: false); break;
            case PanelAction.TranslateLive: ToggleLive(); break;
            case PanelAction.Reply: OpenReply(); break;
            case PanelAction.AddShortcuts:
                SwitchShortcuts(true);
                TogglePanel();
                break;
            case PanelAction.Update:
                _updates.InstallAfterExit(Autostart.QuietArgument);
                Quit();
                break;
            case PanelAction.OpenGlossary:
                var (from, to) = (_translation.Resolve(Languages.From), Languages.To);
                if (_glossaryWindow is { } open && (open.From != from || open.To != to)) open.Close();
                Open(ref _glossaryWindow, () => new GlossaryWindow(_glossaries, from, to), () => _glossaryWindow = null);
                break;
            case PanelAction.OpenHistory:
                Open(ref _historyWindow, () => new HistoryWindow(_history), () => _historyWindow = null);
                break;
            case PanelAction.OpenOnline:
                Open(ref _onlineWindow, () => new OnlineWindow(_online), () => _onlineWindow = null);
                break;
            case PanelAction.OpenSettings: OpenSettings(); break;
            case PanelAction.Quit: Quit(); break;
        }
    }

    // Shows a window, or the one that is already open
    private void Open<T>(ref T? window, Func<T> create, Action forget)
        where T : GlassWindow
    {
        if (window is null)
        {
            window = create();
            window.Closed += (_, _) => forget();
            PauseLiveUnder(window);
            window.Show();
        }

        window.Activate();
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
            _tutorial?.ShowSettings(_settings, ShortcutState);
        }

        _live?.Restart();
        Prepare();
    }

    private void OpenTutorial()
    {
        if (_tutorial is null)
        {
            _tutorial = new TutorialWindow(_settings, ShortcutState, _status)
            {
                AreShortcutsOptional = _shortcuts?.IsOptional == true,
            };
            _tutorial.LanguagesChanged += ChangeLanguages;
            _tutorial.ShortcutsSwitched += SwitchShortcuts;
            _tutorial.TranslateRequested += () => TakeSnapshot(isForLive: false);
            _tutorial.LiveRequested += ToggleLive;
            _tutorial.ReplyRequested += OpenReply;
            _tutorial.PracticeEnded += () =>
            {
                if (_liveApp is null) _live?.Close();
            };

            // This also shows what the icon opens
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

    private void OpenReply()
    {
        if (_replyWindow is not null)
        {
            _replyWindow.Focus();
            return;
        }

        if (_desktop is not { } desktop) return;

        // From the language of the user to the language of the program in front
        var (other, from) = LanguagesInFront();
        var to = _translation.Resolve(other);
        _replyWindow = new ReplyWindow(
            desktop,
            MonitorInUse(),
            $"{from} → {to}".ToUpperInvariant(),
            (text, download, token) => _replies.TranslateAsync(text, from, to, download, token));
        _replyWindow.Closed += (_, _) =>
        {
            _replyWindow = null;
            _tutorial?.FocusAnswer();
        };
        _replyWindow.Show();
    }

    private PixelRect MonitorInUse()
    {
        if (_desktop?.Monitors is not { Count: > 0 } monitors) return default;
        var front = (_desktop.Foreground ?? _desktop.OwnForeground)?.Bounds ?? default;
        return (monitors.FirstOrDefault(monitor => Contains(monitor.Bounds, front)) ?? monitors[0]).Bounds;
    }

    // The live translation lies on top of everything, so it would cover the window. One without
    // a program was started in the tutorial, where the user is trying it.
    private void PauseLiveUnder(Window window)
    {
        void Pause(bool isPaused)
        {
            if (_live is not null && _snapshots.Count == 0) _live.IsPaused = isPaused && _liveApp is not null;
        }

        window.Activated += (_, _) => Pause(true);
        window.Deactivated += (_, _) => Pause(false);
        window.Closed += (_, _) => Pause(false);
    }

    private void OpenSettings() => Open(
        ref _settingsWindow,
        () =>
        {
            var window = new SettingsWindow(_settings, _shortcuts, _usesShortcuts, _profiles);
            window.ShowGamepadAvailability(_settings.GamepadAction is GamepadAction.Again or GamepadAction.Live
                ? _gamepads is not null
                : SdlGamepads.IsInstalled());
            window.ShortcutsSwitched += SwitchShortcuts;
            window.RecordingChanged += isRecording =>
            {
                if (!_usesShortcuts) return;
                if (isRecording) _shortcuts?.Set([]);
                else AddShortcuts();
            };
            window.Changed += ApplySettings;
            window.TutorialRequested += () =>
            {
                // Both show whether the shortcuts are on
                window.Close();
                OpenTutorial();
            };
            return window;
        },
        () => _settingsWindow = null);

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
            ShowIcon();
            if (_usesShortcuts) AddShortcuts();
            Prepare();
        }

        _updates.IsEnabled = settings.ChecksForUpdates;
        ShowLiveShortcuts();
        _tutorial?.ShowSettings(_settings, ShortcutState);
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
        _status = _desktop is null ? Strings.DesktopNotSupported : status;
        _panel?.ShowStatus(_status);
        _tutorial?.ShowStatus(_status);
    }
}
