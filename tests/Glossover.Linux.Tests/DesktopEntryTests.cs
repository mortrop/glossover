namespace Glossover.Linux.Tests;

/// <summary>The app in the list of programs that start at login, and in the menu.</summary>
public sealed class DesktopEntryTests : IDisposable
{
    private static readonly string[] Variables = ["XDG_CONFIG_HOME", "XDG_DATA_HOME"];

    private readonly string?[] _before = Array.ConvertAll(Variables, Environment.GetEnvironmentVariable);
    private readonly string _folder = Directory.CreateTempSubdirectory("glossover-").FullName;

    public DesktopEntryTests() => Array.ForEach(Variables, variable => Environment.SetEnvironmentVariable(variable, _folder));

    private string FilePath => Path.Combine(_folder, "autostart", "glossover.desktop");

    private string MenuPath => Path.Combine(_folder, "applications", "glossover.desktop");

    public void Dispose()
    {
        for (var i = 0; i < Variables.Length; i++) Environment.SetEnvironmentVariable(Variables[i], _before[i]);
        Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void Starts_at_login_when_the_user_wants_it()
    {
        Assert.False(Autostart.IsEnabled);
        Autostart.IsEnabled = true;
        Assert.True(Autostart.IsEnabled);
        Assert.Contains(Autostart.QuietArgument, File.ReadAllText(FilePath));
        Autostart.IsEnabled = false;
        Assert.False(File.Exists(FilePath));
    }

    [Fact]
    public void Autostart_is_off_when_another_copy_of_the_app_is_started()
    {
        Autostart.IsEnabled = true;
        File.WriteAllText(FilePath, File.ReadAllText(FilePath).Replace("Exec=", "Exec=/old", StringComparison.Ordinal));
        Assert.False(Autostart.IsEnabled);
    }

    [Fact]
    public void Can_be_added_to_the_menu_with_its_icon()
    {
        Assert.False(AppMenu.IsAdded);
        AppMenu.Remove();
        AppMenu.Add(new MemoryStream([1, 2, 3]));
        Assert.True(AppMenu.IsAdded);
        Assert.Contains("\nIcon=glossover\n", File.ReadAllText(MenuPath), StringComparison.Ordinal);
        var icon = Assert.Single(Directory.GetFiles(Path.Combine(_folder, "icons"), "glossover.png", SearchOption.AllDirectories));
        Assert.Equal(3, new FileInfo(icon).Length);

        AppMenu.Remove();
        Assert.False(File.Exists(MenuPath));
        Assert.False(File.Exists(icon));
    }
}
