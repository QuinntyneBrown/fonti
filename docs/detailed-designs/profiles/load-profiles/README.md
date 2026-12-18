# Load and apply topic profiles

## Overview

A profile describes one topic: what it covers, where, for whom, the categories its events go into, where to start searching, and whether sources may be approved automatically. Profiles are JSON files in the `profiles/` folder of the data folder; the repository ships the first one, `gta-pregnancy-early-years`.

- **profile** — JSON file that sets a topic's scope and rules
- **category** — named group of events within a profile; each event takes exactly one
- **scope filter** — rule that keeps or leaves out an item based on the profile's area, life stages and audience

The first profile covers events for people who are pregnant and new parents in the 25 municipalities of the Greater Toronto Area, through the child's third birthday.

## Description

- **`ProfileFiles`** — in `Fonti.Infrastructure`, behind the port `IProfileStore`. It reads `profiles/*.json` each time it is asked, so a change to a file applies at the next load. If the folder has no profile, it installs the ones that Fonti ships, which are embedded in the assembly; it never replaces a file. `SetAutoApproveAsync` replaces only the value of `autoApprove`, so the owner's layout stays (L2-048). `ReadAllAsync` and `ReadAsync` return each file as a `ProfileFile`: the profile, or the problems that stop it, so that one broken file hides no other on the Profiles screen.
- **`ProfileReader`** — checks a file against `docs/schema/profile.schema.json`, which is also embedded, and then for what a schema cannot say: the ID matches the file's name, the time zone exists, category IDs and names are unique, and each seed query names a category. It returns the profile, or every problem with its JSON path.
- **`InvalidProfileException`** — carries the problems of every invalid file. Commands print them and exit with 1 before anything runs.
- **`Profile`** — domain type with the profile's ID, name, description, area, life stages, audience, ordered categories, seed queries, excluded phrases, time zone, automatic approval flag and campaign defaults. `PlanSearches` lists every search it calls for: each municipality in order, and in it each category in order. Campaigns build their plan from it (L2-045).
- **`Topic`** — in `Fonti.Domain`. A source belongs to one or more topics, and a profile's topic has the profile's ID as its slug, which is how `ListProfilesHandler` counts a profile's sources.
- **`Categorizer`** — in `Fonti.Domain`. It assigns the first matching category in the profile's order, or none (L2-039).
- **`ScopeFilter`** — in `Fonti.Domain`. It leaves out items outside the area, the life stages or the audience, with the reasons "Out of scope" and "Outside the area".
- **`AreaResolver`** — in `Fonti.Domain`. It matches a venue to one of the profile's municipalities, or "Online" for online events from organisers in the area (L2-042).
- **`ProfileViews`** — in `Fonti.Application`. It lists every profile file with its number of sources, how many are approved and its newest campaign, reads one profile's page, and turns automatic approval on or off. `ListProfilesHandler` gives `fonti profiles` the same newest campaign.
- **`ProfileEndpoints`** — routes in `Fonti.Api`: `GET /api/profiles` with the profiles folder, `GET /api/profiles/{id}` with the profile or its problems, and `POST /api/profiles/{id}/auto-approve`, which answers 409 with the problems when the file has some. The profile page reads a broken file again every 3 seconds, so a fixed file shows without a reload.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-038` | `L1-015` | A profile shall be a JSON file checked against `profile.schema.json` that sets scope, categories, queries, time zone, approval and campaign defaults. |
| `L2-039` | `L1-015` | Each written event shall take exactly one category of its profile, the first that fits, and events that fit none shall be left out. |
| `L2-040` | `L1-016` | The first profile shall cover pregnancy to the child's third birthday and leave out events for older children, adults without a baby and professionals. |
| `L2-041` | `L1-016` | The first profile shall use 8 ordered categories, with health care limited to scheduled events and each drop-in session written as its own event. |
| `L2-042` | `L1-016` | The first profile shall cover the 25 GTA municipalities, write online events as "Online", and use the `America/Toronto` offset. |
| `L2-043` | `L1-016` | Campaigns for the first profile shall search the listed kinds of organisation, prefer an organisation's own feed, and use event platforms only through official APIs. |

## Diagrams

### System context

The owner edits profile files on disk; Fonti reads them and applies them to discovery, campaigns and jobs.

![C4 system context: load and apply topic profiles](diagrams/c4-context.png)

### Containers

Every container reads profiles through the same store; the data folder holds the files.

![C4 container view: load and apply topic profiles](diagrams/c4-container.png)

### Components

The store validates and loads profiles; jobs use the categorizer, scope filter and area resolver on every item.

![C4 component view: load and apply topic profiles](diagrams/c4-component.png)

### Class structure

The class diagram shows the types the feature introduces and how they relate.

![Class diagram: load and apply topic profiles](diagrams/class-structure.png)

### Behaviour — apply a profile to an item

The sequence traces each step that enforces a requirement to its L2 identifier.

![Sequence diagram: apply a profile to an item](diagrams/sequence-apply.png)
