# Run a job against a source

## Overview

A job runs one source's adapter against the live source and writes the result. Jobs are safe to repeat: when the source allows it, a job fetches only what changed since the last successful run, and a failed or cancelled job leaves no output file and no changed cursor.

- **job** — one run of an adapter against its source; its record is a **run**
- **cursor** — position saved after a successful run, such as the newest item date or a page token
- **conditional request** — request with `If-None-Match` or `If-Modified-Since`, answered with `304` when nothing changed
- **page version** — the `ETag` and `Last-Modified` an address answered with, which the next conditional request names
- **fingerprint** — the first 16 hexadecimal characters of the SHA-256 of an event's JSON, the same for the same values

## Description

- **`RunCommand`** — `fonti run` in `Fonti.Cli`, with `--limit`, `--dry-run` and `--full`. It prints the file's path and event count, the first 3 events of a dry run, or "Nothing is new since the last run, so no file was written." `--topic` and `--due` come with batches (#24).
- **`RunJobHandler`** — in `Fonti.Application`. It refuses a limit below 1, asks `RunGate` whether the source may run, and records the job as a `Run` through `RunRecorder`. It reads the source through its adapter with the source's size limit, stops at the limit and marks the run truncated, and commits the file only when the reading succeeds. Items stream from the adapter through `EventSelection`, which holds at most one batch of 20 for the model, and each new or changed event goes to the temporary file as soon as it is chosen. So the job holds only what it must keep for the next run, each event's fingerprint, and its memory does not grow with the source (L2-032). The file is created with the first event to write. A job that finds nothing new writes no file and ends as `NothingNew`, a success with zero events (L2-017).
- **`ConditionalClient`** — wraps the source's client for one job. To each address with a saved page version it adds `If-None-Match` or `If-Modified-Since`, and it keeps the version each address answers with. A `304` gives the adapter an empty answer, so the job ends with zero items (L2-019).
- **`AdapterProgress`** — carries the source's saved cursor into the adapter as `AdapterContext.Cursor`. An adapter that can ask its source for what came after a point sets `AdapterContext.NextCursor`; the adapter set copies it out only once the adapter has read every item. The built-in adapters keep no cursor and read the whole source, which conditional requests and fingerprints keep cheap.
- **Only what changed** — after selection, the handler fingerprints each event and writes only those whose fingerprint differs from the source's saved one. The rest count as `Unchanged` among the run's left-out reasons. When nothing is left, no file is written.
- **`SourceMemory`** — the cursor, page versions and fingerprints that a source's last successful run left for its next. It lives apart from `Source`, in the catalog's `SourceMemories` table, because only a job reads it and it grows with the source: 100,000 events leave 7.4 MB of fingerprints. `ISourceStore.MemoryAsync` reads it when a job starts, and lists of sources never load it (L2-060). Only a job that succeeded, and is not a dry run, saves it with `RememberAsync`, after committing its file. A failed or cancelled job saves nothing, so the next run asks for the same items again (L2-019). A run stopped by `--limit` keeps the old cursor and page versions and adds its fingerprints, so the next run reads what it did not. After a `304` the saved versions and fingerprints are kept.
- **`--full`** — sends no conditional headers, gives the adapter no cursor and writes every event, then saves what it found as usual.
- **Retries** — made by the [polite HTTP client](../fetch-politely/README.md) (L2-033). When they all fail, the job fails with the last status and error.
- **`IEventFiles`** and **`EventFiles`** — the port in `Fonti.Application` and its implementation in `Fonti.Infrastructure/Output`. A job's file is `output/<topic>/<source-id>/<yyyyMMddTHHmmssZ>.json`, built only from slugs, so no part can leave the output folder (L2-029). A source in no topic writes to `no-topic`. Events stream to `<name>.json.<random>.tmp` in the same folder, created at the first event, and reach it 64 KB at a time, because a write for each event was most of the time a large job took; committing flushes it to disk and renames it, and disposing it uncommitted deletes it, so a failed or stopped job leaves nothing (L2-034). Secrets are masked in every event written (L2-031). Each event is in Oggio's format; see [write events in Oggio's format](../../output/write-oggio-events/README.md).
- **Sweep** — `EventFiles.Sweep` runs each time `fonti` starts and deletes `.tmp` files in the output folder older than 1 hour, which only a crash leaves.
- **Ctrl+C** — cancels the job's token. The run is recorded as cancelled, the temporary file is deleted, and `fonti` prints "Stopped." and exits with 1.
- **`Run`** — entity recording the source, times, result, counts, left-out reasons, request count, output path, whether it was truncated, and error. `RunRecorder` saves it; see [secrets, logs and performance](../../platform/secrets-logs-performance/README.md) (L2-036).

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

The handler checks the gate, reads the source through the conditional client and adapter, writes only new or changed events, and saves what the next run needs.

![C4 component view: run a job against a source](diagrams/c4-component.png)

### Class structure

The class diagram shows the types the feature introduces and how they relate.

![Class diagram: run a job against a source](diagrams/class-structure.png)

### Behaviour — run a job

The sequence traces each step that enforces a requirement to its L2 identifier.

![Sequence diagram: run a job](diagrams/sequence-run.png)
