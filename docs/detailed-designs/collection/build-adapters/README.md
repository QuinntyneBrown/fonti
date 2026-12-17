# Build and test adapters

## Overview

An adapter knows how to read one kind of source and turn what it reads into items. Common source types use built-in adapters configured with a mapping; other sources get a custom adapter that the agent writes.

- **adapter** — code that reads a source through the provided HTTP client and returns items with stable keys
- **fixture** — recorded response from one live request, with secrets removed, used to test an adapter offline
- **generated adapter** — adapter written by the agent for one source and kept under `adapters/<source-id>/` in the data folder

No adapter runs against a live source until it passes its test against a fixture. A generated adapter is registered only if a static check confirms it does nothing outside its contract.

## Description

- **`IAdapter`** — contract in `Fonti.Adapters`. It exposes `Describe()` and `ReadAsync(context)`, which returns `IAsyncEnumerable<SourceItem>`.
- **`AdapterContext`** — the source's configuration, saved cursor and the `PoliteHttpClient`; the only way an adapter reaches the network (L2-011).
- **Built-in adapters** — `FeedAdapter` (RSS and Atom), `JsonApiAdapter`, `CsvAdapter` and `SitemapAdapter` in `Fonti.Adapters`.
- **`AdapterRegistry`** — in `Fonti.Infrastructure`. It assigns built-in adapters on approval and loads generated adapters from the data folder.
- **`AdapterGenerator`** — in `Fonti.Agent`. It records a fixture, asks the model for adapter code and a test, compiles both, and runs the static check and the test.
- **`AdapterSafetyCheck`** — Roslyn analysis in `Fonti.Infrastructure`. It refuses code that starts processes, writes files outside its folder, or makes requests except through the context's client (L2-030).
- **`FixtureRecorder`** — records one live response, strips `Authorization`, cookies and API keys (L2-031), and keeps the previous fixture as a backup.
- **`AdapterTester`** — runs an adapter against its fixture with the network blocked and compares the items with the expected items.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-011` | `L1-004` | Every adapter shall report its ID, version, source types and configuration, receive the configuration, cursor and polite HTTP client, and return items with stable keys. |
| `L2-012` | `L1-004` | Feed, JSON API, CSV and sitemap sources shall run through configurable built-in adapters. |
| `L2-013` | `L1-004` | For other sources the agent shall generate an adapter, a fixture and a test, and shall register the adapter only when its test passes. |
| `L2-014` | `L1-004` | Every adapter shall be testable against a recorded fixture without the network, and an adapter without a fixture shall not run live. |
| `L2-030` | `L1-010` | Generated adapters shall pass a static check, XML shall be parsed without external entities, and database values shall be parameters. |

## Diagrams

### System context

The owner asks Fonti for an adapter; Fonti samples the source once and asks the language model to write the code.

![C4 system context: build and test adapters](diagrams/c4-context.png)

### Containers

Generation runs in the API (from the source drawer), the CLI, or the worker during campaigns; adapters and fixtures live in the data folder.

![C4 container view: build and test adapters](diagrams/c4-container.png)

### Components

The generator chains the recorder, the model, the compiler, the safety check and the tester; only a passing adapter reaches the registry.

![C4 component view: build and test adapters](diagrams/c4-component.png)

### Class structure

The class diagram shows the types the feature introduces and how they relate.

![Class diagram: build and test adapters](diagrams/class-structure.png)

### Behaviour — generate an adapter

The sequence traces each step that enforces a requirement to its L2 identifier.

![Sequence diagram: generate an adapter](diagrams/sequence-generate.png)
