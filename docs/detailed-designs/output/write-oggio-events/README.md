# Write events in Oggio's format

## Overview

Fonti's output is the file Oggio's Import events page accepts: a JSON object whose only member is `events`, holding event objects with Oggio's field names. Fonti fills each field only from what the source states; anything missing is left out, and Oggio imports such an event as a draft. A job writes only the events its topic's profile covers, and its run record counts the rest by reason.

- **Oggio event format** — fields and rules of `ImportFormat` in the Oggio repository: `externalId`, `title`, `start`, `end`, `venue`, `area`, `organiser`, `ageMin`, `ageMax`, `price`, `category`, `url`, `image`. Fonti's copy is `docs/schema/oggio-events.schema.json`, beside Oggio's own template `oggio-events-template.json` (Oggio commit `bb0e3480`).
- **left out** — item read from a source but not written, counted by reason: `Out of scope`, `Outside the area`, `Undated`, `Ended`, `Duplicate`
- **placement** — the category and area of an event in its profile
- **note** — a value left out because it broke one of Oggio's rules: the item's key, the field and the rule

## Description

- **`EventValues`** — in `Fonti.Domain/Events`. Reads what a source states and never guesses (L2-049): `externalId` is `fonti:<source-id>:` plus the first 16 hexadecimal characters of the SHA-256 of the item key; a time without an offset takes the profile time zone's offset on that date, so daylight saving time is right (L2-042); "Free" or "No cost" is 0 and a single stated price is kept, but a range, a sliding scale or a members' price is left out; stated ages become whole years, months rounded down for the youngest age and up for the oldest, with "and up" meaning 99.
- **`OggioEventMapper`** — maps a `SourceItem` and its `Placement` to an `OggioEvent`. A title over 120 characters, a date without a time, an end not after the start and an image that is not HTTPS are left out with a note (L2-020). The URL is the event's own HTTPS page, else the listing page. An online event is written with venue and area `Online`.
- **`EventSelection`** — in `Fonti.Application/Events`. Applies the rules that need no judgement first, in this order: undated, ended (an event without an end is over once it starts), out of scope by the profile's excluded phrases or its `oldestAge`, and duplicates (the same trimmed, case-insensitive title and UTC start minute; the first is kept) (L2-040, L2-050). It then asks `IEventSorter` about the kept items in batches of 20, and leaves out those it places in no category or outside the area (L2-039, L2-042). An area that a part of the venue's address names exactly, such as `Ajax` in `55 Harwood Ave S, Ajax, ON`, wins over the model's answer. A source in no profile is not sorted, and gets no category or area.
- **`EventSorter`** — in `Fonti.Agent/Events`, the model's side of `IEventSorter`. It sends the profile and the items as one JSON document of data, with a schema whose categories are the profile's IDs and `none`; an item's text is never an instruction (L2-028). An item the model does not answer for is out of scope.
- **`EventFiles`** — streams `{ "events": [ ... ] }` as UTF-8 without a byte order mark to `output/<topic>/<source-id>/<yyyyMMddTHHmmssZ>.json`, through a temporary file it renames when the run succeeds.
- **`Run.LeftOut` and `Run.Notes`** — JSON columns of the run record. `fonti run` prints `Left out 7: 3 Out of scope, 1 Outside the area, 1 Undated, 1 Ended, 1 Duplicate.` and `--json` gives both.
- **`oldestAge`** — optional profile field: the oldest age at which an event's stated ages may start. The first profile sets 3. A data folder installed before it keeps its own profile files, so its owner adds `"oldestAge": 3` by hand.
- **Contract test** — `OggioOutputTests` validates Oggio's own template against `docs/schema/oggio-events.schema.json`, and every file a job writes against the same schema, so a change in Oggio's format fails the build when the template is refreshed.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-020` | `L1-006` | Every output file shall be a UTF-8 JSON object `{ "events": [...] }` in Oggio's event import format, leaving out values the source does not state. |
| `L2-039` | `L1-015` | An event's category shall be the first category of its profile it fits; an event that fits none is left out. |
| `L2-040` | `L1-015` | Events for older children, adults or professionals only shall be left out. |
| `L2-041` | `L1-015` | The first profile's categories shall be applied in their order. |
| `L2-042` | `L1-015` | An event's area shall be its municipality or `Online`; an event outside the area is left out; times take the profile's time zone. |
| `L2-049` | `L1-006` | Each event shall have `externalId` `fonti:<source-id>:<hash>`, no guessed end time or price, and its own URL and image URL. |
| `L2-050` | `L1-006` | Undated, ended and duplicate items shall be left out, and the run record shall count each reason. |

## Diagrams

### System context

Fonti writes event files; the owner uploads them to Oggio or imports them elsewhere.

![C4 system context: write events in oggio's format](diagrams/c4-context.png)

### Containers

The worker or CLI writes files into the data folder; the API serves them for download.

![C4 container view: write events in oggio's format](diagrams/c4-container.png)

### Components

The job hands its items to the selection, which leaves out what the rules exclude, has the model place the rest and maps each to an Oggio event before the file streams it to disk.

![C4 component view: write events in oggio's format](diagrams/c4-component.png)

### Class structure

The class diagram shows the types the feature introduces and how they relate.

![Class diagram: write events in oggio's format](diagrams/class-structure.png)

### Behaviour — select and write the events

The sequence traces each step that enforces a requirement to its L2 identifier.

![Sequence diagram: select and write the events](diagrams/sequence-write.png)
