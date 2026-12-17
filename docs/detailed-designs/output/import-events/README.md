# Import event files

## Overview

Besides uploading a file to Oggio, the owner can import Fonti's files into a database of their own. Imports match events by `externalId`, so importing the same file twice changes nothing.

- **import target** — database that `fonti import` writes to, named in settings
- **upsert** — insert an event that is new, update one whose fields changed, leave the rest unchanged

## Description

- **`ImportCommand`** — `fonti import <file-or-folder> --target <name>` in `Fonti.Cli`.
- **`ImportEventsHandler`** — in `Fonti.Application`. Validates the whole file against the Oggio schema before writing; prints the first 10 problems with their JSON paths and writes nothing when the file is invalid (L2-021).
- **`IImportTarget`** — port with `SqliteTarget`, `PostgresTarget` and `SqlServerTarget` in `Fonti.Infrastructure`. Each creates a `fonti_events` table keyed by `externalId` with a column per Oggio field.
- **`ImportTransaction`** — wraps one file in one database transaction so that a failure leaves nothing from that file (L2-021).
- **`TargetSettings`** — name, kind, and either a SQLite path or the name of the environment variable that holds the connection string (L2-022).

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-021` | `L1-007` | `fonti import` shall upsert events by `externalId`, reject invalid files with no writes, and leave nothing from a failed file. |
| `L2-022` | `L1-007` | Import targets shall be SQLite, PostgreSQL or SQL Server, with connection strings read from environment variables. |

## Diagrams

### System context

The owner imports event files into a database they choose.

![C4 system context: import event files](diagrams/c4-context.png)

### Containers

The CLI reads files from the data folder and writes to the target; the target is outside Fonti.

![C4 container view: import event files](diagrams/c4-container.png)

### Components

The handler validates, opens a transaction on the target and upserts each event.

![C4 component view: import event files](diagrams/c4-component.png)

### Class structure

The class diagram shows the types the feature introduces and how they relate.

![Class diagram: import event files](diagrams/class-structure.png)

### Behaviour — import a file

The sequence traces each step that enforces a requirement to its L2 identifier.

![Sequence diagram: import a file](diagrams/sequence-import.png)
