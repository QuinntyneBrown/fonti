# Fetch politely

## Overview

Every request Fonti makes, from discovery, adapters or fixtures, goes through one HTTP client that applies the rules of responsible collection. No other code may open a network connection to a source.

- **politeness rules** — robots.txt, a minimum delay per host, identification in the user agent, and respect for `Retry-After`
- **crawl delay** — minimum time between requests that a site's robots.txt asks for

## Description

The client is one loop, not a chain of handlers, because a redirect or a retry must pass every check again.

- **`IPoliteHttpClient`** — the port in `Fonti.Application`. `FetchAsync` returns a `FetchResult`, or throws a `FetchException` whose `FetchFailure` says why. Its message never holds a query string, which may carry a key.
- **`FetchRequest`** — the address, the source's own delay, its size limit (50 MB, raisable to 1 GB) and extra headers. It refuses `User-Agent`, `Host` and `Cookie` headers. Headers go to the first host only, so a redirect cannot carry an API key away.
- **`PoliteHttpClient`** — in `Fonti.Infrastructure`. For the address and each of at most 5 redirects, it checks that the address is public, reads the robots rules, waits for the host's turn, sends, and reads the body. It retries timeouts, connection errors, 408, 429 and 5xx responses after 2, 4 and 8 seconds plus up to 1 second of jitter (L2-033).
- **`AddressGuard`** — refuses anything but `http` and `https`, and any host with an address that is not public. `HttpTransport` runs it again as each connection is made, because a name can resolve differently by then.
- **`RobotsPolicy`** and **`RobotsRules`** — read robots.txt as RFC 9309 describes, with `Crawl-delay`. `CatalogRobotsStore` keeps each file in the catalog for 24 hours, so separate runs share it. A 404 or 410 allows everything. Any other failure disallows the host, and Fonti asks again after 10 minutes at the earliest (L2-023).
- **`HostGate`** — lets one request at a time through to each host, and leaves at least 1 second, the owner's delay, the crawl delay or the source's own limit between them, whichever is longest. It holds the host for a `Retry-After` of up to 10 minutes (L2-024). It serves one process; two `fonti` processes do not share it.
- **`HttpTransport`** and **`IdentityHandler`** — the connection: no cookies, no proxy, no automatic redirects. The handler sets `User-Agent: Fonti/<version> (+<contact>)` and refuses to send anything until a contact is set in `config.json` (L2-061). It replaces any user agent a caller sets.
- **`BodyReader`** — reads the whole body within the size limit, counted after decompression, and within 30 seconds between pieces. It moves to a temporary file after 4 MB (L2-029).
- **`ChallengeDetector`** — recognises sign-in pages, paywalls and bot checks, and fails the request without trying another way (L2-026). A login box or a CAPTCHA in the corner of an ordinary page does not count.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-023` | `L1-008` | The HTTP client shall honour robots.txt, its crawl delay and its cache rules, and treat an unreachable robots.txt as disallowing. |
| `L2-024` | `L1-008` | Every request shall carry `Fonti/<version> (+<contact>)`, wait at least 1 second per host, and honour `Retry-After`. |
| `L2-026` | `L1-008` | Fonti shall not get around sign-ins, paywalls or bot checks, rotate user agents, use hiding proxies or reuse browser cookies. |
| `L2-033` | `L1-012` | Timeouts, connection errors and 5xx responses shall be retried 3 times after 2, 4 and 8 seconds; other 4xx responses shall not. |
| `L2-029` | `L1-010` | Responses shall be limited to 50 MB, 30 seconds and 5 checked redirects, and file paths shall use slugs only. |

## Diagrams

### System context

Fonti reads public sources and their robots.txt files with one identified, rate-limited client.

![C4 system context: fetch politely](diagrams/c4-context.png)

### Containers

The CLI, the API and the worker all use the same client; robots.txt verdicts are cached in the catalog.

![C4 container view: fetch politely](diagrams/c4-container.png)

### Components

Each check can refuse a request before it leaves the computer.

![C4 component view: fetch politely](diagrams/c4-component.png)

### Class structure

The class diagram shows the types the feature introduces and how they relate.

![Class diagram: fetch politely](diagrams/class-structure.png)

### Behaviour — fetch one page

The sequence traces each step that enforces a requirement to its L2 identifier.

![Sequence diagram: fetch one page](diagrams/sequence-fetch.png)
