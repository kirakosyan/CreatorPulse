# CreatorPulse

CreatorPulse pairs YouTube channel totals with the video that led each metric. Try the Windows desktop panel or the portable console preview using the fictional Midnight Reads channel.

**Sample data only.** Both previews work offline after setup. Google sign-in and live channel analytics are planned for milestone 3. The design reference below shows the 28-day report.

![CreatorPulse concept with 8,420 current subscribers, 36,814 views and 9,684 watch hours for the 28 days through 17 December. The Last Signal contributed 3,416 hours.](docs/widget.svg)

## Try the Windows panel

For a prebuilt preview, download **CreatorPulse-win-x64** from a successful [Windows preview run](https://github.com/kirakosyan/CreatorPulse/actions/workflows/windows-preview.yml). Extract the entire ZIP and start `CreatorPulse.Windows.exe`. The workflow keeps each build for seven days.

To build on x64 Windows with the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), run the following command from the repository root. The first build restores the Windows App SDK.

```powershell
dotnet run --project src/CreatorPulse.Windows
```

Drag the title bar to move the panel or pull an edge to resize. Choose **7 days**, **28 days**, **90 days** or **Lifetime**. Select a metric to change the leading video. Select the channel name for report dates, the local sync time and a link to open YouTube Studio in your browser.

| Control | Keyboard |
| --- | --- |
| Subscribers, views, watch hours | Ctrl+1, Ctrl+2, Ctrl+3 |
| Pin above other windows | Ctrl+T |
| Switch between compact and expanded views | Ctrl+M |
| Center on the primary display and reset the window size | Ctrl+0 |
| Navigate and activate controls | Tab, Shift+Tab, Space or Enter |

The settings menu offers System, Light and Dark themes and 50–100% opacity. Closing the panel saves preferences and placement under `%LOCALAPPDATA%\CreatorPulse\windows-preview.json`. Reopening without the saved display brings the panel back to the primary screen.

## Run the portable console preview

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

In the expanded panel, select **Views** to see the video with the most views. Select **Watch hours** to see the video people spent the most time watching. Select **Subscribers** to see which video gained the most subscribers. The current subscriber total stays visible as the date range changes.

The Windows app uses WinUI 3. The portable solution keeps the calculation, console and placement tests independent of the Windows UI toolchain.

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

The [implementation plan](docs/implementation.md) covers Windows verification and the next steps for real channel reports, Android and iPhone.

CreatorPulse is a working name for an independent project. It has no affiliation with Google or YouTube.
