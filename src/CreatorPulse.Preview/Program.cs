using CreatorPulse.Core;

namespace CreatorPulse.Preview;

internal static class PreviewApp
{
    private const string Usage =
        "Usage: CreatorPulse.Preview [--period 7|28|90|lifetime] [--metric subscribers|views|hours]";

    private static int Main(string[] args) => Run(args, Console.Out, Console.Error);

    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        if (args is ["--help"] or ["-h"])
        {
            output.WriteLine(Usage);
            return 0;
        }

        if (!TryParse(args, out var days, out var metric))
        {
            error.WriteLine(Usage);
            return 2;
        }

        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "samples", "channel.json");
            var report = ChannelReport.Parse(File.ReadAllText(path));
            if (!report.IsSample)
                throw new InvalidDataException("The offline preview requires a sample report.");

            var snapshot = new SnapshotBuilder(TimeProvider.System).Build(report, days, metric);
            PreviewText.Write(output, snapshot);
            return 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {
            error.WriteLine($"Cannot preview the sample report. {ex.Message}");
            return 1;
        }
    }

    private static bool TryParse(string[] args, out int? days, out Metric metric)
    {
        days = 28;
        metric = Metric.Hours;
        if (args.Length % 2 != 0)
            return false;

        var seen = new HashSet<string>();
        for (var i = 0; i < args.Length; i += 2)
        {
            if (!seen.Add(args[i]))
                return false;

            switch (args[i], args[i + 1])
            {
                case ("--period", "7"): days = 7; break;
                case ("--period", "28"): days = 28; break;
                case ("--period", "90"): days = 90; break;
                case ("--period", "lifetime"): days = null; break;
                case ("--metric", "subscribers"): metric = Metric.Subscribers; break;
                case ("--metric", "views"): metric = Metric.Views; break;
                case ("--metric", "hours"): metric = Metric.Hours; break;
                default: return false;
            }
        }

        return true;
    }
}
