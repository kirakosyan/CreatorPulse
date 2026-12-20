using CreatorPulse.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace CreatorPulse.WinUI;

public partial class App : Application
{
    private Window? window;
    internal static bool IsSmokeTest { get; } = Environment.GetEnvironmentVariable("CREATORPULSE_SMOKE_TEST") == "1";

    public App()
    {
        if (IsSmokeTest)
        {
            DebugSettings.IsXamlResourceReferenceTracingEnabled = true;
            DebugSettings.XamlResourceReferenceFailed += (_, args) => TraceStartup(args.Message);
            UnhandledException += (_, args) => TraceStartup(args.Message);
            AppDomain.CurrentDomain.UnhandledException += (_, args) => TraceStartup(args.ExceptionObject.ToString() ?? "Unhandled");
        }
        TraceStartup("Initializing XAML resources");
        InitializeComponent();
    }

    // Native WinExe failures otherwise reach the desktop smoke test only as an HRESULT.
    internal static void TraceStartup(string message)
    {
        if (IsSmokeTest)
        {
            var path = Path.Combine(Path.GetTempPath(), $"CreatorPulse-{Environment.ProcessId}.log");
            File.AppendAllText(path, message + Environment.NewLine);
        }
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "samples", "channel.json");
            var report = ChannelReport.Parse(File.ReadAllText(path));
            if (!report.IsSample)
                throw new InvalidDataException("This preview accepts sample data only.");

            TraceStartup("Creating the panel");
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
        catch (Exception ex)
        {
            TraceStartup(ex.ToString());
            foreach (var key in ex.Data.Keys)
                TraceStartup($"{key}: {ex.Data[key]}");
            throw;
        }

        TraceStartup("Activating the window");
        window.Activate();
        TraceStartup("Activated");
    }
}
