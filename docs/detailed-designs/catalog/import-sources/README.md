# Import a list of sources

## Overview

The owner can add sources that were found somewhere else, without running discovery. The first such list is Oggio's `sources.json`, which names every place Oggio collects events from.

- **source list** — a JSON file whose `Sources` list holds entries with a `Url`, in the shape of Oggio's `sources.json`
- **skipped entry** — an entry with no absolute `http` or `https` `Url`, which is counted but not saved

An import makes no request to any source. Each imported source arrives as `Proposed`, with no sample and no robots.txt verdict, so the owner reviews it as any other candidate before it can run (L2-009).

## Description

- **`SourcesCommand`** — `fonti sources import <file> --topic <topic>` in `Fonti.Cli`, a subcommand of `fonti sources`. It prints the counts, or `added`, `alreadyKnown` and `skipped` with `--json`. A refusal is printed and exits with 2.
- **`ImportSourcesHandler`** — application handler in `Fonti.Application.Sources`. It checks the topic as discovery does (L2-001), reads the whole file before saving anything, and saves each entry through `ISourceStore.SaveAsync`, which finds duplicates by canonical address and links a known source to the topic instead (L2-007, L2-006).
- **`SourceList`** — reads the file into entries. Its name is the first key of `Venues`, or else the URL's host. Its terms URL is `Terms` unless that names a robots.txt file, because robots.txt is not a terms of use. A file that is missing, is not JSON or has no `Sources` list is refused as a whole.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-006` | `L1-002` | A source already in the catalog shall be linked to a second topic, not added again. |
| `L2-007` | `L1-002` | Two entries that reach the same data shall be one source. |
| `L2-062` | `L1-002` | The owner shall be able to import a list of sources, such as Oggio's, into a topic as `Proposed` sources. |

## Diagrams

The containers are those of [Discover sources for a topic](../discover-sources/README.md): the CLI and the catalog.

### Class structure

The class diagram shows the types the feature introduces and how they relate.

![Class diagram: import a list of sources](diagrams/class-structure.png)

### Behaviour — import a list

The sequence traces each step that enforces a requirement to its L2 identifier.

![Sequence diagram: import a list of sources](diagrams/sequence-import.png)
