# Serve the web interface locally

## Overview

`fonti serve` starts Fonti's web interface and its worker on the owner's computer. The interface answers only on the loopback address and only to the browser that opened the one-time sign-in link, so no other computer and no web page can reach it.

- **loopback address** — `127.0.0.1`, `localhost` or `[::1]`, reachable only from the same computer
- **one-time sign-in link** — URL printed by `fonti serve` that the browser exchanges once for a session cookie
- **DNS rebinding** — attack in which a web page reaches a local server through a host name it controls; refused by checking the `Host` header

## Description

- **`ServeCommand`** — `fonti serve [--port 4590] [--host 127.0.0.1] [--no-open] [--name <name>] [--https <port>] [--link-file <file>]` in `Fonti.Cli` (L2-051, L2-085, L2-086):
  - It refuses a `--host` that is not a loopback address with exit code 2, and a port outside 1 to 65535.
  - It builds the web host from the same services as every other command, adds the worker's, and starts it. A busy port ends it with "Port n is in use." and exit code 1.
  - It prints the address and the one-time link, and opens the link in the default browser unless `--no-open` is given.
  - On Ctrl+C it stops the host, which gives jobs and campaigns 30 seconds to reach a checkpoint, and exits with 0.
  - `--name www.fonti.com` is a name the hosts file points at this computer, with a port after it when that port is forwarded to Fonti's. A name that is not a host name with a dot is refused with exit code 2. `WebOptions` then gives the name as the address, so the link and the rail show it, and `Listens` is `http://localhost:<port>`, which Kestrel binds on `127.0.0.1` and `::1`: the name has both in the hosts file.
  - `--https 443`, with `--name`, answers to the name with HTTPS on that port, or `--https 4591:443` on 4591 when 443 is forwarded to it (L2-086). `NameCertificate.Ensure` gives the certificate, `Listens` gains `https://localhost:<port>`, and the address and the link become `https://<name>`. Kestrel is given the certificate as its default for HTTPS.
  - `--link-file` is for a Fonti with no terminal, which [the install](../../platform/install-locally/README.md) starts. Before the host starts, `WebSession.Renew` is given a function that writes the link to the file, through a new file moved into place, readable by the owner only. The file is deleted when the host stops or cannot start.
- **`FontiWeb`** — builds the ASP.NET Core host in `Fonti.Api`, a library. It listens on the chosen loopback address only (L2-027) and runs the middleware in this order: `SecurityHeaders`, `HostCheck`, `ServerErrors`, `RequestGuard`, then the endpoints and the pages.
- **`NameCertificate`** — the certificate for the name, in `certificates` in the data folder: `<name>.pfx` with the key and `<name>.crt` without it, both readable by the owner only. It is signed by itself, is not a certificate authority, names the one host, is for server authentication, and lasts 820 days, under the 825 that Apple allows. The one in the folder is used again unless it is for another name, has less than 30 days left or cannot be read; then a new one is made. Trusting it is [the install](../../platform/install-locally/README.md)'s work, not Fonti's.
- **`WebSession`** — the one-time token and the sessions. They are in memory, so a restart of `fonti serve` needs its new link, unless the sessions are kept:
  - The token is 32 random bytes; it works once, and a wrong token does not use it up.
  - After `Renew`, a token that is used is replaced by a new one, which is handed to the function before the sign-in is answered (L2-085). Without it the token is not replaced.
  - Each session has its own CSRF token. Comparisons take constant time.
  - It holds only the SHA-256 hash of each session and of its CSRF token, and compares hashes. After `Keep(file)` it reads the sessions from the file and writes them back, through a new file moved into place and readable by the owner only, each time one starts or ends (L2-085). With `--link-file`, `ServeCommand` keeps them in `sessions` in the data folder, so the restart that each deploy makes signs no browser out. The file stays when Fonti stops.
- **`SessionEndpoints`** — `POST /api/session` exchanges the token for an `HttpOnly`, `SameSite=Strict` session cookie, `Secure` over HTTPS, and a `fonti-xsrf` cookie that the page's script reads. A used or unknown token gets 410, "This link was already used". `GET` gives the address and version for the rail, and `DELETE` signs out.
- **`HostCheck`** — refuses with 403 any request whose `Host` is not `127.0.0.1`, `localhost` or `[::1]` with the server's port, nor the name from `--name` with its port (L2-052, L2-085). A `Host` without a port counts as port 80, or 443 over HTTPS. With `--https` the name is answered over HTTPS only, the name over HTTP gets a 307 to the HTTPS address, not a permanent redirect that a browser would keep after Fonti is removed, and the loopback names are answered over HTTP only (L2-086):
  - Pages get a self-contained "Fonti only answers on this computer" page. Its one style element is allowed by its hash, and it has no script.
  - The API gets a JSON problem.
- **`RequestGuard`** — the API needs the session cookie, or answers 401. A change must be a `POST`, `PUT` or `DELETE` from this origin (`Origin` equals the request's scheme and `Host`), with the session's token in `X-Fonti-Xsrf`; otherwise 403. The sign-in exchange has no session yet, so its one-time token stands in for the CSRF token. The built pages hold no data, so a browser that is not signed in can load the sign-in page.
- **`SecurityHeaders`** — a Content Security Policy on every response: `script-src 'self'`, `connect-src 'self'`, `style-src 'self'` with a nonce, and no inline script. `index.html` carries `ngCspNonce`, which Angular puts on the style elements it adds for components. The build does not inline critical CSS, because that adds an inline `onload` handler.
- **`ServerErrors`** — a fault becomes a 500 with a reference such as `F-500-7c2e` and the day's log file. The exception goes only to the log.
- **`AppPages`** — serves the build from `wwwroot` beside the `fonti` command. A path without an extension gets `index.html` with the page's nonce; nothing outside the build is served.
- **`Scheduler`** and **`CampaignWorker`** in `Fonti.Worker` — hosted by `fonti serve`:
  - The scheduler runs due sources every minute (L2-018).
  - The campaign worker looks when it starts and every 30 seconds for a running campaign that nothing has checked in for two minutes, and carries on with it from its checkpoint (L2-044). A campaign that a terminal is running is left alone.
  - When `fonti serve` stops, a campaign pauses at its checkpoint, still running, rather than stopping. The next `fonti serve` therefore carries on with it.
- **Web interface** (Angular):
  - `SessionService` and `provideFontiApi` in `@fonti/api`. Angular's XSRF support sends `X-Fonti-Xsrf`. An interceptor sends a 401 to the sign-in page, and reports a 500 while a page loads.
  - `SignInPage` in `@fonti/settings`, with four states: signing in, used, missing link and no answer.
  - The shell in the application uses `fn-app-shell` from `@fonti/components`: the rail from 768 px, the header and bottom bar below. It routes the navigation's plain links without loading the application again, keeps the appearance chosen, and shows the not-found and server-error pages.
- **Live changes** — the SignalR hub `/api/hub` pushes changes within 2 seconds (L2-057, L2-091). `RequestGuard` lets a page connect only with the session cookie and an `Origin` of this server, because a WebSocket is not bound by the browser's same-origin rules.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-027` | `L1-009` | Fonti shall listen only through `fonti serve` on loopback, write only to its data folder and configured targets, and send the language model only what discovery needs. |
| `L2-051` | `L1-018` | `fonti serve` shall start the interface on `127.0.0.1:4590` with a one-time sign-in link, refuse non-loopback hosts, and stop cleanly. |
| `L2-052` | `L1-010` | The interface shall require its session cookie, check the `Host` header, require CSRF tokens on changes, send a strict CSP and show source text as text. |
| `L2-057` | `L1-018` | Screens shall show changes within 2 seconds without a reload and reconnect after a lost connection. |
| `L2-085` | `L1-023`, `L1-010` | `fonti serve` shall answer to one given name as well as the loopback names, and keep a working sign-in link in a file. |
| `L2-086` | `L1-023`, `L1-010` | `fonti serve` shall answer to the name over HTTPS with a certificate it makes for it. |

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
