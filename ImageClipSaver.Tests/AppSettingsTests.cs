namespace ImageClipSaver.Tests;

public sealed class AppSettingsTests : IDisposable
{
    private readonly TempFolder _temp = new();
    private string Current => _temp.File(@"app\settings.json");
    private string Legacy => _temp.File("old.json");
    public void Dispose() => _temp.Dispose();

    [Fact]
    public void Saved_settings_come_back()
    {
        new AppSettings { SaveDirectory = @"D:\clips", Capture = false, ReviewBeforeSaving = true, Left = 12 }.Save(Current);

        var loaded = AppSettings.Load(Current, Legacy);
        Assert.Equal(@"D:\clips", loaded.SaveDirectory);
        Assert.False(loaded.Capture);
        Assert.True(loaded.ReviewBeforeSaving);
        Assert.Equal(12, loaded.Left);
    }

    [Fact]
    public void Settings_from_before_the_rename_are_used_until_new_ones_are_saved()
    {
        new AppSettings { SaveDirectory = "old" }.Save(Legacy);
        Assert.Equal("old", AppSettings.Load(Current, Legacy).SaveDirectory);

        new AppSettings { SaveDirectory = "new" }.Save(Current);
        Assert.Equal("new", AppSettings.Load(Current, Legacy).SaveDirectory);
    }

    [Fact]
    public void A_missing_or_damaged_file_gives_the_defaults()
    {
        Assert.True(AppSettings.Load(Current, Legacy).Capture);
        File.WriteAllText(Legacy, "{ not json");
        Assert.Equal(760, AppSettings.Load(Current, Legacy).Width);
    }
}
