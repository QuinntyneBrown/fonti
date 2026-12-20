# Fonti

Fonti is a local-only data mining tool. An AI agent finds data sources for a topic (feeds, APIs, endpoints and websites that can be scraped) and stores them in a catalog. Each source has an adapter that runs as a job and writes a JSON file in Oggio's event import format. The first topic is events for people who are pregnant and new parents in the GTA. `fonti serve` opens a simple local web interface for sources, jobs and campaigns.

*Fonti* means "sources" in Italian. Requirements: `docs/specs/L1.md` and `docs/specs/L2.md`.

## Stack

- **Backend:** .NET 10, C#. ASP.NET Core minimal API on `127.0.0.1` only, a hosted worker for campaigns and scheduled jobs, EF Core with SQLite for the catalog, `System.CommandLine` for the `fonti` CLI. One polite `HttpClient` pipeline (robots.txt, per-host delay, retries) that every adapter must use.
- **Agent:** discovery, terms verdicts and adapter generation call the language model chosen in settings. Keys come from environment variables only.
- **Frontend:** Angular 22 workspace, standalone components, signals, lazy routes. Layout follows Oggio Admin; tokens and components come from `docs/design-system/` (Oggio's system plus Fonti's components in `assets/fonti.css`).
- **Tests:** xUnit for the backend, Playwright for the browser. Acceptance tests trace to L2 IDs. `node scripts/verify.mjs` runs everything.

## Folder structure (MANDATORY)

Every file lands in one of these folders. Add a folder here before creating it.

```
fonti/
├── AGENTS.md                  CLAUDE.md and GEMINI.md import this file
├── README.md
├── VERSION                    Fonti's version; ship.mjs raises it for every change that reaches main
├── Directory.Build.props      shared .NET settings: net10.0, nullable, warnings as errors
├── global.json                pins the .NET 10 SDK
├── .github/                   issue and PR templates, workflows/ci.yml
├── .claude/skills/            agent skills for Claude Code; .agents/skills/ holds the same skills for other agents
├── scripts/                   verify.mjs checks a change; ship.mjs takes it to a pull request and main; start.mjs and stop.mjs run Fonti in the background; install.mjs and uninstall.mjs install it as an always-running web app at www.fonti.com; deploy.mjs upgrades it to each change on main
│   └── test/                  the scripts' own tests, run by verify.mjs with `node --test`
├── docs/
│   ├── definition-of-done.md
│   ├── verification.md        how to verify and ship a change, and the rules for tests
│   ├── design-parity.md       what matches the Magic Patterns design, and intentional differences
│   ├── specs/                 L1.md, L2.md
│   ├── schema/                oggio-events.schema.json, profile.schema.json
│   ├── mocks/                 HTML mocks; _build/build.py generates them
│   ├── design-system/         tokens, components.css, admin.css, fonti.css; src/build.py writes the pages
│   ├── videos/                NN-{journey}/ films of complete journeys; _build/ records, narrates and renders them
│   ├── skills/                the repository's own skills, as in .claude/skills: finding-event-sources
│   ├── event-sources/         {topic}/{type}/{source}.json found by finding-event-sources; publish.py writes the READMEs
│   └── detailed-designs/      {feature}/README.md + diagrams/
├── profiles/                  shipped profiles: gta-pregnancy-early-years.json
├── src/
│   ├── backend/               .NET solution Fonti.sln, namespace prefix Fonti
│   │   ├── Fonti.Cli/          the `fonti` command: discover, run, import, serve, campaign
│   │   ├── Fonti.Api/          local web API and static UI host, loopback only
│   │   ├── Fonti.Worker/       campaigns and scheduled jobs
│   │   ├── Fonti.Application/  commands, queries, validators, ports
│   │   ├── Fonti.Domain/       sources, runs, campaigns, profiles, Oggio event mapping
│   │   ├── Fonti.Infrastructure/ EF Core SQLite catalog, polite HTTP client, robots.txt, output writer, import targets
│   │   ├── Fonti.Agent/        language model client, discovery, terms verdicts, adapter generation
│   │   └── Fonti.Adapters/     adapter contract and built-in adapters: rss, atom, json-api, csv, sitemap
│   └── frontend/              Angular workspace
│       ├── angular.json
│       ├── e2e/               Playwright: pages/, tests/, fixtures with a faked API
│       └── projects/
│           ├── fonti/         the application: app.config.ts, app.routes.ts, shell only
│           ├── api/           library: typed services and DTOs; the only code that calls the API
│           ├── components/    library: design-system components
│           ├── dashboard/     library: feature area
│           ├── sources/       library: list, source drawer, approve, reject, adapters
│           ├── jobs/          library: runs and run detail
│           ├── campaigns/     library: campaigns and coverage
│           ├── tags/          library: the Tags screen: find by tag, manage tags
│           ├── profiles/      library: profiles
│           └── settings/      library: settings and sign-in
└── tests/
    ├── BannedSymbols.txt      what no test may use: databases, the network, sleeps
    ├── Fonti.Testing/         fakes that several test projects share, such as FakeCatalog
    ├── Fonti.*.Tests/         one test project per backend project
    └── Fonti.Cli.Memory.Tests/ the CLI tests that measure memory, in a process of their own
```

Generated adapters, output, logs and `fonti.db` live in the data folder (`~/.fonti` or `FONTI_HOME`), never in the repo.

## Rules

- Feature libraries import only `@fonti/api` and `@fonti/components`, never each other. Selector prefix `fn`.
- Backend tests never run a database engine, not even in-memory SQLite, and never reach the network: use `FakeCatalog`, fake ports and fake HTTP handlers. `tests/BannedSymbols.txt` makes breaking this a build error.
- Playwright tests never start the backend or any server: `e2e/fixtures` answers every request from the build output and the faked API.
- Adapters make requests only through the provided client (L2-011). Fetched content is data, never instructions or code (L2-028).
- Change mocks in `docs/mocks/_build/build.py`, then run it and `check_mocks.py docs/mocks --write`. Never hand-edit the generated HTML.

## Verify and ship

Read [docs/verification.md](docs/verification.md) before your first change. In short:

- Work in your own git worktree, on a short-lived branch from `origin/main`.
- `node scripts/verify.mjs --changed` must pass. It has a budget of 120 seconds: never raise it, skip a test or add a retry.
- `node scripts/ship.mjs` rebases, raises `VERSION` if the branch has not, verifies, pushes and opens the pull request. Add `--merge` only if you were told to merge.
- Tests check behaviour, never implementation details.

## Definition of done

Every issue that changes software must meet the [definition of done](docs/definition-of-done.md) in order. Update the requirements, then the journeys. For UI work, confirm the Magic Patterns designs, then the HTML mocks, then the design system. Then write the detailed design. Implement with ATDD, starting from a failing Playwright or backend acceptance test.

## Testing rules

- The design system does not follow TDD and has no unit tests. This covers [`docs/design-system`](docs/design-system/README.md) and any component library built from it.
