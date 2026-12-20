using CreatorPulse.Core;

namespace CreatorPulse.Desktop.Tests;

public class PanelSettingsTests : IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("CreatorPulse-");
    private string FilePath => Path.Combine(folder.FullName, "settings.json");

    [Theory]
    [InlineData(null)]
    [InlineData(90)]
    public void RestoresUserPreferencesAndPlacementAfterRestart(int? days)
    {
        var saved = new PanelSettings
        {
            Days = days,
            Metric = Metric.Subscribers,
            Theme = PanelTheme.Light,
            Compact = true,
            AlwaysOnTop = true,
            Opacity = 70,
            Placement = new(123, new(-1113, 42, 650, 240)),
            ExpandedHeight = 440
        };
        new PanelSettings().Save(FilePath);
        saved.Save(FilePath);
        Assert.Equal(saved, PanelSettings.Load(FilePath));
        Assert.Single(folder.GetFiles());
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{")]
    [InlineData("{}")]
    [InlineData("""{"Metric":"not-a-metric"}""")]
    public void MissingOrInvalidSettingsKeepThePanelUsable(string contents)
    {
        Assert.Equal(new PanelSettings(), PanelSettings.Load(FilePath));
        File.WriteAllText(FilePath, contents);
        Assert.Equal(new PanelSettings(), PanelSettings.Load(FilePath));
    }

    [Fact]
    public void RecoversInvalidValuesWithoutLosingOtherPreferences()
    {
        File.WriteAllText(FilePath, """
            {"Opacity":0,"Days":35,"Metric":99,"Theme":-1,"Compact":true,"ExpandedHeight":-12}
            """);
        Assert.Equal(new PanelSettings { Opacity = 50, Compact = true }, PanelSettings.Load(FilePath));
    }

    public void Dispose() => folder.Delete(recursive: true);
}
