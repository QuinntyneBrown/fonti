# Secrets, logs and performance

## Overview

Three cross-cutting concerns apply to every feature. Secrets never land in Fonti's files. Every operation leaves a record and log lines. And Fonti stays fast and light on a laptop with a full catalog.

- **secret** — API key or connection string, held only in environment variables or the user-secrets store
- **run record** — catalog row describing one discovery, job or import

## Description

- **`SecretRef`** — the name of a secret; the only form in which the catalog and `config.json` refer to one (L2-031). It accepts only capitals, digits and underscores, so a pasted key is refused, and the error never repeats the value.
- **`SecretResolver`** — reads a secret at the moment it is needed: from the environment variable of that name, or else from .NET user secrets with the ID `fonti`. It registers the value with the masker.
- **`SecretMasker`** — in `Fonti.Application`. It replaces every registered value with `***`, in each form the value can take: as it is, in a URL and in JSON. Values under 4 characters are not masked, because that would garble ordinary text.
- **`KnownSecrets`** — registers every configured secret before a command runs, so that a secret is masked even when it arrives as an argument.
- **`FixtureScrubber`** — removes `Authorization`, `Cookie`, `Set-Cookie` and API-key headers, and key parameters in any address, from recorded fixtures.
- **`RunRecorder`** — in `Fonti.Application`. Every discovery, job and import runs inside `RecordAsync`, which saves a `Run` as it starts and again as it ends, whether it succeeds, fails or is stopped (L2-036). A failure is kept in the record and not thrown, so that a batch can go on.
- **`RunScope`** — the run that the current work belongs to. It follows the work through every `await`, so `RequestLogHandler` counts each run's requests without being told which run it serves. Log lines carry the run's ID as `RunId`.
- **`IRunStore`** and **`CatalogRunStore`** — save and list run records. The catalog counts run IDs up, so two runs that start together never share one.
- **`FontiLog`** — Serilog with one JSON file a day, `logs/fonti-<yyyyMMdd>.log`, kept for 30 days. The finished line is masked, so no property, exception or scope can be forgotten. With `--verbose`, the requests that `RequestLogHandler` logs are also printed on standard error.
- **Performance** — items stream from adapter to file: `EventSelection` takes them as they are read and holds at most one batch of 20 for the model, and `RunJobHandler` writes each event as it is chosen, so memory does not grow with the source. `LargeSourceTests` runs a 100,000-item feed of 59 MB through the real adapter, selection and writer. It checks that 25 MB of events are already in the file when the source has been read to its end, and that the process grows by less than 500 MB; it grew by 142 MB. Backend tests may not measure time, so the times below were measured by hand (L2-032, L2-060). The web lists ask the catalog for the recent runs of only the sources a page shows.

  Measured on 18 December 2026, with a release build on an Apple laptop, on a catalog of 10,000 sources and 100,000 runs. One source held the 7.4 MB of fingerprints that a 100,000-item job leaves.

  | What | Target | Measured |
  |---|---:|---:|
  | A job of 100,000 items of about 590 bytes, from a local fixture, with recording and testing the fixture | 60 s | 5 s |
  | `fonti sources`, all 10,000 | 1 s | 0.74 s |
  | `fonti sources --state approved` | 1 s | 0.65 s |
  | `fonti topics`, `fonti runs` and `fonti campaign status`, start to end | 1 s | 0.43–0.46 s |
  | `fonti import` of 100,000 events (50 MB) into SQLite, at a peak of 134 MB | 60 s | 5.3 s |
  | Sources and Jobs screens, from a cold load to their first rows | 1 s | 0.36–0.48 s |
  | A search on the Sources screen, from typing to the result shown | 300 ms | 204–222 ms |
  | `GET /api/sources` and `GET /api/jobs` | — | 140–280 ms |

  `fonti import` reads a file one event at a time, in two passes: one checks it and one writes it. `LargeImportTests` imports 100,000 events and checks that memory stays under 500 MB; reading the whole file at once had peaked at 2.6 GB. A source's job memory lives in its own table, which only a job reads, so the lists cost the same however much a source remembers. With ten sources each remembering 100,000 events (75 MB in all), `GET /api/sources` took 218 ms instead of 630 ms, a search 178 ms instead of 470 ms, and `fonti sources` 0.71 s instead of 1.08 s.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-031` | `L1-010` | The catalog shall store only names of secrets, and secret values shall be masked in logs, records and output and removed from fixtures. |
| `L2-032` | `L1-011` | Jobs shall stream 100,000 items in under 60 seconds within 500 MB, and lists, imports and start-up shall meet their stated times. |
| `L2-036` | `L1-013` | Every discovery, job and import shall leave a run record and structured JSON log lines kept for 30 days. |

## Diagrams

### System context

The owner sets secrets in the environment and reads logs on disk.

![C4 system context: secrets, logs and performance](diagrams/c4-context.png)

### Containers

All containers write run records to the catalog and log lines to the data folder through the same masker.

![C4 container view: secrets, logs and performance](diagrams/c4-container.png)

### Components

Secrets resolve at the moment of use and pass through the masker on every way out.

![C4 component view: secrets, logs and performance](diagrams/c4-component.png)

### Class structure

The class diagram shows the types the feature introduces and how they relate.

![Class diagram: secrets, logs and performance](diagrams/class-structure.png)

### Behaviour — use a secret and log the request

The sequence traces each step that enforces a requirement to its L2 identifier.

![Sequence diagram: use a secret and log the request](diagrams/sequence-mask.png)
