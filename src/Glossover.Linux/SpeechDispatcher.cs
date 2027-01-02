using System.Runtime.InteropServices;
using Glossover.Core.Speech;

namespace Glossover.Linux;

/// <summary>Reads aloud with Speech Dispatcher, which most desktops have for their screen readers.</summary>
public sealed unsafe partial class SpeechDispatcher : Speaker
{
    private const string Library = "libspeechd.so.2";
    private const int OneThread = 0;
    private const int TextPriority = 3;
    private const string JapaneseModule = "openjtalk";

    // The usual voice, eSpeak, calls every kanji a "Chinese letter" and reads Hebrew without vowels
    private static readonly string[] Unreadable = ["ja", "he"];

    private nint _connection;

    protected override IEnumerable<string> FindLanguages()
    {
        var connection = Open();
        try
        {
            var languages = new List<string>();
            var voices = ListVoices(connection);
            for (var voice = voices; voice != null && *voice != null; voice++)
            {
                if (Marshal.PtrToStringUTF8((*voice)->Language) is { } language) languages.Add(language);
            }

            if (voices != null) FreeVoices(voices);
            var isSimple = HasModule(connection, "espeak");
            return [.. languages.Distinct().Where(language => !isSimple || !Unreadable.Contains(language)),
                .. HasModule(connection, JapaneseModule) ? ["ja"] : Array.Empty<string>()];
        }
        finally
        {
            Close(connection);
        }
    }

    protected override void Say(string text, string language)
    {
        _connection = Open();
        if (language == "ja" && HasModule(_connection, JapaneseModule)) SetModule(_connection, JapaneseModule);
        _ = SetLanguage(_connection, language == "zh" ? "cmn" : language);
        _ = Say(_connection, TextPriority, text);
    }

    // The service ends by itself when nobody is connected
    protected override void Silence()
    {
        if (_connection == 0) return;
        _ = Cancel(_connection);
        Close(_connection);
        _connection = 0;
    }

    private static nint Open()
    {
        var connection = Open("Glossover", null, null, OneThread);
        return connection != 0 ? connection : throw new InvalidOperationException("Speech Dispatcher does not work.");
    }

    private static bool HasModule(nint connection, string name)
    {
        var modules = ListModules(connection);
        var isThere = false;
        for (var module = modules; module != null && *module != 0; module++)
        {
            isThere |= Marshal.PtrToStringUTF8(*module)?.StartsWith(name, StringComparison.Ordinal) == true;
        }

        if (modules != null) FreeModules(modules);
        return isThere;
    }

    private readonly record struct Voice(nint Name, nint Language, nint Variant);

    [LibraryImport(Library, EntryPoint = "spd_open", StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint Open(string client, string? connection, string? user, int mode);

    [LibraryImport(Library, EntryPoint = "spd_close")]
    private static partial void Close(nint connection);

    [LibraryImport(Library, EntryPoint = "spd_say", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int Say(nint connection, int priority, string text);

    [LibraryImport(Library, EntryPoint = "spd_cancel")]
    private static partial int Cancel(nint connection);

    [LibraryImport(Library, EntryPoint = "spd_set_language", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int SetLanguage(nint connection, string language);

    [LibraryImport(Library, EntryPoint = "spd_set_output_module", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int SetModule(nint connection, string module);

    [LibraryImport(Library, EntryPoint = "spd_list_synthesis_voices")]
    private static partial Voice** ListVoices(nint connection);

    [LibraryImport(Library, EntryPoint = "free_spd_voices")]
    private static partial void FreeVoices(Voice** voices);

    [LibraryImport(Library, EntryPoint = "spd_list_modules")]
    private static partial nint* ListModules(nint connection);

    [LibraryImport(Library, EntryPoint = "free_spd_modules")]
    private static partial void FreeModules(nint* modules);
}
