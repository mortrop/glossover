using Glossover.Core.Translation;
using Glossover.Engines.Translation;

namespace Glossover.Services;

/// <summary>Something that the user still has to enter.</summary>
public enum OnlineGap
{
    None,
    Address,
    Model,
    Key,
}

/// <summary>
/// The online service chosen by the user, and how much of it was used this month.
/// Only the numbers are kept, never the texts.
/// </summary>
public sealed class OnlineEngine : IUsageMeter
{
    // Longer than most answers take, but short enough not to block the translation
    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(20);

    private readonly string _settingsPath;
    private readonly string _usagePath;
    private readonly TimeProvider _clock;
    private readonly HttpClient _http;
    private readonly Lock _lock = new();
    private Usage _usage;

    public OnlineEngine(TimeProvider clock, string? folder = null, HttpMessageHandler? handler = null)
    {
        _clock = clock;
        _settingsPath = Path.Combine(folder ?? Services.Settings.DefaultFolder, "online.json");
        _usagePath = Path.Combine(folder ?? Services.Settings.DefaultFolder, "online-usage.json");
        _http = new HttpClient(handler ?? new SocketsHttpHandler { AllowAutoRedirect = false }) { Timeout = LongestWait };
        Settings = JsonFile.Load<OnlineSettings>(_settingsPath) ?? new OnlineSettings();
        _usage = JsonFile.Load<Usage>(_usagePath) ?? new Usage("", 0);
    }

    /// <summary>Raised after the settings were changed.</summary>
    public event Action? Changed;

    public OnlineSettings Settings { get; private set; }

    public OnlineGap Gap
    {
        get
        {
            var account = Settings.Account;
            if (account.Uri is null) return OnlineGap.Address;
            if (string.IsNullOrWhiteSpace(account.Model)) return OnlineGap.Model;
            return OnlineService.Find(Settings.Service).KeyPage is not null && account.ReadKey() is null ? OnlineGap.Key : OnlineGap.None;
        }
    }

    /// <summary>Whether the user has turned it on and entered everything.</summary>
    public bool IsReady => Settings.IsEnabled && Gap == OnlineGap.None;

    /// <summary>Tokens used since the beginning of this month.</summary>
    public long UsedThisMonth
    {
        get
        {
            lock (_lock) return _usage.Month == Month ? _usage.Tokens : 0;
        }
    }

    public bool CanSend => Settings.MonthlyLimit is not { } limit || UsedThisMonth < limit;

    private string Month => _clock.GetLocalNow().ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);

    public void Save(OnlineSettings settings)
    {
        Settings = settings;
        JsonFile.Save(_settingsPath, settings);
        Changed?.Invoke();
    }

    /// <summary>Returns null when the user has not turned it on or has not entered everything.</summary>
    /// <param name="from">Language of the texts.</param>
    /// <param name="to">Language of the translation.</param>
    /// <param name="isDialogue">Whether the texts follow each other, like subtitles.</param>
    public ITranslator? Create(string from, string to, bool isDialogue = false) =>
        ChooseModel() is { } model ? new OnlineTranslator(_http, model, this, from, to, isDialogue ? _clock : null) : null;

    /// <summary>Returns null when the user has not turned it on or has not entered everything.</summary>
    /// <param name="from">Language of the texts.</param>
    /// <param name="to">Language of the explanations.</param>
    public OnlineExplainer? CreateExplainer(string from, string to) =>
        ChooseModel() is { } model ? new OnlineExplainer(_http, model, this, from, to) : null;

    public void Add(long tokens)
    {
        lock (_lock)
        {
            _usage = new Usage(Month, UsedThisMonth + tokens);
            try
            {
                JsonFile.Save(_usagePath, _usage);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // The number is still right until the app is closed
            }
        }
    }

    private OnlineModel? ChooseModel()
    {
        if (!IsReady) return null;
        var account = Settings.Account;
        return new OnlineModel(account.Uri!, account.Model.Trim(), account.ReadKey());
    }

    private sealed record Usage(string Month, long Tokens);
}
