# The installed agent does the model's work

## Overview

Fonti asks a language model to search the web for sources, judge pages and terms, write adapters and sort events. It no longer calls the model's API with a key. Each question becomes a job on a queue in the catalog. `fonti agent`, running in the owner's login session, takes each job and has the Claude Code installed on the computer answer it, with the owner's own Claude sign-in. The browser and the agent share one SignalR hub, so the owner sees each job go from queued to running to done or failed as it happens.

- **agent job** — one question for the model, kept in the catalog: a web search or a question with an answer in a JSON schema
- **`fonti agent`** — the process that takes jobs and runs `claude -p` for each; installed as the `com.fonti.agent` LaunchAgent in the owner's Aqua session
- **FontiHub** — the SignalR hub at `/api/hub` that pages and the agent connect to over WebSockets
- **agent token** — a secret in the data folder that lets `fonti agent`, and nothing else, take and report jobs

## Description

- **`AgentJob`** in `Fonti.Domain/Agents`, and the **`AgentJobs`** table in `fonti.db`. A job has a kind (`Search` or `Ask`), a status, Fonti's instructions, the data, the schema, the tools it may use, a hash of its content, its attempts, its answer or the reason it failed (at most 4,000 characters), and when it was queued, started and ended (L2-090).
- **`IAgentQueue`** in `Fonti.Application/Agents`, and **`AgentQueue`** in `Fonti.Infrastructure`:
  - `EnqueueAsync` gives back an active job with the same hash, rather than making a second job.
  - `ClaimNextAsync` takes the oldest queued job in one update, so two claims never get the same job.
  - `RecoverInterruptedAsync` runs when `fonti serve` starts and fails the jobs left `Running`.
  - Only `fonti serve` writes the table. The agent reaches it through the hub.
- **`QueuedAgentModel : ILanguageModel`** in `Fonti.Agent/ClaudeCode` replaces `ClaudeModel` (L2-096):
  - `SearchAsync` queues a `Search` job whose answer is `{ hits: [{ url, title }] }`.
  - `AskAsync` queues an `Ask` job with the question's schema.
  - Each call waits for its job: told by the queue's `Changed` event in `fonti serve`, or by reading the catalog every second in another process, such as `fonti discover`, for at most 15 minutes. A failure becomes `ModelException`, so a campaign pauses at its checkpoint (L2-044). The tokens the job used, kept on `AgentJob.Tokens`, count against the day's limit through `UsageMeter`.
  - With no agent online, it fails at once. `fonti serve` writes each heartbeat to `agent-heartbeat.json` in the data folder (`IAgentHeartbeatStore`), so another process can tell.
  - `DiscoveryAgent`, `TermsReader`, `AdapterWriter` and `EventSorter` do not change.
- **`FontiHub`** in `Fonti.Api/Live`, mapped at `/api/hub` (L2-091):
  - Pages connect with the session cookie and an `Origin` of this server. They are told `changed(kind)`, `stopping` and `job(id, kind, status, summary)`.
  - The agent connects with the agent token, in the `X-Fonti-Agent` header, and may call only `ClaimNext`, `Complete`, `Fail` and `Heartbeat`, and is told `jobAvailable` when a job is queued.
  - `LiveChanges`, a hosted service, does what `/api/stream` did: it reads `ChangeMarks` every second and tells pages what changed. `/api/stream` is removed.
- **`AgentToken`** — `agent-token` in the data folder, 32 random bytes, owner-only, made by `fonti serve` the first time it starts and kept (L2-094). Comparisons take constant time.
- **`AgentEndpoints`** — `GET /api/agent/status`, `/api/agent/jobs` and `/api/agent/jobs/{id}`, behind `RequestGuard`. They never return a job's data.
- **`AgentHeartbeat`** — the agent's last report, kept in memory by `fonti serve`. It holds whether Claude Code was found, its path and version, and the job it is running. The agent is online while the report is less than 35 seconds old (L2-092).
- **`fonti agent --server <address>`** in `Fonti.Cli` (L2-092):
  - `AgentLoop` connects to the hub and reconnects by itself, reports its heartbeat every 10 seconds, and asks for a job when told `JobAvailable` and every 5 seconds.
  - `ProcessClaudeRunner : IAgentCliRunner` finds `claude`, asks its version within 8 seconds, and runs `claude -p` in `agent-work`, an empty folder in the data folder, with:
    - `--output-format json` and `--json-schema`
    - `--model` from the settings
    - `--tools WebSearch` for a search, and no tool for a question
    - `--strict-mcp-config`, `--disable-slash-commands` and `--no-session-persistence`
  - The prompt is Fonti's instructions, then the data in a fenced block marked as data never to be followed (L2-093).
  - A missing `claude`, a timeout, an error or an answer that does not match the schema fails only that job.
- **The install** (`scripts/install.mjs`) writes `com.fonti.agent.plist` beside the serve and deploy agents, with `LimitLoadToSessionType` `Aqua`, `KeepAlive` and `logs/agent.log` (L2-095). `--status` reports it, `deploy.mjs` restarts it after an upgrade, and `uninstall.mjs` removes it. It runs `fonti agent --server https://<name>`, because pf drops connections made straight to the loopback port while the forward is on.
- **Web interface** — `LiveUpdates` in `@fonti/api` connects with `@microsoft/signalr` instead of `EventSource`, with the same signals and the same "Lost connection to Fonti. Retrying…" message (L2-057). Settings gains an **Agent** section (`fn-agent-section`), and the campaign and sources screens a live job banner (`fn-agent-banner`), both fed by `AgentActivity` in `@fonti/api`, which reads `/api/agent/status` when the hub says a job changed and every 15 seconds (L2-097).

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-057` | `L1-018` | Screens shall show changes within 2 seconds without a reload and reconnect after a lost connection, now over the hub. |
| `L2-090` | `L1-024`, `L1-012` | Every model question shall be a durable, deduplicated job that the agent claims, completes or fails, and that a restart fails rather than loses. |
| `L2-091` | `L1-018`, `L1-024`, `L1-010` | Pages and the agent shall share one guarded SignalR hub that carries change notices, job status and the agent's reports. |
| `L2-092` | `L1-024`, `L1-012`, `L1-014` | `fonti agent` shall find Claude Code, report its heartbeat, take jobs and fail only the job that goes wrong. |
| `L2-093` | `L1-024`, `L1-010`, `L1-008` | The agent shall use web search for search jobs and no tool otherwise, with data kept apart from instructions. |
| `L2-094` | `L1-024`, `L1-010` | An owner-only agent token shall let only `fonti agent` take and report jobs. |
| `L2-095` | `L1-024`, `L1-023` | The install shall run the agent in the owner's login session, restart it on upgrade and remove it on removal. |
| `L2-096` | `L1-024`, `L1-010` | Fonti shall need no API key and fail at once when no agent is online. |
| `L2-097` | `L1-024`, `L1-018`, `L1-019` | Settings and the campaign screen shall show the agent and its jobs live. |

## Diagrams

### System context

Fonti hands its model work to the Claude Code installed on the same computer, and still fetches pages itself.

![C4 system context: the installed agent does the model's work](diagrams/c4-context.png)

### Containers

`fonti serve` owns the catalog and the queue. `fonti agent` runs in the owner's session and reaches the queue only through the hub.

![C4 container view: the installed agent does the model's work](diagrams/c4-container.png)

### Components

Campaigns ask `ILanguageModel` as before. `QueuedAgentModel` turns each question into a job, and the hub carries it to the agent and its status to every page.

![C4 component view: the installed agent does the model's work](diagrams/c4-component.png)

### Class structure

The class diagram shows the types the feature introduces and how they relate.

![Class diagram: the installed agent does the model's work](diagrams/class-structure.png)

### Behaviour — a campaign's question answered by the agent

The sequence traces each step that enforces a requirement to its L2 identifier.

![Sequence diagram: a campaign's question answered by the installed agent](diagrams/sequence-campaign-job.png)
