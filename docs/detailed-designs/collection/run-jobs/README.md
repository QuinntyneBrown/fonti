# Run a job against a source

## Overview

A job runs one source's adapter against the live source and writes the result. Jobs are safe to repeat: when the source allows it, a job fetches only what changed since the last successful run, and a failed or cancelled job leaves no output file and no changed cursor.

- **job** — one run of an adapter against its source; its record is a **run**
- **cursor** — position saved after a successful run, such as the newest item date or a page token
- **conditional request** — request with `If-None-Match` or `If-Modified-Since`, answered with `304` when nothing changed

## Description

- **`RunCommand`** — `fonti run` in `Fonti.Cli`, with `--limit`, `--dry-run` and `--full`.
- **`RunJobHandler`** — in `Fonti.Application`. It asks `RunGate` whether the source may run, creates the `Run`, and calls `JobRunner`.
- **`JobRunner`** — in `Fonti.Application`. It builds the `AdapterContext`, streams items from the adapter through the scope filter and categorizer to `EventFileWriter`, and saves the cursor on success.
- **Retries** — made by the [polite HTTP client](../fetch-politely/README.md) (L2-033). When they all fail, the job fails with the last status and error.
- **`EventFileWriter`** — writes to a temporary file in the output folder and renames it only after success (L2-034).
- **`TempFileSweeper`** — on start-up, deletes temporary files older than 1 hour.
- **`Run`** — entity recording the source, times, result, counts, request count, output path and error. `RunRecorder` saves it; see [secrets, logs and performance](../../platform/secrets-logs-performance/README.md) (L2-036).

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-015` | `L1-005` | `fonti run <source-id>` shall run the adapter, report the output file and event count, and support `--limit` and `--dry-run`. |
| `L2-017` | `L1-005` | Repeating a job with nothing new shall write no file and shall not duplicate imported data. |
| `L2-019` | `L1-005` | Jobs shall send conditional requests, save a cursor only on success, and ignore both with `--full`. |
| `L2-033` | `L1-012` | Transient failures shall be retried 3 times with backoff and jitter, and other 4xx responses shall not be retried. |
| `L2-034` | `L1-012` | Jobs shall write to a temporary file and rename it only on success, and leftover temporary files shall be deleted. |

## Diagrams

### System context

The owner runs a source; Fonti reads it and writes an event file to the data folder.

![C4 system context: run a job against a source](diagrams/c4-context.png)

### Containers

Jobs run in the CLI, in the API for "Run now", or in the worker for schedules and campaigns; each writes its run to the catalog and its file to the data folder.

![C4 container view: run a job against a source](diagrams/c4-container.png)

### Components

The handler checks the gate and hands the job to the runner, which streams items from the adapter to the writer.

![C4 component view: run a job against a source](diagrams/c4-component.png)

### Class structure

The class diagram shows the types the feature introduces and how they relate.

![Class diagram: run a job against a source](diagrams/class-structure.png)

### Behaviour — run a job

The sequence traces each step that enforces a requirement to its L2 identifier.

![Sequence diagram: run a job](diagrams/sequence-run.png)
