# Write events in Oggio's format

## Overview

Fonti's output is the file Oggio's Import events page accepts: a JSON object whose only member is `events`, holding event objects with Oggio's field names. Fonti fills each field only from what the source states; anything missing is left out, and Oggio imports such an event as a draft.

- **Oggio event format** — fields and rules of `ImportFormat` in the Oggio repository: `externalId`, `title`, `start`, `end`, `venue`, `area`, `organiser`, `ageMin`, `ageMax`, `price`, `category`, `url`, `image`
- **left out** — item read from a source but not written, counted by reason: undated, ended, out of scope, outside the area, duplicate

## Description

- **`OggioEventMapper`** — in `Fonti.Domain`. Maps a `SourceItem` to an `OggioEvent`: `externalId` is `fonti:<source-id>:` plus the first 16 hexadecimal characters of the SHA-256 of the item key; times take the `America/Toronto` offset when the source gives none; a free event has price 0; ranges and missing values are left out (L2-049).
- **`OggioEventRules`** — checks each value against Oggio's rules (title up to 120 characters, end after start, ages 0 to 18 and up to 99, HTTPS URLs) and drops a breaking field with a note in the run record (L2-020).
- **`ItemSelector`** — leaves out undated and ended items and keeps only the first of 2 items with the same trimmed, case-insensitive title and UTC start minute (L2-050).
- **`EventFileWriter`** — streams `{ "events": [ ... ] }` as UTF-8 without a byte order mark to `output/<topic>/<source-id>/<yyyyMMddTHHmmssZ>.json`.
- **`OggioContractTest`** — test in `Fonti.Domain.Tests` that validates Oggio's own template against `docs/schema/oggio-events.schema.json`, so a change in Oggio's format fails the build.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-020` | `L1-006` | Every output file shall be a UTF-8 JSON object `{ "events": [...] }` in Oggio's event import format, leaving out values the source does not state. |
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

The runner passes each item through the selector, mapper and rules before the writer streams it to disk.

![C4 component view: write events in oggio's format](diagrams/c4-component.png)

### Class structure

The class diagram shows the types the feature introduces and how they relate.

![Class diagram: write events in oggio's format](diagrams/class-structure.png)

### Behaviour — write one event

The sequence traces each step that enforces a requirement to its L2 identifier.

![Sequence diagram: write one event](diagrams/sequence-write.png)
