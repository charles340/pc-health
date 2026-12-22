using PcHealth.Core.Settings;

namespace PcHealth.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "pc-health-tests", Guid.NewGuid().ToString("N"));

    private string SettingsPath => Path.Combine(_folder, "settings.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void A_missing_file_gives_the_defaults()
    {
        var store = new SettingsStore(SettingsPath);
        var settings = store.Load();
        Assert.False(settings.CheckOnStart);
        Assert.Null(store.LoadError);
    }

    [Fact]
    public void Saved_settings_load_back()
    {
        var store = new SettingsStore(SettingsPath);

        Assert.True(store.Save(new AppSettings { CheckOnStart = true }));

        Assert.True(store.Load().CheckOnStart);
    }

    [Fact]
    public void The_file_is_readable_json()
    {
        new SettingsStore(SettingsPath).Save(new AppSettings { CheckOnStart = true });
        Assert.Contains("\"checkOnStart\": true", File.ReadAllText(SettingsPath));
    }

    [Fact]
    public void A_broken_file_is_kept_as_a_copy_and_the_defaults_are_used()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(SettingsPath, "{ this is not json");
        var store = new SettingsStore(SettingsPath);

        var settings = store.Load();

        Assert.False(settings.CheckOnStart);
        Assert.NotNull(store.LoadError);
        Assert.Equal("{ this is not json", File.ReadAllText(SettingsPath + ".bad"));
    }

    [Fact]
    public void Saving_to_a_place_that_cannot_be_written_reports_failure_without_throwing()
    {
        // A file where the folder should be makes creating the folder fail.
        Directory.CreateDirectory(_folder);
        string blocker = Path.Combine(_folder, "blocker");
        File.WriteAllText(blocker, "");
        var store = new SettingsStore(Path.Combine(blocker, "settings.json"));

        Assert.False(store.Save(new AppSettings()));
    }

    [Fact]
    public void The_default_file_lives_in_the_users_app_data_folder()
    {
        Assert.EndsWith(Path.Combine("PcHealth", "settings.json"), SettingsStore.DefaultPath);
    }
}
