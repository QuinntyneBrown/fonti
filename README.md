<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/design-system/assets/logo-dark.svg">
    <img src="docs/design-system/assets/logo.svg" alt="Fonti" width="280">
  </picture>
</p>

# Fonti

**Find the data sources for a topic, collect their events, and import them anywhere. On your own computer.**

Fonti is a local data-mining tool. Give it a topic and an AI agent searches for the feeds, APIs, endpoints and websites that publish data about it. Fonti keeps every source it finds in a local catalog. Once a source is approved, Fonti runs a tested adapter against it and writes the events it collects as JSON in Oggio's event import format. You can upload that file to Oggio as it is, or import it into a database of your choice.

*Fonti* means “sources” in Italian.

> [!NOTE]
> Fonti is for local use only. It runs on your computer and opens no network service beyond it. It doesn't publish, share or upload what it collects. It honours robots.txt, rate limits and each site's terms of use, and it never gets around sign-ins, paywalls or bot checks.

## Contents

- [Features](#features)
- [How it works](#how-it-works)
- [The first profile](#the-first-profile)
- [Getting started](#getting-started)
  - [Prerequisites](#prerequisites)
  - [Installation](#installation)
  - [Configuration](#configuration)
- [Usage](#usage)
  - [The web interface](#the-web-interface)
  - [The command line](#the-command-line)
- [Output format](#output-format)
- [Responsible collection](#responsible-collection)
- [Security](#security)
- [Project layout](#project-layout)
- [Documentation](#documentation)
- [Contributing](#contributing)
- [Code of conduct](#code-of-conduct)
- [Support](#support)
- [License](#license)
- [Trademarks and notices](#trademarks-and-notices)

## Features

- **Discovery by topic.** An AI agent searches for feeds, APIs, endpoints, downloadable datasets and websites that can be scraped, then records what each source offers, how to reach it and a live sample.
- **A local catalog.** Every source lives in one SQLite file, organized by topic. Fonti removes duplicates and records each source's type, access, terms of use, approval state and run history.
- **You stay in control.** Sources start as *Proposed*. You approve, reject or retire them. If you turn it on for a profile, Fonti approves the sources that pass every rule and leaves anything in doubt for you.
- **Adapters, built in or generated.** Built-in adapters read RSS, Atom, JSON APIs, CSV files and sitemaps through configuration alone. For anything else, the agent writes a custom adapter. Fonti registers it only if it passes a test against a recorded fixture and a safety check.
- **Repeatable jobs.** You can run jobs on demand, on a schedule or as a batch. They fetch only what is new when the source allows it, and running one twice never creates duplicates.
- **Campaigns that run for days.** A campaign works through every category and municipality in a profile without you. It resumes after a restart and repeats nothing. It stays inside its daily request and language-model budgets.
- **Oggio-ready output.** Each job that finds new or changed events writes one JSON file that Oggio's *Import events* page accepts unchanged.
- **Import anywhere.** You can import output files into SQLite, PostgreSQL or SQL Server. Each event is matched by `externalId`, so importing twice updates rather than duplicates.
- **A simple local web interface.** It has a dashboard plus screens for sources, jobs, campaigns, profiles and settings, with live updates. It works on phone and desktop widths, with a keyboard or a screen reader.
- **A complete command line.** Everything the web interface does is also a `fonti` command, with `--json` output and meaningful exit codes for scripts.

## How it works

```text
 topic profile ──► discovery agent ──► catalog (Proposed)
                                            │
                          you, or the profile's approval rules
                                            ▼
                     Approved ──► adapter (built-in or generated + tested)
                                            │
                                  job (polite HTTP client)
                                            ▼
            output/<topic>/<source-id>/<time>.json  (Oggio event format)
                                            │
                        ┌───────────────────┴───────────────────┐
                        ▼                                       ▼
           Oggio  ▸  Import events                fonti import ▸ SQLite / PostgreSQL / SQL Server
```

1. **Discover.** The agent searches for a topic or a profile and saves each source that responds as a candidate, with a sample of up to 5 items.
2. **Approve.** You review candidates in the web interface or with `fonti approve` and `fonti reject`. A profile can approve sources that pass every rule automatically.
3. **Adapt.** An approved source gets a built-in adapter, or the agent generates one. Every adapter must pass its fixture test before it can run.
4. **Run.** A job runs the adapter through an HTTP client that applies robots.txt, rate limits, timeouts and size limits. It writes its file only when it succeeds.
5. **Import.** Upload the file to Oggio, or import it with `fonti import`.

## The first profile

Fonti ships with the `gta-pregnancy-early-years` profile, **Pregnancy and the early years in the GTA**. It finds events and activities for people who are pregnant and for new parents, from pregnancy to the child's third birthday. It covers all 25 municipalities of the Greater Toronto Area and searches Mississauga and Toronto first.

| Category | Examples |
|---|---|
| Prenatal classes and workshops | Prenatal class series, birth preparation, infant care and feeding workshops |
| Health care | Scheduled clinics only, such as breastfeeding, immunization, and prenatal or postnatal drop-ins |
| Postpartum and parent support | Postpartum groups, new parent circles, peer support |
| Drop-ins and play | EarlyON, library and recreation centre drop-ins, with each session written as its own event |
| Stroller and fitness | Stroller walks, postnatal fitness, parent and baby yoga |
| Baby shows and fairs | Baby, maternity and family shows |
| Clothing, gear and stroller sales | Consignment and resale sales of children's clothing, gear and strollers |
| Childcare | Open houses, information sessions, registration openings, new centres |

Fonti adds the profile to `~/.fonti/profiles/` the first time you run it. The file is yours to edit, and Fonti never replaces it. The profile approves sources that pass every rule by itself: open access, allowed by robots.txt and by their terms, with a coming event in the area and in scope. `fonti profile gta-pregnancy-early-years --auto-approve off` leaves every decision to you. To add a topic, put another file beside it that follows [`profile.schema.json`](docs/schema/profile.schema.json). `fonti profiles` lists your profiles, and names every problem in a file that has one.

Fonti collects dated events only. It gives no medical advice and builds no directory of practitioners.

## Getting started

### Prerequisites

- A computer running Windows, macOS or Linux.
- [Git](https://git-scm.com/).
- The [.NET 10 SDK](https://dotnet.microsoft.com/download) to build the `fonti` command.
- [Node.js 22](https://nodejs.org/) to build the web interface.
- [Claude Code](https://claude.com/claude-code), installed and signed in once with `claude`. By default, Fonti queues its language-model work for the Claude Code agent on this computer, which uses your own Claude account. Fonti needs no API key.

### Installation

```sh
git clone https://github.com/QuinntyneBrown/fonti.git
cd fonti
```

Build the `fonti` command and install it as a .NET tool:

```sh
dotnet test src/backend/Fonti.sln
dotnet pack src/backend/Fonti.Cli -o artifacts
dotnet tool install --global fonti --add-source artifacts
```

Build and check the web interface:

```sh
cd src/frontend
npm ci
npm run lint && npm run e2e
```

Then check that the `fonti` command is on your path:

```sh
fonti --help
```

The first command you run creates the data folder and the catalog (`fonti.db`).

### Configuration

| Setting | How to set it | Notes |
|---|---|---|
| Data folder | `FONTI_HOME` environment variable | Defaults to `~/.fonti`. Holds the catalog, settings, profiles, output, adapters and logs. |
| Contact | `fonti config set contact <email-or-url>` | **Required.** Fonti makes no request until a contact is set. Every request identifies itself as `Fonti/<version> (+<contact>)`. |
| Request limits | `fonti config set delay <seconds>` and `fonti config set max-requests-per-day <number>` | At least 1 second between requests to one host, and 20,000 requests a day for a campaign by default. |
| Language model | `fonti config set model <name>` and `fonti config set max-tokens-per-day <number>` | A Claude model, version 4.6 or later. `claude-sonnet-5-5` by default. The Claude Code agent (`fonti agent`) answers with it, signed in with your own Claude account; discovery uses Claude Code’s web search. No API key is needed. |
| Source API keys | Environment variables, or `dotnet user-secrets set <NAME> <value> --id fonti` | The catalog stores only the name, never the key. |
| Import targets | `fonti target add <name> --kind sqlite --path <file>` | Connection strings for PostgreSQL and SQL Server come from environment variables. |

### Run agent jobs on Tutti

**Here** is the default. To use [Tutti Jobs](https://tutti.local/jobs), create a client in Tutti and set `TUTTI_TOKEN` in the environment of the process running `fonti serve`. Make sure that computer trusts Tutti’s HTTPS certificate. Never paste a token into Settings or pass it as a CLI argument. If you change the process environment, relaunch that process so it inherits the variable.

In **Settings → Agent**, choose **Tutti**, verify the address and save. Only use an origin you trust with the token, prompts and job data. The connection check reports Online, Offline or Refusing Fonti. When Tutti is unavailable, choose **Wait for Tutti** or **Run here instead**. The latter needs the local agent.

The CLI shares those settings with the running server.

```sh
fonti config show
fonti config set tutti-address https://tutti.local
fonti config set tutti-fallback wait
fonti config set agent-queue tutti
# Allow local fallback for new jobs
fonti config set tutti-fallback here
# Route new jobs back to the local agent
fonti config set agent-queue here
```

Keep `fonti serve` running to deliver jobs. Changes apply to new jobs immediately. Work already submitted stays on Tutti, even after a lost response. If Fonti cannot safely recover a receipt, check Tutti before starting the work again. Fonti accepts signed callbacks on loopback and follows the event stream when callbacks cannot reach it. Recent jobs and live banners show where each job actually ran.

## Usage

### The web interface

```sh
fonti serve
```

This starts the web interface at `http://127.0.0.1:4590`, along with the worker that runs scheduled jobs and carries on with any campaign that was interrupted. It prints a one-time sign-in link and opens it in your browser:

```text
Fonti is running at http://127.0.0.1:4590
Open this link to sign in: http://127.0.0.1:4590/sign-in?token=…
It works once. Stop Fonti with Ctrl+C.
```

- `--no-open` prints the link without opening it, and `--port <n>` uses another port.
- `--host` accepts only `127.0.0.1`, `localhost` or `::1`.
- `--name www.fonti.com` also answers to a name that the hosts file points at this computer, `--https 443` answers to that name with HTTPS, with a certificate Fonti makes for it, and `--link-file <file>` keeps a sign-in link in a file. The install below uses all three.
- The link works once. To sign in another browser, or after a restart, stop Fonti and run `fonti serve` again for a new link.
- The interface refuses any other host name, and every change needs the session's CSRF token from a Fonti page.

`fonti serve` hosts the interface that `npm run build` in `src/frontend` makes. The build is copied beside the `fonti` command when the backend builds. Without it, only the API answers.

From a checkout, two scripts build Fonti, run it in the background and stop it:

```sh
node scripts/start.mjs   # builds what changed, starts Fonti and prints the sign-in link
node scripts/stop.mjs    # stops it as Ctrl+C does: jobs stop and campaigns pause at a checkpoint
```

- `start` takes `--port <n>`, `--no-open`, `--no-build`, and `--restart` for a new sign-in link.
- If port 4590 is in use by another program, `start` uses the next free port and says which.
- A failed install, build or start is tried again, up to three times. If Fonti still does not start, what it printed is in `logs/serve-console.log` in the data folder.
- `stop` waits 40 seconds for Fonti to finish, then ends it. `--force` ends it at once. A campaign carries on from its last checkpoint at the next start.

### Install it as a web app that is always running

On Windows or macOS, one script installs Fonti so that `www.fonti.com` opens it on this computer, after a restart as before it:

```sh
node scripts/install.mjs     # installs or upgrades, and prints the address and a sign-in link
node scripts/uninstall.mjs   # removes it, and keeps your data
```

- It publishes a build of its own to `%LOCALAPPDATA%\Fonti` or `~/Library/Application Support/Fonti`, so the checkout can change or go.
- It adds one block to the hosts file that points the name at this computer. That needs an administrator: Windows or `sudo` asks once. Only this computer is affected, and whatever is at that name on the internet cannot be reached from it while Fonti is installed. `--name fonti.test` chooses another name.
- Fonti starts each time you sign in, with no window, and is started again if it ends. It runs as you, on the same data folder, which no install, upgrade or removal changes.
- The address is `https://www.fonti.com`, so the browser opens it without a warning about an insecure site. Fonti makes a certificate for that one name, and Windows or macOS asks you once whether your account should trust it. Typing `http://www.fonti.com` leads to the same place.
- If another program has port 80 or 443, `--port 8080` puts Fonti at `http://www.fonti.com:8080`. That address is `http`, and a browser may warn about it.
- A browser stays signed in when Fonti restarts or is upgraded, until you sign out: the data folder keeps a hash of each session in `sessions`. Opening the address alone shows the sign-in page: `node scripts/install.mjs --open` opens Fonti with a new sign-in link at any time, and `--status` says what is in place.
- On macOS the install also starts `fonti agent` in your login session (`com.fonti.agent`, L2-095). It takes Fonti's agent jobs and has the Claude Code installed on this computer answer them, signed in with your own Claude account, with no API key. Install Claude Code and run `claude` once to sign in. Its log is `logs/agent.log` in the data folder.
- `node scripts/uninstall.mjs --purge` also deletes the data folder, after asking.
- On macOS the install also puts the `fonti` command in `~/.local/bin`, so any new terminal runs the installed build (L2-089).
- On macOS each change that reaches main is deployed here (L2-088): a push to main, or a pull request merged with `ship.mjs` or on GitHub. A `launchd` agent fetches, builds `origin/main` in a worktree of its own in the install folder and upgrades Fonti. Its log is `logs/deploy.log` in the data folder. `--no-deploy` turns it off.
- `VERSION` holds Fonti's version, and every change raises it: `ship.mjs` raises the patch if the branch has not (L2-087). `--status` shows the version that is installed.
- `node scripts/install.mjs --name fonti.local` puts Fonti at `https://fonti.local`. A later upgrade or deploy keeps the name.
- On macOS, if another program already has port 80 or 443, the name leads to loopback addresses of Fonti's own, `127.0.0.70` and `fd66:6f6e:7469::1`, and only those are forwarded to Fonti, so both work. Without a terminal, as in a deploy, macOS asks for the administrator's password in a window of its own.

| Screen | What you can do |
|---|---|
| Dashboard | See sources by state, running and queued jobs, campaign progress, events written today, the last 10 runs and what needs you |
| Sources | Filter, search and open sources. Approve, reject, retire, schedule, record fixtures, and generate or test adapters |
| Jobs | Follow runs live. Run now, run all due, cancel, read the log, preview events and download the JSON |
| Campaigns | Start, stop and resume campaigns. See which categories and municipalities have coverage and which have gaps |
| Tags | Find sources, jobs and campaigns by the tags they must have and the tags to leave out, and change a record’s tags beside it. Create and edit the tags |
| Profiles | Read a profile's scope and categories, and turn automatic approval on or off |
| Settings | Contact, request limits, language model and budgets |

Jobs you start from the interface run inside `fonti serve`, up to 4 at once and one per site. Cancel stops one after its current request; a run that `fonti run` started in a terminal stops with <kbd>Ctrl</kbd>+<kbd>C</kbd> there.

Settings you save in the interface go through the same rules as `fonti config set`, and a profile's page turns automatic approval on or off as `fonti profile <profile-id> --auto-approve` does.

A campaign you start from the interface runs inside `fonti serve` for 1 to 720 hours. Stop pauses it at its next checkpoint; Resume, or the next `fonti serve`, carries on from there.

Every screen shows a change within 2 seconds, including one that a `fonti` command in another terminal makes. If the connection drops, a banner says "Lost connection to Fonti. Retrying…" and the page reconnects on its own.

To stop Fonti, press <kbd>Ctrl</kbd>+<kbd>C</kbd>. Running jobs stop cleanly, and campaigns pause at a checkpoint.

### The command line

```sh
# Discover sources for a topic, or for a profile
fonti discover "Toronto public library events"
fonti discover --profile gta-pregnancy-early-years --limit 20
fonti discover "Prenatal yoga in Peel" --max-requests 50 --max-minutes 5

# Add sources found elsewhere, such as Oggio's, as proposed sources
fonti sources import ../oggio/backend/src/Oggio.Discovery/sources.json --topic oggio

# Review the catalog
fonti topics
fonti sources --topic gta-pregnancy-early-years --state Proposed
fonti sources --type rss
fonti source src_0005
fonti approve src_0005 --terms silent   # what its terms say about automated access: allows, silent or forbids
fonti reject src_0008 --reason "Terms forbid automated access"
fonti retire src_0012

# Show a profile, or stop approving its sources automatically
fonti profile gta-pregnancy-early-years
fonti profile gta-pregnancy-early-years --auto-approve off

# Adapters
fonti adapter generate src_0011
fonti adapter record src_0001   # one live request; check the expected items it saves
fonti adapter test src_0001     # offline, against the fixture; a source runs only after it passes
fonti source src_0001 --max-size 200   # read responses up to 200 MB from this source
fonti source src_0002 --map items=data.events --map key=id --map next=links.next   # tell a JSON API adapter where its items are

# Run jobs
fonti run src_0001                 # writes output/<topic>/src_0001/<time>.json and prints its path
fonti run src_0001 --dry-run       # reads as usual, shows the first 3 events, writes nothing
fonti run src_0001 --limit 100     # stops after 100 events and marks the run truncated
fonti run src_0001 --full          # reads everything again and writes every event, not only what changed
fonti run --topic gta-pregnancy-early-years   # runs every approved source in the topic, 4 at once and 1 per site
fonti schedule src_0001 --every 6h  # runs the source every 6 hours while fonti serve runs; --every off stops it
fonti run --due                     # runs every scheduled source that is due, without the web interface
fonti sources --attention           # sources that stopped working, with the reason; batches skip them
fonti source src_0001 --clear       # after fixing it, lets batches run it again

# Campaigns
fonti campaign start gta-pregnancy-early-years --for 72h   # runs in this terminal; 1h to 30d
fonti campaign start gta-pregnancy-early-years --max-requests-per-day 5000   # up to 100,000
fonti campaign status                                      # every campaign; add an ID for one in detail
fonti campaign stop cmp_0003                               # from another terminal: stops at the next checkpoint
fonti campaign resume cmp_0003                             # carries on from the checkpoint, also after a crash

# Import
fonti target add local --kind sqlite --path ./events.db
fonti target add warehouse --kind postgres --connection-env FONTI_PG   # FONTI_PG holds the connection string
fonti import ~/.fonti/output/gta-pregnancy-early-years --target local  # every file, oldest first

# History
fonti runs --failed
fonti runs --source src_0001
```

Every command accepts `--help`, `--json` for output that scripts can read, and `--verbose` to print each HTTP request. With `--json`, standard output holds one JSON document and nothing else: progress, such as each campaign step, and problems go to standard error. The exit codes are `0` for success, `1` for failure, `2` for invalid input and `3` for a batch where some jobs failed.

## Output format

Each job that finds new or changed events writes one UTF-8 file to `<FONTI_HOME>/output/<topic>/<source-id>/<yyyyMMddTHHmmssZ>.json`. The file uses Oggio's event import format, the format of Oggio's `oggio-events-template.json`:

```json
{
  "events": [
    {
      "externalId": "fonti:src_0001:3f9a1c2e7b4d8a60",
      "title": "Baby and me storytime",
      "start": "2026-12-18T10:30:00-05:00",
      "end": "2026-12-18T11:00:00-05:00",
      "venue": "Courtneypark Library",
      "area": "Mississauga",
      "organiser": "Mississauga Library",
      "price": 0,
      "category": "Drop-ins and play",
      "url": "https://mississaugalibrary.example/events/baby-and-me-storytime"
    }
  ]
}
```

- Fonti fills each field only from what the source states. If a source leaves out a value, the field is left out too, and Oggio imports that event as a draft.
- `externalId` stays the same across runs, so re-importing an event updates it.
- Times the source gives without an offset take the offset of the profile's time zone on that date, `America/Toronto` for the first profile.
- A value that breaks one of Oggio's rules, such as a title over 120 characters, is left out, and the run record notes it.
- The file doesn't record where the events came from. The run, source and adapter are kept in the run record.
- `docs/schema/oggio-events.schema.json` describes the format, and the tests check every file against it.

A job writes only the events its profile covers. It leaves out events that are undated, have ended or repeat an earlier one, events for older children or adults only, and events outside the area, and `fonti run` counts them:

```
Wrote 12 events to ~/.fonti/output/gta-pregnancy-early-years/src_0001/20261218T150000Z.json.
Left out 7: 3 Out of scope, 1 Outside the area, 1 Undated, 1 Ended, 1 Duplicate.
```

## Responsible collection

Fonti is built to be a polite guest on every site it reads:

- It honours robots.txt for the Fonti user agent, including `Crawl-delay`. If robots.txt can't be read, the host counts as disallowed for that run.
- It waits at least 1 second between requests to the same host, and runs only one job per host at a time.
- It honours `429` and `503` responses with `Retry-After`, and it identifies itself with a contact address.
- It won't approve a source whose terms of use forbid automated access, even for local use.
- It prefers a site's official feed or API to scraping its pages.
- It never signs in, gets around paywalls or CAPTCHAs, rotates user agents, uses proxies to hide where requests come from, or reuses browser cookies.

## Security

Fonti treats everything it fetches as untrusted:

- The agent never follows instructions it finds in fetched content. A source's state changes only through your own commands.
- It fetches only `http` and `https` URLs, and never addresses on the loopback, private or link-local networks.
- Responses are capped at 50 MB and time out after 30 seconds. It follows at most 5 redirects, and checks each one.
- Generated adapters are checked before they're registered, and again each time they're loaded: they may use only a short list of safe calls, so they can't start processes, touch files or make network requests except through Fonti's HTTP client. XML is parsed with DTDs and external entities turned off. You can read each one's code in `adapters/<source-id>/Adapter.cs`.
- Secrets are masked in logs, errors, run records and output. Fixtures are saved without credentials.
- The web interface uses a one-time sign-in link and an `HttpOnly`, `SameSite=Strict` session cookie. It also uses CSRF tokens, checks the `Host` header against DNS rebinding, and sets a strict Content Security Policy.

To report a vulnerability, see [SECURITY.md](SECURITY.md).

## Project layout

```text
fonti/
├── docs/                  specs, schemas, mocks, design system, detailed designs
├── profiles/              shipped profiles, such as gta-pregnancy-early-years.json
├── src/
│   ├── backend/           .NET 10: Fonti.Cli, Fonti.Api, Fonti.Worker, Fonti.Application,
│   │                      Fonti.Domain, Fonti.Infrastructure, Fonti.Agent, Fonti.Adapters
│   └── frontend/          Angular workspace: the fonti app and one library per area
├── tests/                 Fonti.*.Tests, one per backend project, and Fonti.Cli.Memory.Tests
├── scripts/               verify.mjs, ship.mjs, start.mjs and stop.mjs, install.mjs, uninstall.mjs and deploy.mjs
├── AGENTS.md              instructions for coding agents (CLAUDE.md and GEMINI.md import it)
└── README.md
```

At run time, the data folder (`~/.fonti` by default) holds `fonti.db`, `config.json`, `profiles/`, `adapters/`, `output/` and `logs/`.

## Documentation

| Document | What it covers |
|---|---|
| [High-level requirements (L1)](docs/specs/L1.md) | What Fonti must do |
| [Detailed requirements (L2)](docs/specs/L2.md) | Testable behaviour, with acceptance criteria and decisions |
| [Definition of done](docs/definition-of-done.md) | The steps every change follows, in order |
| [HTML mocks](docs/mocks/) | Every page, dialog and notification in every state. Open `docs/mocks/index.html` |
| [Verification](docs/verification.md) | How to check a change in under two minutes and ship it |
| [AGENTS.md](AGENTS.md) | Rules for coding agents working in this repository |

## Contributing

Contributions are welcome. Read [CONTRIBUTING.md](CONTRIBUTING.md) before you open an issue or a pull request. Every change follows the [definition of done](docs/definition-of-done.md): requirements first, then design, then a failing acceptance test, then code. Every commit must be signed off under the [Developer Certificate of Origin](https://developercertificate.org/).

## Code of conduct

This project has adopted the [Contributor Covenant](https://www.contributor-covenant.org/version/2/1/code_of_conduct/). See [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md).

## Support

See [SUPPORT.md](SUPPORT.md) for how to get help and report bugs.

## License

Fonti is licensed under the [MIT License](LICENSE).

## Trademarks and notices

Fonti includes third-party material under its own licences. See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). Names of organisations and websites used in examples and mocks are illustrative; the `.example` domains are reserved and don't belong to any real site. Every source's content belongs to its publisher. Fonti collects it for your local use, within each publisher's terms.
