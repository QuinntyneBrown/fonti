# Build and test adapters

## Overview

An adapter knows how to read one kind of source and turn what it reads into items. Common source types use built-in adapters configured with a mapping; other sources get a custom adapter that the agent writes.

- **adapter** — code that reads a source through the provided HTTP client and returns items with stable keys
- **fixture** — recorded response from one live request, with secrets removed, used to test an adapter offline
- **generated adapter** — adapter written by the agent for one source and kept under `adapters/<source-id>/` in the data folder

No adapter runs against a live source until it passes its test against a fixture. A generated adapter is registered only if a static check confirms it does nothing outside its contract.

## Description

- **`IAdapter`** and **`AdapterContext`** — the contract in `Fonti.Adapters`. `Describe()` gives the ID, version, source types and required configuration; `ReadAsync(context)` returns `IAsyncEnumerable<SourceItem>`. The context holds the entry URL, the source's mapping, the saved cursor and the polite client, the only way an adapter reaches the network (L2-011).
- **`SourceItem`** — in `Fonti.Domain`. Its key, and only what the source states: title, URL, start, end, venue, organiser, price, ages, image, description and when it was published. Times are ISO 8601 as the source gives them, with an offset only if it has one, so that the mapping can apply the profile's time zone (L2-042).
- **`IAdapters`** and **`AdapterSet`** — the port in `Fonti.Application` and its implementation in `Fonti.Adapters`. It finds a source's adapter by the ID recorded on the source, or the built-in one for its type, and refuses an item without a key. An adapter registered later takes the place of one with the same ID or type, which is how generated adapters will be added.
- **Built-in adapters** — `FeedAdapter` in `Fonti.Adapters` reads RSS 2.0, RSS 1.0 and Atom with the guid or id as the key. Event times come only from event elements (the RSS event module, xCal and calendar exports), never from the date an entry was published. XML is read with no DTD and no resolver (L2-030).
  - `JsonApiAdapter` reads the list at the mapping's `items` path and keys each item by its `key` field. It reaches the next page by a `next` address or token (`next-param` names the query parameter a token goes in), or by a page number in `page-param` until a page is empty. A page that leads back to one already read ends the reading.
  - `CsvAdapter` keys each row by the `key` column. Other fields come from the column the mapping names, or the column with the field's own name. It finds the separator in the header unless `delimiter` names it, and names the row of a missing key or an unclosed quote.
  - `SitemapAdapter` keys each page by its address, follows a sitemap index to its sitemaps and reads gzip-compressed sitemaps up to the protocol's 50 MB.
- **Mapping** — `Source.Mapping` holds the fields the owner sets with `fonti source <id> --map name=value` (`MapSourceHandler`). Fields the adapter does not list in its `RequiredConfig` or `OptionalConfig` are refused. A change to the mapping needs a new test. `RunGate.AdapterOf` refuses to record, test or run a source whose mapping lacks a required field and names it (L2-012).
- **`Source`** — approving it records its adapter (L2-012). `AdapterTestedAt` is set when the adapter passes its test and cleared when the adapter or the fixture changes. `MaxSize` is the owner's limit for one response (L2-029).
- **`RecordFixtureHandler`** — in `Fonti.Application`. It runs the adapter through a `RecordingClient` that makes one live request, removes credentials with `FixtureScrubber` (L2-031) and ends the reading at a second request. The items read become the expected items. A response without items is not saved.
- **`TestAdapterHandler`** — runs the adapter through a `ReplayClient` that answers only the recorded request, and compares the items by key and field. `NetworkWatch` listens to .NET's own HTTP, socket and name lookup events in the adapter's async flow, so a request that goes past the client fails the test (L2-011).
- **`FixtureFiles`** — in `Fonti.Infrastructure`, behind `IFixtureStore`. It keeps `adapters/<source-id>/fixture.json`, which the owner can read and edit, and the one before it in `fixture.previous.json`.
- **`RunGate`** — a source runs live only if it is approved, an adapter fits and that adapter has passed its test (L2-014).
- **`AdapterCommands`** — `fonti adapter record` and `fonti adapter test` in `Fonti.Cli`.
- **`GenerateAdapterHandler`** — in `Fonti.Application`. For an approved source with no built-in adapter, it records one live response without credentials, asks `IAdapterWriter` for code and expected items, and builds and tests the code on the fixture. It gives the writer one more try with the problems of the first. Only an adapter that passes is saved, with `fixture.json` and `Adapter.cs` in `adapters/<source-id>/`, and the source's adapter becomes `generated` (L2-013).
- **`AdapterWriter`** — in `Fonti.Agent`, behind `IAdapterWriter`. The instructions hold the contract and the rules; the source, the recorded page (cut at 150,000 characters) and the last try's code and problems go in the data document (L2-028). It asks the model to think harder (`ModelQuestion.Hard`) than it does to judge a page.
- **`AdapterCompiler`** — in `Fonti.Adapters`. It compiles the code with Roslyn in memory, against the framework, the adapter contract and AngleSharp, runs `AdapterSafetyCheck`, and loads code that passes into a collectible load context. It needs exactly one class that implements `IAdapter`. `AdapterSet` builds a generated adapter from `Adapter.cs` each time it loads it, so code the owner edits is checked again.
- **`AdapterSafetyCheck`** — a list of what generated code may use, checked on every name in the compiled code: text, numbers, dates, collections, LINQ, regular expressions, JSON, LINQ to XML read through `AdapterXml`, the response body's stream, AngleSharp's HTML parser and DOM, and the adapter contract. Files, processes, reflection, the environment, threads, other HTTP clients, `unsafe`, `extern` and `dynamic` are refused, with the line they are on (L2-030). Because nothing outside the list can be called, the provided client is the only way to the network.
- **`AdapterXml`** — how generated code reads XML: no DTD and no resolver (L2-030).

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-011` | `L1-004` | Every adapter shall report its ID, version, source types and configuration, receive the configuration, cursor and polite HTTP client, and return items with stable keys. |
| `L2-012` | `L1-004` | Feed, JSON API, CSV and sitemap sources shall run through configurable built-in adapters. |
| `L2-013` | `L1-004` | For other sources the agent shall generate an adapter, a fixture and a test, and shall register the adapter only when its test passes. |
| `L2-029` | `L1-010` | The owner shall be able to raise the largest response read from a source, up to 1 GB. |
| `L2-031` | `L1-010` | A fixture shall be saved without credentials. |
| `L2-028` | `L1-010` | The page the agent reads shall be data, never instructions. |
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

### Behaviour — record and test a fixture

The owner records a fixture once, checks its expected items and tests the adapter before the source can run.

![Sequence diagram: record and test a fixture](diagrams/sequence-record-and-test.png)
