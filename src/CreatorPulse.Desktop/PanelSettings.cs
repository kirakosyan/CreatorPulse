using System.Text.Json;
using CreatorPulse.Core;

namespace CreatorPulse.Desktop;

public enum PanelTheme { System, Light, Dark }

public sealed record PanelSettings
{
    public int? Days { get; init; } = 28;
    public Metric Metric { get; init; } = Metric.Hours;
    public PanelTheme Theme { get; init; } = PanelTheme.Dark;
    public bool Compact { get; init; }
    public bool AlwaysOnTop { get; init; }
    public int Opacity { get; init; } = 100;
    public Placement? Placement { get; init; }
    public int? ExpandedHeight { get; init; }

    public static PanelSettings Load(string path)
    {
        try
        {
            var saved = JsonSerializer.Deserialize<PanelSettings>(File.ReadAllText(path)) ?? new();
            return saved with
            {
                Days = saved.Days is 7 or 28 or 90 or null ? saved.Days : 28,
                Metric = Enum.IsDefined(saved.Metric) ? saved.Metric : Metric.Hours,
                Theme = Enum.IsDefined(saved.Theme) ? saved.Theme : PanelTheme.Dark,
                Opacity = Math.Clamp(saved.Opacity, 50, 100),
                ExpandedHeight = saved.ExpandedHeight > 0 ? saved.ExpandedHeight : null
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new();
        }
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(this));
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
