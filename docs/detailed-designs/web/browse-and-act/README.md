# Browse and act in the web interface

## Overview

The web interface is a small Angular application laid out like Oggio Admin. It has six sections — Dashboard, Sources, Jobs, Campaigns, Profiles and Settings — and shows every change as it happens. The HTML mocks in `docs/mocks` show every screen and state.

- **source drawer** — panel that slides in from the right to show one source, as Oggio Admin's sources do
- **side rail** — left navigation shown from 768 px; below that, a bottom bar holds Dashboard, Sources, Jobs, Campaigns and More

## Description

- **`fonti` application** — `src/frontend/projects/fonti`: `app.config.ts`, `app.routes.ts` and the shell (side rail, phone header, bottom bar). It owns no feature screens.
- **`api` library** — typed services (`DashboardApi`, `SourcesApi`, `JobsApi`, `CampaignsApi`, `ProfilesApi`, `SettingsApi`), DTOs, the CSRF interceptor, and `LiveUpdates`, which listens on the SignalR hub `/api/hub` over WebSockets (L2-091), loading `@microsoft/signalr` apart from the first page's code and connecting when the browser is first idle, at most a second after it starts, so the first screen is not slowed (L2-060). Its `connection` signal is `connecting`, `live`, `lost`, `reconnected`, `stopping` or `stopped`, and its `sources`, `jobs` and `campaigns` counters go up on each change, so a screen reloads by reading them in an effect. After a lost connection it checks `GET /api/session` every 2 seconds, or at once on "Retry now", then connects again and bumps every counter. A session that has ended goes to sign-in.
- **Dashboard** — `GET /api/dashboard` answers from `DashboardHandler`: sources by state, jobs running and queued, the events that today's succeeded jobs wrote, each running campaign's progress and its current step, and the last 10 runs of any kind. The page composes `fn-page-header`, `fn-stat-row`, `fn-campaign-card`, `fn-run-list` and `fn-source-attention` ("Needs you"), and shows the mocks' empty, loading and error states. Its request carries `SHOWS_ITS_OWN_ERRORS`, so a 500 shows "Couldn’t load the dashboard." rather than the server error page.
- **Sources** — `GET /api/sources?tab=&search=&page=&type=&topic=&category=` answers from `SourceViews`: a count for each tab (all, approved, attention, review, rejected, retired) among the sources the type, topic and category menus leave, the rows of one page of 50 matching the tab, the menus and a search of names and addresses, every source that needs attention for "Needs you", and `choices`: the types, topics and categories the catalog holds, which are all the menus offer. A type that does not exist answers 400. A source's categories are `Source.Categories`, a JSON column: each job that succeeds adds the categories of the events it wrote, so a source that has never written an event is in no category. Each row carries its schedule, last run, and health: the share of the last 30 days' finished job runs that worked. `GET /api/sources/{id}` adds every recorded detail, the sample, the last 10 runs, how many runs it has had and the events they wrote, or answers 404 "No source with that ID.". The page composes `fn-source-attention`, `fn-source-list` (whose search shows "No sources match" with "Clear search"), `fn-filter-menus` in the list's `filters` slot beside the search, and `fn-pagination`. The tab, menus, search and page live in the address; with a menu chosen and nothing left, the list says "No sources match these filters." with "Clear filters" rather than "No sources yet". The drawer is the child route `/sources/:id`, so opening and closing it keeps the list. It composes `fn-dialog drawer`, `fn-description-list variant="source"`, `fn-alert`, `fn-quote`, `fn-sample-list` and `fn-recent-runs`, and shows the facts each state needs: healthy, awaiting review, needs attention, no adapter yet, rejected and retired. A web page, download or GraphQL source with no generated adapter shows "No adapter yet". Upcoming events show "—" until the catalog counts them.
- **Source actions** — the drawer's footer offers what each state allows: Reject and Approve for a candidate; Retire and Schedule for an approved source; Record fixture, Test adapter and Generate a new adapter for one that needs attention; Generate adapter for one with no adapter. Each action is a dialog in the `sources` library over the drawer, composed from `fn-dialog` and the form components, with its invalid, busy and failed states. `SourceActionEndpoints` maps `POST /api/sources/{id}/approve`, `reject`, `retire` and `schedule` to the handlers the commands use, so the same rules apply, and answers with the source as the drawer shows it. A refusal is a 400 problem whose title the dialog shows, a missing source is a 404, and the dialog keeps what was typed. `fixture` and `test` answer with the items recorded, and with how the adapter did against them; the drawer says so in a toast. `POST /api/sources/{id}/adapter` starts generating in the background through `AdapterGenerations`, one at a time for each source, with the step that started last reported through `IProgress<GenerationStep>`. `GET /api/sources/{id}/adapter` answers with that step and, once it ends, the result, or 204 when none has run since Fonti started. The dialog asks every second while it runs and can be closed while generation carries on.
- **Jobs** — `fonti serve` runs the jobs it is asked for in `JobQueue`, a singleton in the application layer: a source waits there until a slot is free, then runs through `IJobRunner` with the batch's rules, up to 4 at once and never 2 against one host, each with a cancellation token of its own. `JobActions` queues a source after the checks a job makes, so a refusal shows at once (400), refuses one already queued or running (409), and with `clear` first says the source no longer needs attention, as Retry and Clear and retry do. It queues every due source for Run all due, and cancels a running job, which stops after its current request as L2-034 says; a run that has ended, or that a `fonti run` in another terminal started, answers 409. `JobViews` answers `GET /api/jobs?result=&search=&page=&topic=` with a count for each result tab among the runs of the sources the search and the topic leave (a run records no topic of its own, so the topic is its source's), the topics the catalog holds for the topic menu, the events today's jobs wrote, 50 runs a page newest first and the queue; `GET /api/runs/{id}` with the run record, the first 20 events of its file, the left-out counts by reason and its log lines, which `IRunLog` reads from the daily log files by `RunId`, with Serilog's quotes taken off; `GET /api/runs/{id}/file` downloads the file; `GET /api/jobs/due` lists the due sources and how many that need attention are skipped. The Jobs screen composes `fn-source-list kind="runs"` with `fn-filter-menus` (Topic) beside its search, whose words, columns and actions (Cancel, Retry, Open as a link, Queued) follow the jobs mock, with `fn-run-due` and `fn-cancel-run` dialogs. The run page `/jobs/:id` composes `fn-back-link-admin`, `fn-page-header`, `fn-stat-row`, `fn-event-table`, `fn-left-out-list`, `fn-description-list`, `fn-run-log`, `fn-progress-bar` and `fn-alert` for each result. The source drawer offers Run now to an approved source and Clear and retry to one that needs attention; its button says Queued or Running, disabled, while the job waits or runs. `ChangeMarks` counts the queue, so the stream tells every page when a source is queued.
- **Campaigns** — `GET /api/campaigns` answers from `CampaignViews`: every campaign, newest first, with its status (running, waiting, stopping, stopped or finished), times, steps and counts, and each profile with the size of its plan for the start dialog. `GET /api/campaigns/{id}` adds the coverage grid, the step it is on and today's budgets. Each finished step adds what it found to `Campaign.Coverage`, one count of sources and events per category and municipality, stored as JSON; the grid lists the profile's municipalities and categories in order, marks the cell being searched, and leaves `null` where nothing has searched yet. `POST /api/campaigns` checks 1 to 720 hours ("Choose from 1 hour to 30 days (720 hours).") and refuses a profile that already has one running with 409 and its ID, then starts it through `StartCampaignHandler` and runs it in `CampaignRunner`. `CampaignRunner` is a singleton in the application layer that `CampaignWorker` uses too, so a campaign never runs twice in one process; each run pauses at its checkpoint when `fonti serve` stops. `POST /api/campaigns/{id}/stop` answers 202 when it asks the running process to stop at its next checkpoint, 200 when it stopped one nothing was running, and 409 when it is already stopped or has ended; `resume` carries on from the last checkpoint. A campaign that stops by itself, such as when the language model has no key, keeps the reason in `Campaign.Problem` until it is resumed. The `campaigns` library composes `fn-page-header`, `fn-campaign-card`, `fn-stat-row`, `fn-coverage-grid`, `fn-progress-bar`, `fn-alert` and `fn-dialog`. `CampaignToasts` compares each campaign's status with the last one the screen saw and shows the mocks' toasts: waiting for tomorrow's budget, stopped with its reason and a Resume action, and plan complete.
- **Profiles and settings** — the `profiles` library lists the profiles with `fn-profile-card` and shows one with `fn-description-list`, `fn-category-list`, `fn-chips` and `fn-switch`; the switch saves at once, shows "Saving…" and then what changed, and goes back if it couldn't be saved (L2-048). `GET /api/settings` reads `config.json` with where it is, the data folder, the address and the User-Agent's start; a file that can't be read answers 500 with its path and problem, and the screen shows it. `POST /api/settings` sends the values as the owner typed them, and `SaveSettingsHandler` checks each by the rules `fonti config set` uses: it saves all of them or none, keeps what the screen doesn't show (import targets and the key's variable), and answers 400 with the rule each refused value broke. The screen then lists them in an error summary that takes focus, with a link to each field, and marks each field. With no contact it warns that Fonti makes no request until one is added (L2-024). The rules live only on the server, so the screen and the command never disagree.
- **Toasts** — `Toasts` in `@fonti/components` holds the toasts, and `fn-toasts` shows them: once in the shell, and inside each open `fn-dialog`, because a modal dialog makes the page below it inert. The outlet opened last shows them. A toast with an action, such as "Try again", stays until it is dismissed; any other goes after 6 seconds.
- **Live changes** — `LiveChanges`, a hosted service, tells every page on `/api/hub` what changed. Every second it reads `ChangeMarks`: a hash of each source's state, attention and last run, of the newest 50 runs and every running or queued one, and of each campaign's state and progress. It reads the catalog rather than listening inside the process, so a `fonti run` in another terminal shows too. When a hash changes it sends `changed` with `source`, `job` or `campaign`. When `fonti serve` starts stopping it sends `stopping`, and the hub then closes, so with nothing to finish the page goes straight to "Fonti has stopped". `/api/stream` was removed with the move to the hub (#141).
- **Connection banner** — the shell shows it in `.banner-slot` with `fn-alert banner`: warning "Lost connection to Fonti. Retrying…" with "Retry now", success "Reconnected" for 4 seconds, info "Fonti is stopping" and danger "Fonti has stopped". The connection flag in the rail turns off while lost or stopped.
- **`components` library** — the design-system components extracted from `docs/design-system/`.
- **Feature libraries** — `dashboard`, `sources` (list, drawer, approve, reject, retire, schedule, generate adapter), `jobs` (runs, run detail, cancel, run due), `campaigns` (list, detail, coverage grid, start, stop), `profiles` (list, profile page, automatic approval switch) and `settings` (settings and sign-in pages). Each exports a lazy route table.
- **Lists** — 50 rows per page from the API, so a list renders the same 50 rows whatever the catalog holds; filters and search run on the server, and each keystroke asks for the new page with no wait. `SourceViews` reads the last 30 days of runs only for the sources on the page and under Needs you, not for the whole catalog. `e2e/tests/performance.spec.ts` checks, inside the page, that 10,000 sources and 100,000 runs show their first rows within 1 second and that a search shows its result within 300 ms (L2-060).
- **Accessibility** — every screen meets WCAG 2.2 AA, and `e2e/tests/accessibility.spec.ts` runs axe on each of the 13 screens in `e2e/fixtures/screens.ts`, in the light and the dark theme, and checks each at 320 px. Changes that happen by themselves are said through a polite live region: `Announcer` in `@fonti/components` holds the message and the shell's one `fn-announcer` reads it. The jobs library's `RunAnnouncements` says when a run on the screen ends, such as "Run run_4822 for City of Mississauga · drop-in programs succeeded: 12 events.", and `CampaignToasts` says a campaign's end or its carrying on after a wait, where no toast does. The theme follows the system with a manual switch, and reduced motion turns every animation off (L2-059).

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-053` | `L1-018` | The dashboard shall show source states, jobs, campaign progress, today's events and the last 10 runs. |
| `L2-054` | `L1-018` | The Jobs screen shall list, run, cancel and open runs, with log lines, left-out counts, the first 20 events and the JSON download. |
| `L2-055` | `L1-018` | The Sources screen shall list, filter and search sources, open one in a drawer, and approve, reject, retire, record fixtures and generate or test adapters. |
| `L2-056` | `L1-018` | The Campaigns screen shall start, stop and resume campaigns and show progress and a coverage grid. |
| `L2-057` | `L1-018` | Every screen shall show a change within 2 seconds without a reload, and say when the connection is lost and reconnect. |
| `L2-058` | `L1-019` | The interface shall follow Oggio Admin's responsive layout from 320 px, with a side rail from MD and a bottom bar below it. |
| `L2-059` | `L1-019` | Every screen shall meet WCAG 2.2 AA, work by keyboard, announce state changes and follow the system theme. |
| `L2-060` | `L1-011` | Every screen shall be usable within 1 second on a full catalog, with lists of 50 rows filtered within 300 ms. |

## Diagrams

### System context

The owner works in the browser on the same computer.

![C4 system context: browse and act in the web interface](diagrams/c4-context.png)

### Containers

The Angular application calls the local API and listens to its event stream.

![C4 container view: browse and act in the web interface](diagrams/c4-container.png)

### Components

Feature libraries reach the API only through the api library and compose screens only from the components library.

![C4 component view: browse and act in the web interface](diagrams/c4-component.png)

### Class structure

The class diagram shows the types the feature introduces and how they relate.

![Class diagram: browse and act in the web interface](diagrams/class-structure.png)

### Behaviour — review a source from the list

The sequence traces each step that enforces a requirement to its L2 identifier.

![Sequence diagram: review a source from the list](diagrams/sequence-review.png)

### Behaviour — generate an adapter from the source drawer

Generation runs in the background, so the dialog shows each step as it starts and the owner can close it while it carries on.

![Sequence diagram: generate an adapter from the source drawer](diagrams/sequence-generate-adapter.png)

### Behaviour — run a source now, then cancel it

The queue refuses a source that is already queued or running, and a cancelled job stops after its current request and writes nothing.

![Sequence diagram: run a source now, then cancel it](diagrams/sequence-run-and-cancel.png)

### Behaviour — start a campaign, then stop and resume it

The start dialog checks the hours before it sends them, and the server checks them again. Stop asks the process that runs the campaign to stop at its next checkpoint, so no finished step is lost or repeated.

![Sequence diagram: start a campaign, then stop and resume it](diagrams/sequence-campaign.png)

### Behaviour — save the settings

The server checks every value by the rules of `fonti config set` and saves all of them or none.

![Sequence diagram: save the settings](diagrams/sequence-settings.png)

### Behaviour — a job finishes while the dashboard is open

The stream reads the catalog every second, so a job that another terminal runs shows within 2 seconds; a dropped connection retries until `fonti serve` answers.

![Sequence diagram: a job finishes while the dashboard is open](diagrams/sequence-live-dashboard.png)
