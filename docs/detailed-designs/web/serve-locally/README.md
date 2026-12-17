# Serve the web interface locally

## Overview

`fonti serve` starts Fonti's web interface and its worker on the owner's computer. The interface answers only on the loopback address and only to the browser that opened the one-time sign-in link, so no other computer and no web page can reach it.

- **loopback address** — `127.0.0.1`, `localhost` or `[::1]`, reachable only from the same computer
- **one-time sign-in link** — URL printed by `fonti serve` that the browser exchanges once for a session cookie
- **DNS rebinding** — attack in which a web page reaches a local server through a host name it controls; refused by checking the `Host` header

## Description

- **`ServeCommand`** — `fonti serve [--port] [--no-open]` in `Fonti.Cli`. Refuses non-loopback `--host` values, reports a busy port, starts `Fonti.Api` and `Fonti.Worker` in one process, prints the sign-in link and opens the default browser (L2-051).
- **`SignInEndpoint`** — exchanges the one-time token for an `HttpOnly`, `SameSite=Strict` session cookie; a used or unknown token returns the "already used" page.
- **`HostCheckMiddleware`** — refuses any request whose `Host` is not a loopback name with the server's port, with 403 (L2-052).
- **`SessionMiddleware`** — returns 401 without the session cookie.
- **`CsrfMiddleware`** — requires a valid CSRF token and a same-origin `Origin` on `POST`, `PUT` and `DELETE`.
- **`SecurityHeaders`** — a Content Security Policy that allows scripts, styles and connections only from the same origin, with no inline script.
- **`EventsStream`** — `/api/stream`, a server-sent events endpoint that pushes source, job and campaign changes within 2 seconds (L2-057).
- **`GracefulShutdown`** — on Ctrl+C, stops jobs after their current request and pauses campaigns at a checkpoint within 30 seconds.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-027` | `L1-009` | Fonti shall listen only through `fonti serve` on loopback, write only to its data folder and configured targets, and send the language model only what discovery needs. |
| `L2-051` | `L1-018` | `fonti serve` shall start the interface on `127.0.0.1:4590` with a one-time sign-in link, refuse non-loopback hosts, and stop cleanly. |
| `L2-052` | `L1-010` | The interface shall require its session cookie, check the `Host` header, require CSRF tokens on changes, send a strict CSP and show source text as text. |
| `L2-057` | `L1-018` | Screens shall show changes within 2 seconds without a reload and reconnect after a lost connection. |

## Diagrams

### System context

The owner opens Fonti in a browser on the same computer; nothing else can reach it.

![C4 system context: serve the web interface locally](diagrams/c4-context.png)

### Containers

One process hosts the API, the static Angular files and the worker; the browser talks to it over loopback only.

![C4 container view: serve the web interface locally](diagrams/c4-container.png)

### Components

Every request passes the host check, the session and, for changes, the CSRF check before it reaches an endpoint.

![C4 component view: serve the web interface locally](diagrams/c4-component.png)

### Class structure

The class diagram shows the types the feature introduces and how they relate.

![Class diagram: serve the web interface locally](diagrams/class-structure.png)

### Behaviour — sign in and make a change

The sequence traces each step that enforces a requirement to its L2 identifier.

![Sequence diagram: sign in and make a change](diagrams/sequence-signin.png)
