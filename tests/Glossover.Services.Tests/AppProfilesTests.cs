using Glossover.Core.Imaging;

namespace Glossover.Services.Tests;

public sealed class AppProfilesTests : IDisposable
{
    private static readonly AppProfile Game =
        new(@"C:\Games\One\Game.exe", "One", "ja", "pl", new RelativeRect(0, 0.75, 1, 0.25));

    private readonly string _folder = Directory.CreateTempSubdirectory("glossover-").FullName;

    private string FilePath => Path.Combine(_folder, "apps.json");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Are_the_same_after_saving_and_loading()
    {
        new AppProfiles(FilePath).Set(Game);

        Assert.Equal(Game, Assert.Single(new AppProfiles(FilePath).All));
    }

    [Fact]
    public void Keeps_more_places_of_one_program()
    {
        var tasks = new RelativeRect(0.8, 0.1, 0.2, 0.4);
        new AppProfiles(FilePath).Set(Game with { OtherParts = [tasks] });

        Assert.Equal([tasks], Assert.Single(new AppProfiles(FilePath).All).OtherParts);
    }

    [Fact]
    public void Games_with_the_same_file_name_are_separate()
    {
        var profiles = new AppProfiles(FilePath);
        profiles.Set(Game);

        Assert.Equal(Game, profiles.Find(@"c:\games\one\game.exe"));
        Assert.Null(profiles.Find(@"C:\Games\Two\Game.exe"));
        Assert.Null(profiles.Find(null));
    }

    [Fact]
    public void Setting_again_replaces_the_profile()
    {
        var profiles = new AppProfiles(FilePath);
        profiles.Set(Game);
        profiles.Set(Game with { From = "en" });

        Assert.Equal("en", Assert.Single(profiles.All).From);
    }

    [Fact]
    public void Removed_profiles_are_gone_after_loading()
    {
        var profiles = new AppProfiles(FilePath);
        profiles.Set(Game);
        profiles.Remove(Game.App);

        Assert.Empty(new AppProfiles(FilePath).All);
    }
}
