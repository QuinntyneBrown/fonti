# Import event files

## Overview

Besides uploading a file to Oggio, the owner can import Fonti's files into a database of their own. Imports match events by `externalId`, so importing the same file twice changes nothing.

- **import target** — database that `fonti import` writes to, named in settings
- **upsert** — insert an event that is new, update one whose fields changed, leave the rest unchanged

## Description

- **`TargetCommand`** — `fonti target add <name> --kind sqlite --path <file>`, or `--kind postgres|sqlserver --connection-env <VARIABLE>`, in `Fonti.Cli`. `AddTargetHandler` keeps the target in `FontiSettings.Targets` in `config.json`: its name, kind, and either the full path of the SQLite file or the name of the variable that holds the connection string. The string itself is never stored (L2-022, L2-031).
- **`ImportCommand`** — `fonti import <file-or-folder> --target <name>` in `Fonti.Cli`. It prints inserted, updated and unchanged for each file and in all.
- **`ImportEventsHandler`** — in `Fonti.Application`. It reads every file before it writes anything:
  - A folder means every `.json` file in it and its folders, in the time order of their names (L2-022).
  - The import runs inside `RunRecorder.RecordAsync` as a run of kind `Import`, so it is listed by `fonti runs` and its log lines carry its run ID (L2-036). Its count is the events inserted and updated, and its output path is the file or folder imported. Fonti writes a source's files to `output/<topic>/<source-id>/`, so files from one source give the run that source, and files from one topic give it that topic. An import that writes nothing, because a file has problems or a write failed, is recorded as failed with the same message the command prints. The handler then throws that error again, so the exit code is unchanged.
  - **`IEventFileReader`** (`EventFileReader` in `Fonti.Infrastructure`) checks each file against Oggio's schema, embedded from `docs/schema/oggio-events.schema.json`, and against what the schema cannot say: each event has the `externalId` it is matched by, ends after it starts, and has its ages in order. If any file has problems, nothing is written, the first 10 are printed with their files and JSON paths, and the exit code is 2 (L2-021). It reads a file one event at a time: `EventStream` splits `{"events": [...]}` into its events as the bytes arrive, keeping a buffer as large as one event. Each event is checked as the only event of a file, so the schema names it as it would in the whole file. What surrounds the events is checked as a shell, with the events left out. `CheckAsync` makes the first pass over every file and keeps only the problems. `ReadAsync` makes the second pass and gives the handler each event to write. So an import's memory does not grow with its files: 100,000 events (50 MB) into SQLite peaked at 134 MB and took 5.3 s (L2-032).
  - A server target's connection string is read from its variable, or from .NET user secrets, at the moment of the import, and masked in logs from then on.
  - Each file is then written in one transaction: an event whose `externalId` is new is inserted, one whose fields changed is updated, and the rest are left unchanged. A failure rolls back that file, and says that files before it stay imported (L2-021).
- **`IImportTargets`** — `DatabaseTargets` in `Fonti.Infrastructure` opens the target with `Microsoft.Data.Sqlite`, `Npgsql` or `Microsoft.Data.SqlClient` and begins a transaction. On first use it creates `fonti_events`, keyed by `externalId`, with a column for each field of Oggio's format in Oggio's order. Times are kept as written, with their offsets. Every value is a parameter (L2-030).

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
