using System.Globalization;
using CreatorPulse.Core;
using CreatorPulse.Desktop;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace CreatorPulse.WinUI;

public sealed partial class PanelWindow : Window
{
    private static readonly string SettingsPath = App.IsSmokeTest
        ? Path.Combine(Environment.CurrentDirectory, "windows-preview.json")
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CreatorPulse", "windows-preview.json");

    private readonly SnapshotBuilder snapshots = new(TimeProvider.System);
    private readonly ChannelReport report;
    private readonly PanelHost host;
    private PanelSettings settings = PanelSettings.Load(SettingsPath);

    public PanelWindow(ChannelReport report)
    {
        this.report = report;
        App.TraceStartup("Loading panel XAML");
        InitializeComponent();
        App.TraceStartup("Setting up the title bar");
        Title = "CreatorPulse";
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(DragRegion);
        App.TraceStartup("Connecting to the display");
        host = new PanelHost(this);
        App.TraceStartup("Configuring controls");

        var periods = report.Periods;
        if (!periods.Any(p => p.Days == settings.Days))
            settings = settings with { Days = periods[0].Days };
        Period.ItemsSource = periods.Select(p => p.Days is int n ? $"{n} days" : "Lifetime").ToArray();
        Period.SelectedIndex = periods.IndexOf(periods.Single(p => p.Days == settings.Days));
        ChannelName.Text = report.ChannelName;
        AutomationProperties.SetName(Channel, $"{report.ChannelName}, report details");
        Pin.IsChecked = settings.AlwaysOnTop;
        Compact.IsChecked = settings.Compact;
        Theme.SelectedIndex = (int)settings.Theme;
        Alpha.Value = settings.Opacity;

        Root.ActualThemeChanged += (_, _) => UpdateCaption();
        Root.SizeChanged += (_, args) =>
        {
            Avatar.Visibility = args.NewSize.Width >= 500 ? Visibility.Visible : Visibility.Collapsed;
            ChannelName.FontSize = args.NewSize.Width >= 500 ? 20 : 16;
        };
        Period.SelectionChanged += (_, _) =>
        {
            if (Period.SelectedIndex >= 0)
                Select(settings with { Days = periods[Period.SelectedIndex].Days });
        };
        Subscribers.Click += (_, _) => Select(settings with { Metric = Metric.Subscribers });
        Views.Click += (_, _) => Select(settings with { Metric = Metric.Views });
        Hours.Click += (_, _) => Select(settings with { Metric = Metric.Hours });
        Pin.Checked += (_, _) => SetPinned(true);
        Pin.Unchecked += (_, _) => SetPinned(false);
        Compact.Checked += (_, _) => SetCompact(true);
        Compact.Unchecked += (_, _) => SetCompact(false);
        Theme.SelectionChanged += (_, _) => ApplyTheme((PanelTheme)Theme.SelectedIndex);
        Alpha.ValueChanged += (_, args) => ApplyOpacity((int)args.NewValue);
        Reset.Click += (_, _) => ResetPosition();

        Shortcut(VirtualKey.Number1, () => Select(settings with { Metric = Metric.Subscribers }));
        Shortcut(VirtualKey.Number2, () => Select(settings with { Metric = Metric.Views }));
        Shortcut(VirtualKey.Number3, () => Select(settings with { Metric = Metric.Hours }));
        Shortcut(VirtualKey.T, () => Pin.IsChecked = !settings.AlwaysOnTop);
        Shortcut(VirtualKey.M, () => Compact.IsChecked = !settings.Compact);
        Shortcut(VirtualKey.Number0, ResetPosition);

        App.TraceStartup("Applying preferences");
        ApplyTheme(settings.Theme);
        SetPinned(settings.AlwaysOnTop);
        host.Place(settings.Placement, settings.Compact);
        ApplyOpacity(settings.Opacity);
        App.TraceStartup("Rendering metrics");
        Select(settings);
        AppWindow.Closing += (_, _) => Save();
        Closed += (_, _) => host.Dispose();
    }

    private void Shortcut(VirtualKey key, Action action)
    {
        var accelerator = new KeyboardAccelerator { Key = key, Modifiers = VirtualKeyModifiers.Control };
        accelerator.Invoked += (_, args) => { action(); args.Handled = true; };
        Root.KeyboardAccelerators.Add(accelerator);
    }

    private void Select(PanelSettings next)
    {
        settings = next;
        var snapshot = snapshots.Build(report, next.Days, next.Metric);
        SubscriberTile.Render(Subscribers, snapshot, Metric.Subscribers, next.Compact);
        ViewsTile.Render(Views, snapshot, Metric.Views, next.Compact);
        HoursTile.Render(Hours, snapshot, Metric.Hours, next.Compact);

        var leader = LeaderText.For(snapshot, CultureInfo.CurrentCulture);
        Ranking.Text = leader.Label;
        Video.Text = leader.Title;
        Contribution.Text = leader.Value ?? "";
        AutomationProperties.SetName(Leader, $"{leader.Label}, {leader.Title}, {leader.Value}");
        Leader.Visibility = next.Compact ? Visibility.Collapsed : Visibility.Visible;
        Tower.Visibility = leader.Title == "The Last Signal" ? Visibility.Visible : Visibility.Collapsed;
        (Sky.Color, Horizon.Color) = leader.Title switch
        {
            "White Horizon" => (ColorHelper.FromArgb(255, 29, 64, 111), Colors.Azure),
            "Driftwood" => (ColorHelper.FromArgb(255, 13, 55, 77), Colors.Turquoise),
            "West of Dawn" => (Colors.Indigo, Colors.Coral),
            _ => (ColorHelper.FromArgb(255, 25, 30, 67), ColorHelper.FromArgb(255, 255, 176, 116))
        };

        Through.Text = $"Through {snapshot.Window.End:d}";
        Comparison.Text = next.Days is null ? $"Since {snapshot.Window.Start:d}"
            : next.Compact ? ""
            : snapshot.PreviousWindow is null ? "No comparison" : $"vs previous {next.Days} days";
        ReportDetails.Text = $"{report.ChannelName}\n{snapshot.Window.Start:d} – {snapshot.Window.End:d} (Pacific)\n"
            + (snapshot.PreviousWindow is { } previous ? $"Compared with {previous.Start:d} – {previous.End:d}\n" : "")
            + $"Last synced {snapshot.SyncedAtUtc.ToLocalTime():g} (local)";
    }

    private void SetPinned(bool pinned)
    {
        host.Pinned = pinned;
        settings = settings with { AlwaysOnTop = pinned };
    }

    private void SetCompact(bool compact)
    {
        if (compact == settings.Compact)
            return;

        var placement = host.Current;
        var height = compact ? null : settings.ExpandedHeight;
        Select(settings with { Compact = compact, ExpandedHeight = compact ? placement.Bounds.Height : null });
        host.ResizeForMode(placement, compact, height);
    }

    private void ApplyOpacity(int value)
    {
        if (!host.TrySetOpacity(value))
        {
            Alpha.IsEnabled = false;
            Alpha.Header = "Opacity unavailable";
            settings = settings with { Opacity = 100 };
            return;
        }
        Alpha.Header = $"Opacity   {value}%";
        settings = settings with { Opacity = value };
    }

    private void ApplyTheme(PanelTheme theme)
    {
        settings = settings with { Theme = theme };
        Root.RequestedTheme = theme switch
        {
            PanelTheme.Dark => ElementTheme.Dark,
            PanelTheme.Light => ElementTheme.Light,
            _ => ElementTheme.Default
        };
        UpdateCaption();
    }

    private void UpdateCaption()
    {
        var bar = AppWindow.TitleBar;
        bar.ButtonBackgroundColor = Colors.Transparent;
        bar.ButtonInactiveBackgroundColor = Colors.Transparent;
        bar.ButtonForegroundColor = Root.ActualTheme == ElementTheme.Dark ? Colors.White : Colors.Black;
    }

    private void ResetPosition()
    {
        SettingsFlyout.Hide();
        settings = settings with { ExpandedHeight = null };
        host.Place(null, settings.Compact);
    }

    private void Save()
    {
        try
        {
            var latest = settings with { Placement = host.Current };
            latest.Save(SettingsPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Debug.WriteLine("Could not save panel preferences.");
        }
    }
}
