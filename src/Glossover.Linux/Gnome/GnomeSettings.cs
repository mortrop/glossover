using System.Runtime.InteropServices;

namespace Glossover.Linux.Gnome;

/// <summary>A group of settings of GNOME, which are kept by the library GIO.</summary>
internal sealed partial class GnomeSettings : IDisposable
{
    private readonly nint _settings;
    private readonly nint _description;

    private GnomeSettings(nint settings, nint description) => (_settings, _description) = (settings, description);

    /// <summary>Returns null when this system does not have such a group.</summary>
    /// <param name="group">The name of the group.</param>
    /// <param name="path">Its place, if there can be many groups with this name.</param>
    public static GnomeSettings? TryOpen(string group, string? path = null)
    {
        if (!NativeLibrary.TryLoad("libgio-2.0.so.0", out _)) return null;

        // Opening a group that does not exist would end the app
        var description = FindDescription(DefaultSource(), group, 1);
        if (description == 0) return null;
        return new GnomeSettings(Open(description, 0, path), description);
    }

    /// <summary>Waits until everything is written.</summary>
    public static void Save() => Synchronize();

    public string GetText(string name)
    {
        var text = GetText(_settings, name);
        var result = Marshal.PtrToStringUTF8(text) ?? "";
        Free(text);
        return result;
    }

    public bool SetText(string name, string value) => SetText(_settings, name, value) != 0;

    public string[] GetList(string name)
    {
        var list = GetList(_settings, name);
        var result = new List<string>();
        for (var i = 0; Marshal.ReadIntPtr(list, i * nint.Size) is not 0 and var text; i++) result.Add(Marshal.PtrToStringUTF8(text)!);
        FreeList(list);
        return [.. result];
    }

    public bool SetList(string name, IEnumerable<string> values) => SetList(_settings, name, [.. values, null]) != 0;

    public void Reset(string name) => Reset(_settings, name);

    /// <summary>Everything in the group as text, for example ['&lt;Alt&gt;F4'].</summary>
    public IEnumerable<string> GetAll()
    {
        var names = ListNames(_description);
        var result = new List<string>();
        for (var i = 0; Marshal.ReadIntPtr(names, i * nint.Size) is not 0 and var name; i++)
        {
            var value = GetValue(_settings, Marshal.PtrToStringUTF8(name)!);
            var text = Print(value, 0);
            result.Add(Marshal.PtrToStringUTF8(text)!);
            Free(text);
            ReleaseValue(value);
        }

        FreeList(names);
        return result;
    }

    public void Dispose()
    {
        Release(_settings);
        ReleaseDescription(_description);
    }

    [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_settings_schema_source_get_default")]
    private static partial nint DefaultSource();

    [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_settings_schema_source_lookup", StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint FindDescription(nint source, string group, int alsoInParents);

    [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_settings_schema_list_keys")]
    private static partial nint ListNames(nint description);

    [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_settings_schema_unref")]
    private static partial void ReleaseDescription(nint description);

    [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_settings_new_full", StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint Open(nint description, nint backend, string? path);

    [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_settings_get_string", StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint GetText(nint settings, string name);

    [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_settings_set_string", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int SetText(nint settings, string name, string value);

    [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_settings_get_strv", StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint GetList(nint settings, string name);

    [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_settings_set_strv", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int SetList(nint settings, string name, string?[] values);

    [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_settings_get_value", StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint GetValue(nint settings, string name);

    [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_settings_reset", StringMarshalling = StringMarshalling.Utf8)]
    private static partial void Reset(nint settings, string name);

    [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_settings_sync")]
    private static partial void Synchronize();

    [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_object_unref")]
    private static partial void Release(nint item);

    [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_variant_print")]
    private static partial nint Print(nint value, int withTypes);

    [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_variant_unref")]
    private static partial void ReleaseValue(nint value);

    [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_free")]
    private static partial void Free(nint memory);

    [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_strfreev")]
    private static partial void FreeList(nint list);
}
