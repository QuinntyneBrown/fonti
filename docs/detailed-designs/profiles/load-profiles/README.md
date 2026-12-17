# Load and apply topic profiles

## Overview

A profile describes one topic: what it covers, where, for whom, the categories its events go into, where to start searching, and whether sources may be approved automatically. Profiles are JSON files in the `profiles/` folder of the data folder; the repository ships the first one, `gta-pregnancy-early-years`.

- **profile** — JSON file that sets a topic's scope and rules
- **category** — named group of events within a profile; each event takes exactly one
- **scope filter** — rule that keeps or leaves out an item based on the profile's area, life stages and audience

The first profile covers events for people who are pregnant and new parents in the 25 municipalities of the Greater Toronto Area, through the child's third birthday.

## Description

- **`ProfileStore`** — in `Fonti.Infrastructure`. It reads `profiles/*.json`, validates each file against `docs/schema/profile.schema.json`, and reloads a file when it changes.
- **`Profile`** — domain type with the profile's ID, name, area, life stages, audience, ordered categories, seed queries, exclusions, time zone, automatic approval flag and campaign defaults.
- **`Categorizer`** — in `Fonti.Domain`. It assigns the first matching category in the profile's order, or none (L2-039).
- **`ScopeFilter`** — in `Fonti.Domain`. It leaves out items outside the area, the life stages or the audience, with the reasons "Out of scope" and "Outside the area".
- **`AreaResolver`** — in `Fonti.Domain`. It matches a venue to one of the profile's municipalities, or "Online" for online events from organisers in the area (L2-042).
- **`ProfilesEndpoints`** — routes in `Fonti.Api` for the Profiles screens and the automatic approval switch.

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
