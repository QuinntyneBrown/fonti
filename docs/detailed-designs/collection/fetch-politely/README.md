# Fetch politely

## Overview

Every request Fonti makes, from discovery, adapters or fixtures, goes through one HTTP client that applies the rules of responsible collection. No other code may open a network connection to a source.

- **politeness rules** — robots.txt, a minimum delay per host, identification in the user agent, and respect for `Retry-After`
- **crawl delay** — minimum time between requests that a site's robots.txt asks for

## Description

- **`PoliteHttpClient`** — in `Fonti.Infrastructure`. A `HttpClient` built from a chain of delegating handlers, in this order: `AddressGuardHandler`, `RobotsHandler`, `HostDelayHandler`, `IdentityHandler`, `LimitsHandler`, `ChallengeDetector`.
- **`RobotsHandler`** — fetches and caches robots.txt for 24 hours per host; refuses disallowed paths; treats a 5xx or timeout as fully disallowed and a 404 as allowing everything (L2-023).
- **`HostDelayHandler`** — waits at least 1 second, the crawl delay, or the source's recorded limit, whichever is longest, between requests to one host; honours `Retry-After` up to 10 minutes (L2-024).
- **`IdentityHandler`** — sets `User-Agent: Fonti/<version> (+<contact>)` and refuses to send anything until a contact is set in `config.json` (L2-061). It replaces any user agent a caller sets.
- **`LimitsHandler`** — 30-second timeouts, a 50 MB body limit (raisable per source to 1 GB), and at most 5 redirects, each checked again (L2-029).
- **`ChallengeDetector`** — recognises sign-in pages, paywalls and bot checks and fails the request without trying another way (L2-026).

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-023` | `L1-008` | The HTTP client shall honour robots.txt, its crawl delay and its cache rules, and treat an unreachable robots.txt as disallowing. |
| `L2-024` | `L1-008` | Every request shall carry `Fonti/<version> (+<contact>)`, wait at least 1 second per host, and honour `Retry-After`. |
| `L2-026` | `L1-008` | Fonti shall not get around sign-ins, paywalls or bot checks, rotate user agents, use hiding proxies or reuse browser cookies. |
| `L2-029` | `L1-010` | Responses shall be limited to 50 MB, 30 seconds and 5 checked redirects, and file paths shall use slugs only. |

## Diagrams

### System context

Fonti reads public sources and their robots.txt files with one identified, rate-limited client.

![C4 system context: fetch politely](diagrams/c4-context.png)

### Containers

The CLI, the API and the worker all use the same client; robots.txt verdicts are cached in the catalog.

![C4 container view: fetch politely](diagrams/c4-container.png)

### Components

Each handler in the chain can refuse a request before it leaves the computer.

![C4 component view: fetch politely](diagrams/c4-component.png)

### Class structure

The class diagram shows the types the feature introduces and how they relate.

![Class diagram: fetch politely](diagrams/class-structure.png)

### Behaviour — fetch one page

The sequence traces each step that enforces a requirement to its L2 identifier.

![Sequence diagram: fetch one page](diagrams/sequence-fetch.png)
