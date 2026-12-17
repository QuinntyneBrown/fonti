# Browse and act in the web interface

## Overview

The web interface is a small Angular application laid out like Oggio Admin. It has six sections — Dashboard, Sources, Jobs, Campaigns, Profiles and Settings — and shows every change as it happens. The HTML mocks in `docs/mocks` show every screen and state.

- **source drawer** — panel that slides in from the right to show one source, as Oggio Admin's sources do
- **side rail** — left navigation shown from 768 px; below that, a bottom bar holds Dashboard, Sources, Jobs, Campaigns and More

## Description

- **`fonti` application** — `src/frontend/projects/fonti`: `app.config.ts`, `app.routes.ts` and the shell (side rail, phone header, bottom bar). It owns no feature screens.
- **`api` library** — typed services (`SourcesApi`, `JobsApi`, `CampaignsApi`, `ProfilesApi`, `SettingsApi`), DTOs, the CSRF interceptor, and `LiveUpdates`, which reads `/api/stream` and reconnects after a lost connection with the banner "Lost connection to Fonti. Retrying…".
- **`components` library** — the design-system components extracted from `docs/design-system/`.
- **Feature libraries** — `dashboard`, `sources` (list, drawer, approve, reject, retire, schedule, generate adapter), `jobs` (runs, run detail, cancel, run due), `campaigns` (list, detail, coverage grid, start, stop), `profiles` and `settings` (settings and sign-in pages). Each exports a lazy route table.
- **Lists** — 50 rows per page from the API; filters and search run on the server and return within 300 ms (L2-060).
- **Accessibility** — every screen meets WCAG 2.2 AA; state changes are announced through a polite live region; the theme follows the system with a manual switch (L2-059).

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-053` | `L1-018` | The dashboard shall show source states, jobs, campaign progress, today's events and the last 10 runs. |
| `L2-054` | `L1-018` | The Jobs screen shall list, run, cancel and open runs, with log lines, left-out counts, the first 20 events and the JSON download. |
| `L2-055` | `L1-018` | The Sources screen shall list, filter and search sources, open one in a drawer, and approve, reject, retire, record fixtures and generate or test adapters. |
| `L2-056` | `L1-018` | The Campaigns screen shall start, stop and resume campaigns and show progress and a coverage grid. |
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
