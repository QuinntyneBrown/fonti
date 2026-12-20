# Run jobs here or on Tutti

## Overview

The owner chooses where new questions run. Here uses the installed agent and remains the default. Tutti accepts jobs on the owner’s trusted network. Its jobs page is https://tutti.local/jobs. Only opt in on a trusted Tutti installation because the prompt includes the question’s data.

## Description

- `fonti config show`, `fonti config set` and Settings → Agent share config.json. Keys are agent-queue (here or tutti), tutti-address (HTTPS origin) and tutti-fallback (wait or here). Read the settings at enqueue. Deduplicate active questions across both destinations. An additive migration gives old jobs the local route.
- `QueuedAgentModel` uses `IAgentQueue`. AgentQueue persists the route, address, policy and a random request key. Only local work is visible to the hub’s claim operation. Keep the heartbeat check and restart failure for local work. The server’s Tutti worker resumes pending remote rows even when settings change.
- Follow the [client contract](https://github.com/QuinntyneBrown/tutti/blob/main/docs/client-api/README.md). Resolve TUTTI_TOKEN from the environment only. Disable redirects. GET /api/client checks identity without creating work. Distinguish unavailable transport from rejected credentials. Before POST /api/jobs, checkpoint client identity and time. Retry the same draft with Idempotency-Key for less than 24 hours under the same client only. Ask for one attempt, JSON output and a 300 second execution limit.
- Before submission an unreachable service can leave the job queued or hand it to the local worker. Once submission is uncertain or accepted, never hand it off. Fail closed if identity changes or the replay window expires. Persist Tutti’s ID before accepting results.
- Use a per-job callback secret derived from the environment token and random key. The URL uses the original server port on 127.0.0.1. Only the callback POST uses signature authentication in place of a browser session. Check timestamp within five minutes and HMAC-SHA256 over the timestamp, dot and raw bytes before parsing. Match the remote job ID. When Tutti runs elsewhere its loopback cannot reach Fonti. Follow status events over outbound HTTPS with Last-Event-ID after disconnect. Ignore log lines. Both paths share schema validation and a serialized terminal transition. Output is JSON data and cannot change tools or instructions.
- Project the executor from each job into SignalR and job history. Never infer it from current settings. Waiting has no executor. The browser displays text with Angular escaping.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| L2-098 | L1-025 | Given no override, when Fonti runs, then the L2-090–097 local behaviour remains unchanged and requires no Tutti credentials. Given a saved Here or Tutti choice from Settings or the fonti command, when either reads it, then it sees the same destination, HTTPS address and wait or local fallback policy. Invalid changes leave settings intact. Given a change during work, when the next distinct job arrives, then one queue port routes it immediately. Prior jobs retain their destination. |
| L2-099 | L1-025 | Given a Tutti job, when submitted to /api/jobs, then send the prompt, JSON schema, time limit and stable job key. Read TUTTI_TOKEN only from the environment and never expose or store it. Given a lost response or restart, when recovering, then never run the job twice, even locally. Given confirmed unavailability before acceptance, when configured to wait, then keep work pending. With local fallback, execute here once. |
| L2-100 | L1-025 | Given a callback, when its signature is missing, invalid or belongs to another job, then ignore it without changing state. Keep the host on loopback. Given no usable callback, when following the event stream, then resume after disconnect and reconcile completion once even if a callback races it. Given either channel, when processing results, then validate the schema, reject malformed output and treat text only as data (L2-028). |
| L2-101 | L1-025 | Given Settings → Agent, when checking Tutti without creating a job, then distinguish Online, Offline and Refusing Fonti and show environment setup without credentials. Given live job updates at phone through desktop widths, when viewing sources or campaigns, then announce the actual executor Here or Tutti, including fallback, without claiming waiting work has run. |

## Diagrams

Fonti delegates remote work to Tutti.

![Fonti delegates remote work to Tutti](diagrams/c4-context.png)

fonti serve delegates remote work to Tutti client API.

![fonti serve delegates remote work to Tutti client API](diagrams/c4-container.png)

AgentQueue delegates remote work to Tutti worker.

![AgentQueue delegates remote work to Tutti worker](diagrams/c4-component.png)

The queue port separates callers from delivery.

![The queue port separates callers from delivery](diagrams/class-structure.png)

New jobs use the saved choice.

![New jobs use the saved choice](diagrams/sequence-switch.png)

Only unsubmitted work can fall back.

![Only unsubmitted work can fall back](diagrams/sequence-retry.png)

Only one validated outcome reaches the owner.

![Only one validated outcome reaches the owner](diagrams/sequence-result.png)
