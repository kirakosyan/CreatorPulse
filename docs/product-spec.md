# CreatorPulse product specification

**Draft 0.1 · 20 December 2026**

## Product goal

A creator should be able to see how the channel is doing, tell which dates the figures cover and identify the video contributing most to a chosen metric in a few seconds. The first release focuses on creators who regularly check their own channels.

Success in a usability test means the creator can answer all three questions from the standard widget without opening the companion app.

1. How many subscribers does the channel have now?
2. How many views and watch hours did the selected period produce?
3. Which video led each metric, and when did the report end?

## First use

1. Open the companion app. Offer **Try sample data**, **Look up a channel** and **Connect my channel**.
2. A public lookup accepts a channel ID or @handle. Show public totals and a **Connect for watch hours** action. Never fabricate a private metric.
3. For a connected channel, use Google read-only authorization. Show the returned channel identity and ask the creator to confirm it before pinning. A user can disconnect later from Settings.
4. Choose the widget size, period, preferred metric and theme. Show a preview with the actual available fields. Guide the user through the platform's pinning flow.
5. Store settings per widget instance. A creator should be able to pin two different views of the same channel without the second replacing the first.

Sample data is always visibly labeled. Connecting an account clears the demo presentation before the first real report arrives.

## Widget sizes

| Size | Content | Primary interaction |
| --- | --- | --- |
| Small | Channel identity, one selected metric and its time basis | Open that metric in the companion app |
| Standard | Current subscribers, period views and watch hours, comparisons and report end date | Select a metric to change the leading video where space permits |
| Large | Standard layout plus leading video title and value, daily trend and sync status | Inspect a day or open the relevant video report in the app |
| Windows taskbar or iPhone Lock Screen | One chosen metric with a short label | Open the corresponding channel |

The [standard reference](widget.svg) shows the expanded layout. On narrow hosts, keep all three labels, values and report date ahead of the leader or comparison text. Preserve accessible full values when numerals are abbreviated.

## What each number means

| Display | Definition | Interaction |
| --- | --- | --- |
| Subscribers | Current channel count as returned by YouTube. Large counts round down to three significant figures. Below it, show gains minus losses for the period. | Rank videos by subscribers gained. Label the result **Most subscribers gained**. |
| Views | Views for the selected date range from Analytics. Public mode shows the channel's all-time count with an explicit label. | Rank by views in the same period. |
| Watch hours | Estimated minutes watched divided by 60. Keep full precision until display. | Rank by minutes watched and display the leader's hours. |
| Previous period | Compare views and hours against the immediately preceding equal-length window. | Show the date boundaries in the detail screen. |
| Latest upload | An optional alternative to the leading video. | Label its lifetime totals separately from the period report. |

Watch hours measure viewing time. YouTube applies separate rules to qualifying public watch hours for the Partner Program. Direct users to **Earn** in YouTube Studio to check official eligibility. Never infer eligibility from the ordinary watch-time total.

### Dates and rounding

- Offer **7 days**, **28 days** by default, **90 days** and **Lifetime**. Use inclusive Pacific calendar dates for reports. A 28-day report ending 17 December starts 20 November. Its previous period runs 23 October through 19 November.
- Show **Through 17 Dec** for reported data and a separate local **Last synced** timestamp in details. Updating the widget does not advance the report boundary.
- Use the latest complete date shared by the requested metrics. If the latest date is uncertain, label the last reported date. Keep the subscriber total independent of the selected period.
- For percentage change, divide the difference by the previous value. If the baseline is zero or missing, show an em dash with an accessible explanation. A measured zero remains zero.
- Lifetime starts at the earliest supported date for the channel. Show **Since [date]** if full coverage cannot be verified. Omit period comparisons and net changes in lifetime mode.
- Unavailable video rankings leave the totals visible. Explain missing or deleted videos without replacing them with a different leader.

## Platform behavior

| Platform | Initial surface | Later options |
| --- | --- | --- |
| Windows | Movable desktop panel with optional always-on-top, opacity, resize, remembered position and keyboard access | Tray or taskbar summary, startup preference and Windows 11 Widgets Board card |
| Android | Resizable Home Screen widget with per-instance settings, refresh action and deep links | Additional sizes, layouts and milestone alerts |
| iPhone | Native WidgetKit Home Screen widgets using shared snapshots and system timelines | Lock Screen, supported interactive controls and shortcuts |

A tap on the channel opens details. Provide an explicit **Open YouTube Studio** action. If a host cannot change period or metric in place, open that selection in the app or use native widget configuration.

## Privacy and recovery

| Situation | Expected behavior |
| --- | --- |
| No report yet | Show a loading or waiting state. Never fill missing values with zeros. |
| Offline or temporary failure | Keep the last allowed snapshot for the same channel. Include a stale indicator, date and retry action. |
| Quota exhausted | Keep permitted cached data and defer retries. Show when a retry is reasonable. |
| Authorization lost | Immediately hide private metrics, clear affected stored data and offer reconnection. |
| Account changed | Discard late responses from the old account. Never show one creator's data under another name. |
| Disconnect or delete | Remove tokens, cached analytics, pending jobs and widget snapshots for that authorization. Revoke the grant on explicit disconnect. |
| Sensitive metrics | Revenue is optional in a later release and hidden by default. Keep it off lock screens. Offer a presentation mode that hides monetary data. |

Support dark and light themes, screen readers, keyboard navigation on desktop, large type and high contrast. Convey gains and losses with text or signs in addition to color.

## Release checks

- Switching from 28 days to 7 days changes the report, leader and deltas while the subscriber total stays constant.
- The same fixture produces identical numbers on every platform. Freshness and privacy labels survive resize and process restart.
- A public viewer can check a channel without Google sign-in. Owner-only fields require consent.
- Revoking consent removes private data even if a refresh was already running.
- In a recorded device test, verify pinning, manual refresh, offline recovery, opening Studio and disconnecting. Check both a long channel name and a seven-digit count.
- Version one does not require cross-device sync, a paid subscription, publishing permissions or YouTube Studio scraping.
