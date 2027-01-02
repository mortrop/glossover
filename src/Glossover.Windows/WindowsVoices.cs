using System.Globalization;
using Glossover.Core.Speech;

namespace Glossover.Windows;

/// <summary>Reads aloud with the voices that Windows installs together with languages.</summary>
public sealed class WindowsVoices : Speaker
{
    // Windows keeps the older and the newer voices in two places, and both work the same way
    private static readonly string[] Places =
    [
        @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech_OneCore\Voices",
        @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech\Voices",
    ];

    private const int InBackground = 1;
    private const int StopEarlier = 2;
    private const int IsNotXml = 16;

    private readonly Dictionary<string, object> _voices = [];
    private dynamic? _speech;

    /// <summary>Saves the speech to a file instead of playing it, for tests.</summary>
    internal void Save(string path, string text, string language)
    {
        const int create = 3;
        dynamic file = Create("SAPI.SpFileStream");
        file.Open(path, create, false);
        dynamic speech = Create("SAPI.SpVoice");
        speech.AudioOutputStream = file;
        speech.Voice = (dynamic)_voices[language];
        speech.Speak(text, IsNotXml);
        file.Close();
    }

    protected override IEnumerable<string> FindLanguages()
    {
        foreach (var place in Places)
        {
            try
            {
                dynamic category = Create("SAPI.SpObjectTokenCategory");
                category.SetId(place, false);
                foreach (dynamic voice in category.EnumerateTokens("", ""))
                {
                    // Such as "409" or "409;9"
                    string languages = voice.GetAttribute("Language");
                    var number = int.Parse(languages.Split(';')[0], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                    _voices.TryAdd(CultureInfo.GetCultureInfo(number).TwoLetterISOLanguageName, (object)voice);
                }
            }
            catch (Exception)
            {
                // Not every Windows has both places
            }
        }

        return _voices.Keys;
    }

    protected override void Say(string text, string language)
    {
        _speech ??= Create("SAPI.SpVoice");
        _speech.Voice = (dynamic)_voices[language];
        _speech.Speak(text, InBackground | IsNotXml);
    }

    protected override void Silence() => _speech?.Speak("", InBackground | StopEarlier);

    private static object Create(string name) => Activator.CreateInstance(Type.GetTypeFromProgID(name, throwOnError: true)!)!;
}
