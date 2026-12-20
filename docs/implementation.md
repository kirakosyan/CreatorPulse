# Implementation plan

## Milestone 1 · Offline analytics and preview

**Implemented.** The [shared library](../src/CreatorPulse.Core), [console preview](../src/CreatorPulse.Preview) and [tests](../tests/CreatorPulse.Core.Tests) run on .NET 10. The next task is milestone 2, the Windows preview.

`ChannelReport.Parse` accepts schema version 1. It requires an explicit `days` value for each period, accepts a subset of the four periods and checks that each supplied window fits between `lifetimeStart` and `reportedThrough`. Omit `previous` or set it to null when comparison data is unavailable. Duplicate periods, negative counts and a lifetime comparison are invalid.

`SnapshotBuilder` takes a `TimeProvider`. The clock determines sync age only. The snapshot uses inclusive reporting dates, expresses relative changes as percentages (12.6 represents +12.6%) and leaves rounding to the display. An unavailable value stays null.

### Deliverables

1. Create `CreatorPulse.slnx`, `src/CreatorPulse.Core`, `src/CreatorPulse.Preview` and `tests/CreatorPulse.Core.Tests` using .NET 10 and C#. Keep these projects buildable on Linux without MAUI workloads.
2. Read [the sample channel](../samples/channel.json) using System.Text.Json. Model optional values explicitly. Validate the schema version and reject inconsistent or duplicate periods with a helpful error.
3. Implement a pure snapshot builder for one channel, selected period and selected metric. Use date-only values for report days, decimal arithmetic for hours and comparisons, and an injected clock for freshness tests.
4. Add a console preview with `--period 7|28|90|lifetime` and `--metric subscribers|views|hours`. Default to 28 days and hours. Copy the fixture to the build output so execution is independent of the working directory. Print **Sample data** prominently. Use a nonzero exit code and usage text for invalid options.
5. Add automated tests and update the README with verified commands. Keep the scope to this milestone. Native workloads, Google credentials, store billing and a server are unnecessary here.

### Sample contract

The fixture contains normalized test inputs. The data adapter will handle raw Google responses separately. Each rolling entry ends on `reportedThrough`. Its `previous` object contains the prior equal-length window. A null `days` means lifetime. A null comparison or unavailable value must be handled separately from a real zero.

The leading video values for `hours` are raw minutes. The `subscribers` leader is ranked by gross gains. Subscriber totals use `subscriberCount`, independent of the report. Present values in the user's locale. For the following acceptance examples use en-US formatting, up to one decimal place for hours and one decimal place for percentage changes.

| Period | Views | Watch hours | Net subs | Views change | Hours change | Top by hours |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| 7 days | 9,318 | 2,817 | +81 | −3.2% | +7.1% | White Horizon · 984 h |
| 28 days | 36,814 | 9,684 | +346 | +12.6% | +18.2% | The Last Signal · 3,416 h |
| 90 days | 102,745 | 25,360 | +917 | +21.4% | +9.8% | West of Dawn · 7,924 h |
| Lifetime | 806,245 | 176,950 | — | — | — | Driftwood · 42,750 h |

For every row the current subscriber count is **8,420**. In the 28-day row, switching to views selects **Driftwood** with 12,860 views. Switching to subscribers selects **White Horizon** with 142 gained. Neither action changes the dates or channel totals.

### Verification

Run these commands from the repository root.

```sh
dotnet restore CreatorPulse.slnx
dotnet build CreatorPulse.slnx --no-restore
dotnet test CreatorPulse.slnx --no-build
dotnet run --project src/CreatorPulse.Preview --no-build -- --period 28 --metric hours
dotnet run --project src/CreatorPulse.Preview --no-build -- --period lifetime --metric views
```

Cover all 12 period and metric combinations. Include a zero previous value, a missing metric, a hidden subscriber count, fractional hours, net loss, a missing leader, malformed input and a Pacific daylight-saving boundary. Verify that a fixed clock advancing across midnight does not change a report's end date. Comparing a zero current value to a positive baseline returns −100.0%.

## Next milestones

| Milestone | Scope | Exit test |
| --- | --- | --- |
| 2 · Windows preview | Build the movable panel from the shared sample, period picker, metric actions, themes and a compact view. | Verify resize, keyboard navigation, opacity, restart and monitor removal on Windows. |
| 3 · Real reports | Add public lookup, read-only owner consent, Data and Analytics adapters, on-device cache and refresh coordination. | Compare the same closed period with Studio. Exercise offline mode, revoked access and account switching with test doubles first. |
| 4 · Android | Add the companion configuration flow, resizable native widget, refresh work and per-instance storage. | Pin two widgets with different periods. Verify process death, reboot, refresh and removal. |
| 5 · iPhone | Add the SwiftUI extension, App Group snapshots, timelines and Lock Screen option. | On a signed device, verify updates, deep links, privacy and removal of data after disconnect. |
| 6 · Optional features | Evaluate Windows Widgets Board, desktop taskbar summary, latest-upload view, milestones, extra channels and opt-in revenue. | Validate each feature with creators before enabling paid plans or adding sync. |

Keep the portable build independent of native workloads. Document platform-specific build commands as those projects are added. For every milestone, report the commands run, results, any untested device behavior and the next remaining risk.
