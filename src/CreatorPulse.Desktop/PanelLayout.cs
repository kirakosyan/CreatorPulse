namespace CreatorPulse.Desktop;

// AppWindow coordinates are physical pixels in the virtual desktop. X and Y can be negative.
public readonly record struct Bounds(int X, int Y, int Width, int Height);
public sealed record Placement(ulong DisplayId, Bounds Bounds);

public static class PanelLayout
{
    public static int Pixels(int dips, double scale) => (int)Math.Round(dips * scale);
    public static int MinimumWidth(double scale) => Pixels(430, scale);
    public static int MinimumHeight(bool compact, double scale) => Pixels(compact ? 212 : 334, scale);
    public static int DefaultHeight(bool compact, double scale) => Pixels(compact ? 224 : 358, scale);

    // The host supplies a primary fallback when the saved monitor is gone. Keep the
    // user's size if possible, but center a displaced panel instead of stranding it at an edge.
    public static Bounds Fit(Placement? saved, Placement workArea, bool compact, double scale)
    {
        var area = workArea.Bounds;
        var last = saved?.Bounds;
        int width = Math.Min(area.Width, Math.Max(MinimumWidth(scale),
            last?.Width > 0 ? last.Value.Width : Pixels(570, scale)));
        int height = Math.Min(area.Height, Math.Max(MinimumHeight(compact, scale),
            last?.Height > 0 ? last.Value.Height : DefaultHeight(compact, scale)));

        if (saved?.DisplayId != workArea.DisplayId || last is not { Width: > 0, Height: > 0 })
            return new(area.X + (area.Width - width) / 2, area.Y + (area.Height - height) / 2, width, height);

        return new(
            Math.Clamp(last.Value.X, area.X, area.X + area.Width - width),
            Math.Clamp(last.Value.Y, area.Y, area.Y + area.Height - height),
            width, height);
    }
}
