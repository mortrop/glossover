using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Glossover.Engines.Text;

/// <summary>
/// Finds words in a text. Chinese, Japanese and Thai do not put spaces between them, so this needs
/// the dictionaries of ICU, which is a part of Windows and which .NET uses on Linux.
/// </summary>
public static unsafe class WordFinder
{
    private const int WordBreaks = 1;

    // All functions have the version at the end of their names, except on Windows
    private static readonly (nint Library, string Suffix) Icu = Load();

    /// <summary>Returns the word at a letter, or null between words.</summary>
    public static (int Start, int Length)? Find(string text, int index)
    {
        if (index < 0 || index >= text.Length || !IsInWord(text[index])) return null;
        return FindWithDictionary(text, index) ?? FindWithSpaces(text, index);
    }

    /// <summary>Returns the whole words that a marked part touches, or null when there are none.</summary>
    public static (int Start, int Length)? FindAll(string text, int start, int length)
    {
        var letters = Enumerable.Range(start, length).Where(index => IsInWord(text[index])).ToList();
        if (letters.Count == 0) return null;
        var (first, last) = (Find(text, letters[0])!.Value, Find(text, letters[^1])!.Value);
        return (first.Start, last.Start + last.Length - first.Start);
    }

    private static (int Start, int Length)? FindWithDictionary(string text, int index)
    {
        if (!TryGet("ubrk_open", out var open)
            || !TryGet("ubrk_following", out var following)
            || !TryGet("ubrk_previous", out var previous)
            || !TryGet("ubrk_close", out var close)) return null;

        fixed (char* letters = text)
        {
            var error = 0;
            var breaks = ((delegate* unmanaged<int, byte*, char*, int, int*, nint>)open)(
                WordBreaks, null, letters, text.Length, &error);

            // Numbers below zero are only warnings
            if (breaks == 0 || error > 0) return null;
            var end = ((delegate* unmanaged<nint, int, int>)following)(breaks, index);
            var start = ((delegate* unmanaged<nint, int>)previous)(breaks);
            ((delegate* unmanaged<nint, void>)close)(breaks);
            return start >= 0 && start <= index && index < end ? (start, end - start) : null;
        }
    }

    private static (int Start, int Length) FindWithSpaces(string text, int index)
    {
        var (start, end) = (index, index + 1);
        while (start > 0 && IsInWord(text[start - 1])) start--;
        while (end < text.Length && IsInWord(text[end])) end++;
        return (start, end - start);
    }

    // Also signs that belong to the letter before them, as in Thai and Hindi
    private static bool IsInWord(char c) => !char.IsWhiteSpace(c) && !char.IsPunctuation(c) && !char.IsSymbol(c);

    private static bool TryGet(string name, out nint function)
    {
        function = 0;
        return Icu.Library != 0 && NativeLibrary.TryGetExport(Icu.Library, name + Icu.Suffix, out function);
    }

    private static (nint Library, string Suffix) Load()
    {
        if (OperatingSystem.IsWindows())
        {
            NativeLibrary.TryLoad(
                "icu.dll", typeof(WordFinder).Assembly, DllImportSearchPath.System32, out var windows);
            return (windows, "");
        }

        // .NET has loaded it already, in the version that this system has
        using var process = Process.GetCurrentProcess();
        foreach (ProcessModule module in process.Modules)
        {
            if (!module.ModuleName.StartsWith("libicuuc.so.", StringComparison.Ordinal)) continue;
            if (!NativeLibrary.TryLoad(module.FileName, out var library)) continue;
            var suffix = "_" + module.ModuleName.Split('.')[2];
            return (library, NativeLibrary.TryGetExport(library, "ubrk_open" + suffix, out _) ? suffix : "");
        }

        return default;
    }
}
