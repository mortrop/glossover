using Glossover.App.Services;

namespace Glossover.App.Tests;

public sealed class SettingsTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("glossover-").FullName;

    private string FilePath => Path.Combine(_folder, "settings.json");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Are_the_same_after_saving_and_loading()
    {
        var settings = new Settings
        {
            From = "ja",
            To = "pl",
            InterfaceLanguage = "pl",
            AreaShortcut = Shortcut.TryParse("Ctrl+Shift+T"),
            LiveShortcut = null,
            IsAccurate = true,
            HasSeenTutorial = true,
        };

        settings.Save(FilePath);

        Assert.Equal(settings, Settings.Load(FilePath));
        Assert.Single(Directory.GetFiles(_folder));
    }

    [Fact]
    public void Files_from_older_versions_get_the_default_shortcuts()
    {
        File.WriteAllText(FilePath, """{ "From": "de", "To": "pl" }""");

        var settings = Settings.Load(FilePath);

        Assert.Equal("de", settings.From);
        Assert.Equal("Alt+W", settings.LiveShortcut?.ToString());
    }

    [Fact]
    public void A_broken_shortcut_does_not_reset_the_rest()
    {
        File.WriteAllText(FilePath, """{ "From": "de", "AreaShortcut": "Alt+Nothing" }""");

        var settings = Settings.Load(FilePath);

        Assert.Equal("de", settings.From);
        Assert.Null(settings.AreaShortcut);
    }

    [Fact]
    public void A_file_that_cannot_be_written_does_not_close_the_app()
    {
        var path = Path.Combine(_folder, "settings.json");
        new Settings { From = "ja" }.Save(path);
        using var other = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);

        new Settings { From = "ko" }.Save(path);

        Assert.Equal("ja", Settings.Load(path).From);
    }

    [Fact]
    public void A_damaged_file_gives_the_defaults()
    {
        File.WriteAllText(FilePath, "{ oops");

        Assert.Equal(new Settings(), Settings.Load(FilePath));
    }
}
