# Discover sources for a topic

## Overview

Discovery is the first step of every source's life in Fonti. Given a topic or a profile, the discovery agent searches the web, evaluates each page it finds, and saves the promising ones as candidates in the catalog.

- **candidate** — source saved by discovery in the `Proposed` state, not yet allowed to run
- **topic** — subject that sources are collected for, identified by a slug such as `gta-pregnancy-early-years`
- **sample** — up to 5 items read from one live request to a candidate

The agent proposes only sources that it has reached, and it never signs in. Everything it reads from the web is data: no instruction inside a page changes what the agent does. A run is bounded by a request count and a time limit so that it cannot run away.

## Description

- **`DiscoverCommand`** — `fonti discover` in `Fonti.Cli`. It validates the topic (1 to 200 characters) and the limits, then sends `DiscoverSources`.
- **`DiscoverSourcesHandler`** — application handler in `Fonti.Application`. It creates the run record, calls the agent, and saves candidates through `ISourceStore`.
- **`DiscoveryAgent`** — in `Fonti.Agent`. It builds search queries, reads search results, asks the language model to judge each page, and returns `CandidateFinding` objects. Page text is passed to the model as quoted data inside a fixed instruction frame.
- **`UrlNormalizer`** — in `Fonti.Domain`. It produces the canonical form of an entry URL used to find duplicates (L2-007).
- **`AddressGuard`** — in `Fonti.Infrastructure`. It refuses any URL whose scheme is not `http` or `https` or whose host resolves to a loopback, private, link-local or multicast address.
- **`Source`** — domain entity holding the candidate's details, state and topics. The catalog counts its IDs up (`src_0001`), so two runs that find sources at the same time never share one.
- **`Topic`** — domain entity with a slug for its ID. `Topic.Named` makes the slug from the name.
- **`ISourceStore`** and **`CatalogSourceStore`** — save and list sources and topics. A unique index on the canonical URL keeps duplicates out. `SaveAsync` links the source that is already there to the new topic, also when another run adds it first.
- **`SourcesCommand`**, **`SourceCommand`** and **`TopicsCommand`** — `fonti sources`, `fonti source` and `fonti topics` in `Fonti.Cli` (L2-006, L2-008).
- **`DiscoveryBudget`** — counts requests and elapsed time against the run's limits.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-001` | `L1-001` | `fonti discover "<topic>"` shall search for sources on the topic and save each one found as a `Proposed` candidate linked to the topic. |
| `L2-002` | `L1-001` | Each candidate shall record its name, entry URL, type, description, access, terms URL, robots.txt verdict, reason for inclusion, rate limit if documented, and a sample of up to 5 items with its time. |
| `L2-003` | `L1-001` | The agent shall propose only sources that it has reached; it shall reject sources that need a sign-in and shall not try to sign in. |
| `L2-004` | `L1-001` | A discovery run shall stop at 200 requests or 15 minutes by default, keep the candidates found so far, and stop on a language model error. |
| `L2-006` | `L1-002` | Sources shall be organized by topic, with a slug ID per topic and one source linked to several topics. |
| `L2-007` | `L1-002` | URLs that differ only by case, `www.`, trailing slash, fragment, query order or tracking parameters shall be treated as the same source. |
| `L2-008` | `L1-002` | `fonti sources` shall list and filter sources, and `fonti source` shall show one with its sample and last 10 runs. |
| `L2-028` | `L1-010` | Instructions in fetched content shall never direct the agent, proposed URLs shall be public `http` or `https`, and fetched code shall never run. |

## Diagrams

### System context

The owner starts discovery; Fonti searches the web, reads candidate sites and asks the language model to judge them.

![C4 system context: discover sources for a topic](diagrams/c4-context.png)

### Containers

Discovery runs from the CLI or, inside a campaign, from the worker; both write candidates to the catalog.

![C4 container view: discover sources for a topic](diagrams/c4-container.png)

### Components

The handler drives the agent; the agent uses the search client, the polite HTTP client and the model client, and the guard checks every URL first.

![C4 component view: discover sources for a topic](diagrams/c4-component.png)

### Class structure

The class diagram shows the types the feature introduces and how they relate.

![Class diagram: discover sources for a topic](diagrams/class-structure.png)

### Behaviour — discover sources for a topic

The sequence traces each step that enforces a requirement to its L2 identifier.

![Sequence diagram: discover sources for a topic](diagrams/sequence-discover.png)
