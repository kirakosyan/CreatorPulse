# CreatorPulse

CreatorPulse is a planned YouTube analytics widget for Windows, Android and iPhone. It pairs channel totals with the video that led each metric.

**Milestone 1** includes a shared .NET 10 library, an offline console preview and automated tests. The preview uses a fictional channel. The image below shows the proposed widget design.

![CreatorPulse concept with 8,420 current subscribers, 36,814 views and 9,684 watch hours for the 28 days through 17 December. The Last Signal contributed 3,416 hours.](docs/widget.svg)

## Run the offline preview

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Run these commands from the repository root. The first restore fetches test packages from NuGet. The preview runs locally without a Google account, API keys or mobile workloads.

```sh
dotnet restore CreatorPulse.slnx
dotnet build CreatorPulse.slnx --no-restore
dotnet test CreatorPulse.slnx --no-build
dotnet run --project src/CreatorPulse.Preview --no-build -- --period 28 --metric hours
dotnet run --project src/CreatorPulse.Preview --no-build -- --period lifetime --metric views
```

| Option | Values | Default |
| --- | --- | --- |
| `--period` | `7`, `28`, `90`, `lifetime` | `28` |
| `--metric` | `subscribers`, `views`, `hours` | `hours` |

Run without flags for the 28-day watch time view, or pass `--help` for usage. The preview loads [channel.json](samples/channel.json) from the build output, so the compiled executable can run from any directory.

For the default 28 days through 17 December 2026, Midnight Reads has **8,420 current subscribers**, **36,814 views** and **9,684 watch hours**. The leading video by watch time is **The Last Signal** with 3,416 hours. Switch to `--metric subscribers` and **White Horizon** leads with 142 subscribers gained. The channel's net gain stays at +346.

Dates and numbers follow the local format. Reporting days use Pacific time. The sync timestamp uses device time. A dash (—) indicates missing data or a comparison with a zero baseline.

## Which video made the difference?

A creator publishes a short trailer and a two-hour audiobook. The trailer gets the most views. The audiobook accounts for the most watch time. The creator wants to know both things before choosing what to publish next.

In the proposed widget, tap **Views** to see the video with the most views. Tap **Watch hours** to see the video people spent the most time watching. Tap **Subscribers** to see which video gained the most subscribers. The current subscriber total stays visible as the date range changes.

Windows and Android come first. iPhone follows using the same metric definitions and a native WidgetKit extension.

## Start here

| Document | What it covers |
| --- | --- |
| [Product specification](docs/product-spec.md) | Screens, metrics, interactions, privacy and acceptance criteria |
| [Technical design](docs/architecture.md) | Shared C# logic, native widgets, Google sign-in, API constraints and refresh behavior |
| [Product direction](docs/product-direction.md) | Competitive examples, launch priorities and pricing to test |
| [Implementation plan](docs/implementation.md) | Acceptance examples, verification commands and next milestones |
| [Sample data](samples/channel.json) | Deterministic inputs for four reporting periods |
| [Contributor guide](AGENTS.md) | What to read, what to test and where to start |

## Next milestone

Milestone 2 will use the [shared snapshots](src/CreatorPulse.Core/SnapshotBuilder.cs) to display a movable Windows panel. The [implementation plan](docs/implementation.md) covers real channel reports, Android and iPhone in later milestones.

CreatorPulse is a working name for an independent project. It has no affiliation with Google or YouTube.
