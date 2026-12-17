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
- **Performance** — items stream from adapter to file without buffering, keeping memory under 500 MB for 100,000 items; lists use indexed, paged queries; the CLI starts work within 1 second when it makes no network request (L2-032).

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
