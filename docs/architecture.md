# Technical design

## Architecture decision

Start with a local-first companion app and platform-specific widgets. Share the analytics model, calculation rules and snapshot format across hosts. The first deliverable targets plain .NET 10 so CI and Codex can run the logic on Linux without Android, Windows or Apple workloads.

Use .NET MAUI for the companion UI where practical. Keep native widget rendering and refresh scheduling in small platform adapters. Confirm the [MAUI support window](https://dotnet.microsoft.com/en-us/platform/support/policy/maui) before choosing native workloads. Pin tested SDK versions once the first native build succeeds.

| Component | Owns |
| --- | --- |
| Core | Period selection, metric calculations, freshness, privacy state and immutable display snapshots |
| Data | Public channel lookup, authenticated Analytics queries, caching, retry policy and error translation |
| Companion app | Setup, channel selection, Google consent, previews, configuration, details and deletion |
| Native host | The OS widget lifecycle, rendering, supported actions and deep links |
| Preview and tests | Deterministic data and fixed clocks. No production accounts or keys. |

One refresh produces a versioned snapshot per channel and period. Many widget instances can reuse it. Render from the snapshot immediately. Coalesce simultaneous requests and atomically replace a snapshot after validating channel ID, consent generation and date range.

## Native surfaces

- **Windows** — Use a WinUI 3 window for the draggable panel. Store bounds, monitor and opacity, then clamp the window to an available screen after display changes. Expose keyboard controls and a way to reset position. A separately registered [Windows 11 widget provider](https://learn.microsoft.com/en-us/windows/apps/develop/widgets/) can reuse snapshots through Adaptive Cards. An always-visible desktop panel and the Widgets Board have different lifecycles.
- **Android** — Start with an [AppWidgetProvider](https://developer.android.com/develop/ui/views/appwidgets) and native RemoteViews from .NET for Android. Consider [Glance](https://developer.android.com/develop/ui/compose/glance) in a Kotlin module if required by layout complexity. Use per-instance configuration keyed by widget ID. Schedule shared refresh work with WorkManager and handle resize, removal, restart and tap actions.
- **iPhone** — Add a SwiftUI [WidgetKit extension](https://developer.apple.com/documentation/widgetkit/) and App Group for display snapshots. The app owns sign-in and token storage. Use system timelines, app-triggered reloads and supported interactions. Widget refresh timing is system-controlled. Test builds and signing on macOS.

## Data paths

| Need | Request or source | Constraint |
| --- | --- | --- |
| Public channel | [Data API channels.list](https://developers.google.com/youtube/v3/docs/channels/list) with `part=snippet,statistics` and one of `forHandle` or `id` | Public metadata only. Label channel views as all-time. Respect hidden counts. |
| Own channel | Same endpoint with `mine=true` and an authorized account | Bind the returned channel ID to that grant and its widgets. Never assume an email identifies a channel. |
| Views and hours | [Analytics reports.query](https://developers.google.com/youtube/analytics/reference/reports/query) for `channel==MINE`, bounded dates and `views,estimatedMinutesWatched,subscribersGained,subscribersLost` | Use a daily report for coverage and an aggregate report for totals. Decode columns by header name. |
| Top video | [Channel top videos](https://developers.google.com/youtube/analytics/channel_reports) with `dimensions=video`, `maxResults=1` and descending sort on `views`, `estimatedMinutesWatched` or `subscribersGained` | Use the same period and channel as the selected metric. Resolve titles in a batched Data API call. |
| Optional revenue | Separate authorized report for `estimatedRevenue` and an explicit currency | Request monetary access only when the creator enables this feature. Separate freshness from the main report. |

### Reporting rules

1. Treat [YouTube reporting days](https://developers.google.com/youtube/analytics/dimensions) as Pacific calendar dates, including daylight-saving changes. Keep UTC instants for synchronization.
2. Use the latest reported day with data for the core metric set. Check [report latency](https://developers.google.com/youtube/analytics/data_model) before requesting rolling windows. A missing day alone is insufficient evidence of zero activity. If coverage cannot be established, display the last known date or a waiting state.
3. End the selected and comparison windows on consecutive, non-overlapping blocks of equal length. A 28-day window contains its end date and the preceding 27 dates.
4. Use [estimated minutes watched](https://developers.google.com/youtube/analytics/metrics) divided by 60. Compute change from the raw totals and only round at presentation. Never reconstruct an exact subscriber count from rounded counts. Calculate net growth from gains and losses directly.
5. Do not sum individual video results to recreate channel totals. Deleted videos, attribution and reporting restrictions can produce differences. Video-level subscriber gains have narrower attribution than channel-wide gains.
6. Treat a date window and its leader as a unit. A missing leader never falls back to a result from another period. Show **Unavailable** if the leading video's title cannot be resolved.

## Sign-in and local storage

Use Google's supported system sign-in for each platform and read-only grants. Plan for `youtube.readonly` and `yt-analytics.readonly` for connected analytics. Request `yt-analytics-monetary.readonly` separately when necessary. Follow the [Google native app guidance](https://developers.google.com/identity/protocols/oauth2/native-app) and [YouTube authorization guide](https://developers.google.com/youtube/reporting/guides/authorization). Never collect passwords, copy Studio cookies or scrape the dashboard.

- Keep credentials in OS-protected storage. Store only the minimum widget data in app-private storage. Keep tokens out of App Groups, fixtures, URLs, logs and crash reports.
- Public API lookups require a project credential. Apply platform and API restrictions where supported. A shipped app cannot keep a shared unrestricted credential secret. Evaluate a minimal public-data proxy if direct access cannot be adequately restricted, particularly on Windows.
- Use a small local store for preferences and recent results. Partition entries by authorized identity, channel, period, reporting date, scopes and schema version. Expire or refresh data under the [YouTube developer policies](https://developers.google.com/youtube/terms/developer-policies). Purge affected data on disconnect, revocation or account deletion.
- Begin with opportunistic refresh at app launch and on user request. Target roughly hourly checks of public totals when allowed. Fetch historical reports less often and reuse complete periods. Respect quota, OS budgets and backoff with jitter. A quota error and a revoked grant require different actions.
- Offer a clear privacy notice, deletion instructions, consent review and Google verification as applicable before external testing. Follow [YouTube attribution guidance](https://developers.google.com/youtube/terms/branding-guidelines) and keep [Partner Program eligibility](https://support.google.com/youtube/answer/72851) separate from ordinary analytics.

## Design for failure

For an expired access token, attempt one supported refresh. On revoked consent, clear private display data and reconnect. For transient network or server failures, retain an allowed same-channel snapshot with a timestamp and bounded retry. For permission failures on monetary data, keep authorized nonfinancial reports working. If a widget is deleted, release its subscription to refresh jobs. A failed refresh must never flash a different creator's numbers.
