# Product direction

## What to build first

Start with a small, movable Windows panel and an Android Home Screen widget. Both should answer the same question after an upload. Which video is bringing in views, building watch time or gaining subscribers? Use the same rules on iPhone when the shared model is stable.

The main design bet is that switching the leading video by tapping a metric is more useful than filling the widget with extra charts. Keep the reporting period and last available date visible while the creator switches metrics.

## Reference products

Observations from public listings in December 2026. This is a short competitive sample. Features and prices may change.

| Product | What the listing demonstrates | Implication |
| --- | --- | --- |
| [TubeStats](https://stats.tzstudios.app/) · Android | A 28-day view combines views, watch time, new subscribers and revenue. [Google Play](https://play.google.com/store/apps/details?id=com.tzstudios.youtubestatspro) lists free widgets and a one-time upgrade. | A grid of metrics alone is familiar. Show the current subscriber count separately from period growth and add the video behind each number. |
| [StatLume](https://statlume.github.io/features/) · Windows | A floating panel offers transparency, always-on-top, a taskbar counter and recent video activity. [Microsoft Store Norway](https://apps.microsoft.com/search/publisher?name=StatLume+Software&hl=nb-NO&gl=NO) listed NOK 49. | Desktop placement is a baseline feature. Make longer reports and watch hours easy to find. |
| [SubWidget](https://apps.apple.com/no/app/subwidget-live-widget-for-yt/id1534958933) · iPhone | Public counts and multi-channel widgets. The Norwegian store listed NOK 48 yearly or NOK 135 lifetime. | Preserve a simple public lookup and make private analytics optional. |
| [Earning Widget](https://earningwidget.leed.at/en) · Android and iPhone | Revenue and views, on-device access and a visible reporting date. [Apple Norway](https://apps.apple.com/no/app/earning-widget-for-youtube/id6819497905) listed NOK 39 for ad removal. | Give creators control over sensitive figures and explain data delays. |

## Pricing experiments

These amounts are proposals for user testing. No purchase flow or final price is specified for the first build.

| Offer | What to test |
| --- | --- |
| Free, no ads | One channel, three basic layouts and the core metrics. Keep the reporting date and privacy controls free. |
| Pro | Multiple channels, advanced desktop placement, themes, milestone alerts and optional revenue panels. Charge for app functionality. |
| Price options | Compare NOK 99 as an early lifetime offer with NOK 199 standard lifetime. Test NOK 19 monthly or NOK 99 annually only if ongoing services warrant a subscription. |

Before billing, review [YouTube API policies](https://developers.google.com/youtube/terms/developer-policies), branding, platform billing requirements and whether a purchase spans stores. Do not promise cross-store entitlements until restoration and account linking have been designed.

## What would change the plan?

- If creators pin the widget but keep reopening Studio to see the date, fix the time labels first.
- If the leading video rarely changes their next action, compare it with a pinned latest-upload view.
- If users mainly want a public counter, keep that path lightweight and validate demand before building cloud sync.
- If repeated public API requests exceed a sustainable quota, measure actual demand and evaluate a small cache for public lookups. Keep private analytics on the device.

Test with a new channel, an established long-form channel and a Shorts-heavy channel. Ask each creator to explain the subscriber total, the period change and the difference between watch hours and monetization eligibility. Record observations with consent and avoid collecting raw channel analytics.

## Open decisions

Confirm the public product name and domain, pricing, supported OS versions, distribution license and any shared subscription model before release. The repository name does not establish brand ownership.
