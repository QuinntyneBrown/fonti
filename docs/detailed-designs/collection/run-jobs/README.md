# Run a job against a source

## Overview

A job runs one source's adapter against the live source and writes the result. Jobs are safe to repeat: when the source allows it, a job fetches only what changed since the last successful run, and a failed or cancelled job leaves no output file and no changed cursor.

- **job** — one run of an adapter against its source; its record is a **run**
- **cursor** — position saved after a successful run, such as the newest item date or a page token
- **conditional request** — request with `If-None-Match` or `If-Modified-Since`, answered with `304` when nothing changed

## Description

- **`RunCommand`** — `fonti run` in `Fonti.Cli`, with `--limit` and `--dry-run`. It prints the file's path and event count, or the first 3 events of a dry run. `--full` comes with the cursor (#23), and `--topic` and `--due` with batches (#24).
- **`RunJobHandler`** — in `Fonti.Application`. It refuses a limit below 1, asks `RunGate` whether the source may run, and records the job as a `Run` through `RunRecorder`. It reads the source through its adapter with the source's size limit, stops at the limit and marks the run truncated, and commits the file only when the reading succeeds. A job that finds nothing writes no file and ends as `NothingNew`.
- **Retries** — made by the [polite HTTP client](../fetch-politely/README.md) (L2-033). When they all fail, the job fails with the last status and error.
- **`IEventFiles`** and **`EventFiles`** — the port in `Fonti.Application` and its implementation in `Fonti.Infrastructure/Output`. A job's file is `output/<topic>/<source-id>/<yyyyMMddTHHmmssZ>.json`, built only from slugs, so no part can leave the output folder (L2-029). A source in no topic writes to `no-topic`. Events stream to `<name>.json.<random>.tmp` in the same folder, created at the first event; committing flushes it to disk and renames it, and disposing it uncommitted deletes it, so a failed or stopped job leaves nothing (L2-034). Secrets are masked in every event written (L2-031). Until the Oggio mapping (#22), each event is the item as the adapter read it.
- **Sweep** — `EventFiles.Sweep` runs each time `fonti` starts and deletes `.tmp` files in the output folder older than 1 hour, which only a crash leaves.
- **Ctrl+C** — cancels the job's token. The run is recorded as cancelled, the temporary file is deleted, and `fonti` prints "Stopped." and exits with 1.
- **`Run`** — entity recording the source, times, result, counts, request count, output path, whether it was truncated, and error. `RunRecorder` saves it; see [secrets, logs and performance](../../platform/secrets-logs-performance/README.md) (L2-036).

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-015` | `L1-005` | `fonti run <source-id>` shall run the adapter, report the output file and event count, and support `--limit` and `--dry-run`. |
| `L2-017` | `L1-005` | Repeating a job with nothing new shall write no file and shall not duplicate imported data. |
| `L2-019` | `L1-005` | Jobs shall send conditional requests, save a cursor only on success, and ignore both with `--full`. |
| `L2-033` | `L1-012` | Transient failures shall be retried 3 times with backoff and jitter, and other 4xx responses shall not be retried. |
| `L2-029` | `L1-010` | A file's path shall be built from slugs only, so it cannot leave the output folder. |
| `L2-031` | `L1-010` | Secrets shall be masked in output files. |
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
