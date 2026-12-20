using System.Runtime.InteropServices;
using CreatorPulse.Desktop;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;

namespace CreatorPulse.WinUI;

/// <summary>Owns the native window behavior. All bounds passed to AppWindow are in screen pixels.</summary>
internal sealed class PanelHost : IDisposable
{
    private readonly AppWindow window;
    private readonly OverlappedPresenter presenter;
    private readonly DisplayAreaWatcher watcher;
    private readonly nint hwnd;
    private bool compact;
    private bool disposed;
    private Placement? lastNormal;
    private double Scale => GetDpiForWindow(hwnd) / 96.0;

    public PanelHost(Window owner)
    {
        hwnd = WinRT.Interop.WindowNative.GetWindowHandle(owner);
        window = owner.AppWindow;
        presenter = (OverlappedPresenter)window.Presenter;
        presenter.IsMaximizable = false;
        window.Changed += OnWindowChanged;
        watcher = DisplayArea.CreateWatcher();
        watcher.Removed += (_, _) => RecheckDisplays();
        watcher.Updated += (_, _) => RecheckDisplays();
        watcher.Start();
    }

    public bool Pinned { set => presenter.IsAlwaysOnTop = value; }

    public Placement Current
    {
        get
        {
            if (presenter.State != OverlappedPresenterState.Restored && lastNormal is not null)
                return lastNormal;
            var area = DisplayArea.GetFromWindowId(window.Id, DisplayAreaFallback.Primary);
            var p = window.Position;
            var size = window.Size;
            return new(area.DisplayId.Value, new(p.X, p.Y, size.Width, size.Height));
        }
    }

    public void ResizeForMode(Placement current, bool isCompact, int? height)
    {
        var bounds = current.Bounds with { Height = height ?? PanelLayout.DefaultHeight(isCompact, Scale) };
        Place(current with { Bounds = bounds }, isCompact);
    }

    public void Place(Placement? saved, bool isCompact)
    {
        compact = isCompact;
        var display = DisplayArea.FindAll().FirstOrDefault(d => d.DisplayId.Value == saved?.DisplayId)
            ?? DisplayArea.Primary;
        var bounds = display.OuterBounds;
        var work = display.WorkArea;
        // WorkArea's origin is relative to its display, even on monitors left of the primary.
        var area = new Placement(display.DisplayId.Value,
            new(bounds.X + work.X, bounds.Y + work.Y, work.Width, work.Height));
        var target = PanelLayout.Fit(saved, area, compact, Scale);
        SetMinimumSize();
        window.MoveAndResize(new RectInt32(target.X, target.Y, target.Width, target.Height));
        lastNormal = Current;
    }

    private void SetMinimumSize()
    {
        var scale = Scale;
        presenter.PreferredMinimumWidth = PanelLayout.MinimumWidth(scale);
        presenter.PreferredMinimumHeight = PanelLayout.MinimumHeight(compact, scale);
    }

    private void OnWindowChanged(AppWindow sender, AppWindowChangedEventArgs args)
    {
        if (presenter.State != OverlappedPresenterState.Restored || !(args.DidPositionChange || args.DidSizeChange))
            return;
        var current = Current;
        bool changedMonitor = current.DisplayId != lastNormal?.DisplayId;
        lastNormal = current;
        if (changedMonitor)
            SetMinimumSize();
    }

    private void RecheckDisplays()
    {
        window.DispatcherQueue.TryEnqueue(() =>
        {
            if (!disposed && presenter.State == OverlappedPresenterState.Restored)
                Place(lastNormal, compact);
        });
    }

    // Apply a single alpha to the native window, including its background and title bar.
    public bool TrySetOpacity(int percent)
    {
        const int exStyle = -20, layered = 0x80000;
        const uint alpha = 2;
        int style = GetWindowLongW(hwnd, exStyle);
        if ((style & layered) == 0)
        {
            if (percent == 100)
                return true;
            SetWindowLongW(hwnd, exStyle, style | layered);
        }
        if (SetLayeredWindowAttributes(hwnd, 0, (byte)Math.Round(255 * percent / 100.0), alpha))
            return true;

        SetWindowLongW(hwnd, exStyle, style & ~layered);
        return false;
    }

    public void Dispose()
    {
        disposed = true;
        window.Changed -= OnWindowChanged;
        watcher.Stop();
    }

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint hwnd);

    [DllImport("user32.dll")]
    private static extern int GetWindowLongW(nint hwnd, int index);

    [DllImport("user32.dll")]
    private static extern int SetWindowLongW(nint hwnd, int index, int value);

    [DllImport("user32.dll")]
    private static extern bool SetLayeredWindowAttributes(nint hwnd, uint colorKey, byte opacity, uint flags);
}
