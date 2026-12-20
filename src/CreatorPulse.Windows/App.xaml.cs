using CreatorPulse.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace CreatorPulse.WinUI;

public partial class App : Application
{
    private Window? window;

    public App() => InitializeComponent();

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "samples", "channel.json");
            var report = ChannelReport.Parse(File.ReadAllText(path));
            if (!report.IsSample)
                throw new InvalidDataException("This preview accepts sample data only.");

            window = new PanelWindow(report);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            window = new Window
            {
                Title = "CreatorPulse",
                Content = new TextBlock
                {
                    Text = $"Cannot open the sample report. {ex.Message}",
                    Margin = new Thickness(24),
                    TextWrapping = TextWrapping.Wrap
                }
            };
        }

        window.Activate();
    }
}
