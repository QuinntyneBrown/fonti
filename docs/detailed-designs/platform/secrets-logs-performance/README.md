# Secrets, logs and performance

## Overview

Three cross-cutting concerns apply to every feature. Secrets never land in Fonti's files. Every operation leaves a record and log lines. And Fonti stays fast and light on a laptop with a full catalog.

- **secret** — API key or connection string, held only in environment variables or the user-secrets store
- **run record** — catalog row describing one discovery, job or import

## Description

- **`SecretRef`** — the name of an environment variable or user-secrets entry; the only form in which the catalog refers to a secret (L2-031). It accepts only capitals, digits and underscores, so a pasted key is refused, and the error never repeats the value.
- **`SecretMasker`** — Serilog enricher and output filter that replaces every configured secret value with `***` in log lines, error messages, run records and output, including inside URLs and headers.
- **`FixtureScrubber`** — removes `Authorization`, `Cookie`, `Set-Cookie` and API-key headers and query parameters from recorded fixtures.
- **`RunRecorder`** — writes the run record of every discovery, job and import (L2-036).
- **Logging** — Serilog with a JSON file sink at `logs/fonti-<date>.log`, retained 30 days; `--verbose` also prints each request's method, URL, status and duration.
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
