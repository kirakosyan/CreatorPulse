using System.Globalization;
using CreatorPulse.Core;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace CreatorPulse.WinUI;

public sealed partial class MetricTile : UserControl
{
    public MetricTile()
    {
        App.TraceStartup("Loading a metric tile");
        InitializeComponent();
    }

    public void Render(Button button, ChannelSnapshot snapshot, Metric metric, bool compact)
    {
        var text = MetricText.For(snapshot, metric, CultureInfo.CurrentCulture);
        var selected = snapshot.SelectedMetric == metric;
        Label.Text = text.Label;
        Label.FontWeight = selected ? FontWeights.Bold : FontWeights.Normal;
        Total.Text = text.Value ?? "—";
        Total.FontSize = compact || Total.Text.Length > 7 ? 23 : 30;
        var suffix = metric == Metric.Subscribers && text.Change != null ? " net" : "";
        Gain.Text = text.IsLoss ? "" : (text.Change ?? "—") + suffix;
        Loss.Text = text.IsLoss ? text.Change + suffix : "";
        Change.Visibility = !compact && snapshot.Days.HasValue ? Visibility.Visible : Visibility.Collapsed;
        Selection.Visibility = selected ? Visibility.Visible : Visibility.Collapsed;

        var name = $"{text.Label}, {text.Value ?? "unavailable"}";
        if (snapshot.Days.HasValue)
            name += $", {text.Change ?? "no comparison"}{suffix}";
        AutomationProperties.SetName(button, selected ? $"{name}, selected" : name);
        ToolTipService.SetToolTip(button, name);
    }
}
