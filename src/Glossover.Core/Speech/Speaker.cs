namespace Glossover.Core.Speech;

/// <summary>Reads texts aloud with the voices of the system.</summary>
public abstract class Speaker
{
    private readonly Lock _lock = new();
    private readonly Lazy<Task<IReadOnlySet<string>>> _languages;
    private Task _work = Task.CompletedTask;
    private bool _isSpeaking;

    protected Speaker()
    {
        // Starting the speech takes a while, so it waits until somebody needs it
        _languages = new(() => Task.Run<IReadOnlySet<string>>(() =>
        {
            try
            {
                return FindLanguages().Select(ToVoice).ToHashSet();
            }
            catch (Exception)
            {
                // Without the speech of the system there is only nothing to click
                return new HashSet<string>();
            }
        }));
    }

    /// <summary>Whether the system has a voice for a language.</summary>
    public async Task<bool> CanSpeakAsync(string language) => (await _languages.Value).Contains(ToVoice(language));

    /// <summary>Starts to read, and stops what was read before.</summary>
    public void Speak(string text, string language)
    {
        lock (_lock) _isSpeaking = true;
        Run(() =>
        {
            Silence();
            Say(text, ToVoice(language));
        });
    }

    public void Stop()
    {
        lock (_lock)
        {
            if (!_isSpeaking) return;
            _isSpeaking = false;
        }

        Run(Silence);
    }

    /// <summary>Finds codes such as "en", "pt-BR" or "cmn".</summary>
    protected abstract IEnumerable<string> FindLanguages();

    /// <summary>Starts to read without waiting for the end.</summary>
    protected abstract void Say(string text, string language);

    protected abstract void Silence();

    // The models call some languages by other codes than the systems do
    private static string ToVoice(string language) => language.Split('-', '_')[0].ToLowerInvariant() switch
    {
        "cmn" => "zh",
        "no" => "nb",
        "hbs" => "hr",
        var code => code,
    };

    // One after another, and not on the thread of the windows
    private void Run(Action action)
    {
        lock (_lock)
        {
            _work = _work.ContinueWith(
                _ =>
                {
                    try
                    {
                        action();
                    }
                    catch (Exception)
                    {
                        // The voice may have been removed, or there is nothing to play the sound
                    }
                },
                TaskScheduler.Default);
        }
    }
}
