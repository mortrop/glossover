using Glossover.Core.Overlay;

namespace Glossover.Services.Tests;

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
            IsLiveInWindow = true,
            LiveWindow = new WindowPlace(-1200, 80, 400.5, 300),
            HasSeenTutorial = true,
        };

        settings.Save(FilePath);

        Assert.Equal(settings, Settings.Load(FilePath));
        Assert.Single(Directory.GetFiles(_folder));
    }

    [Fact]
    public void A_copy_from_the_zip_file_keeps_its_files_next_to_the_app()
    {
        File.WriteAllText(Path.Combine(_folder, ".portable"), "");

        var folder = Settings.FolderFor(Path.Combine(_folder, "current") + Path.DirectorySeparatorChar);

        Assert.Equal(Path.Combine(_folder, "Data"), folder);
        Assert.True(Directory.Exists(folder));
    }

    [Fact]
    public void An_installed_copy_keeps_its_files_in_the_profile_of_the_user()
    {
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        var folder = Settings.FolderFor(Path.Combine(_folder, "current") + Path.DirectorySeparatorChar);

        Assert.Equal(Path.Combine(profile, "Glossover"), folder);
        Assert.Empty(Directory.GetFileSystemEntries(_folder));
    }

    [Fact]
    public void A_copy_from_the_zip_file_that_cannot_write_there_uses_the_profile_of_the_user()
    {
        File.WriteAllText(Path.Combine(_folder, ".portable"), "");
        File.WriteAllText(Path.Combine(_folder, "Data"), "a file in the way");

        var folder = Settings.FolderFor(Path.Combine(_folder, "current"));

        Assert.NotEqual(Path.Combine(_folder, "Data"), folder);
    }

    [Fact]
    public void The_default_folder_of_models_is_not_saved()
    {
        new Settings().Save(FilePath);

        Assert.Null(Settings.Load(FilePath).ModelsFolder);
        Assert.DoesNotContain("models", File.ReadAllText(FilePath));
    }

    [Fact]
    public void Files_from_older_versions_get_the_default_shortcuts()
    {
        File.WriteAllText(FilePath, """{ "From": "de", "To": "pl" }""");

        var settings = Settings.Load(FilePath);

        Assert.Equal("de", settings.From);
        Assert.Equal("Alt+W", settings.LiveShortcut?.ToString());
        Assert.Equal("Alt+Shift+Q", settings.AgainShortcut?.ToString());
        Assert.Equal("Alt+Shift+W", settings.OriginalShortcut?.ToString());
    }

    [Fact]
    public void The_look_is_kept_within_limits()
    {
        new Settings { TextSize = 1.25, Colors = LookColors.DarkOnLight }.Save(FilePath);
        Assert.Equal(new TextLook(1.25, LookColors.DarkOnLight), Settings.Load(FilePath).Look);

        File.WriteAllText(FilePath, """{ "TextSize": 90 }""");
        Assert.Equal(new TextLook(2, LookColors.Original), Settings.Load(FilePath).Look);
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

        // Something is in the way of the new file
        Directory.CreateDirectory(path + ".new");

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
