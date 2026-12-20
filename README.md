# CreatorPulse

See how your YouTube channel is doing without opening a dashboard. Pin a small panel on a Windows desktop or add a widget to an Android or iPhone Home Screen.

**Project status** — Product specification and design reference. There is no installable app yet. The example below uses fictional data.

![CreatorPulse concept with 8,420 current subscribers, 36,814 views and 9,684 watch hours for the 28 days through 17 December. The Last Signal contributed 3,416 hours.](docs/widget.svg)

## Which video made the difference?

A creator publishes a short trailer and a two-hour audiobook. The trailer gets the most views. The audiobook accounts for the most watch time. The creator wants to know both things before choosing what to publish next.

Tap **Views** to see the video with the most views. Tap **Watch hours** to see the video people spent the most time watching. Tap **Subscribers** to see which video gained the most subscribers. The current subscriber total stays visible as the date range changes.

Windows and Android come first. iPhone follows using the same metric definitions and a native WidgetKit extension.

## Start here

| Document | What it covers |
| --- | --- |
| [Product specification](docs/product-spec.md) | Screens, metrics, interactions, privacy and acceptance criteria |
| [Technical design](docs/architecture.md) | Shared C# logic, native widgets, Google sign-in, API constraints and refresh behavior |
| [Product direction](docs/product-direction.md) | Competitive examples, launch priorities and pricing to test |
| [Implementation plan](docs/implementation.md) | First Codex task, expected results and subsequent milestones |
| [Sample data](samples/channel.json) | Deterministic inputs for four reporting periods |
| [Contributor guide](AGENTS.md) | What to read, what to test and where to start |

## First Codex task

> Read AGENTS.md and implement milestone 1 in docs/implementation.md. Use samples/channel.json as the input. Deliver the shared .NET library, a runnable offline console preview and automated tests. Run the documented checks and report the results. Leave native apps and Google sign-in for the next milestones.

CreatorPulse is a working name for an independent project. It has no affiliation with Google or YouTube.
