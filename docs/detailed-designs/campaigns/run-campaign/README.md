# Run a campaign for days

## Overview

A campaign runs a profile's whole pipeline unattended, for up to 30 days: discover, approve by rule, build and test adapters, run jobs and schedule sources. It works through a plan, saves a checkpoint after every step, and stays within daily budgets.

- **campaign** — unattended run of one profile's pipeline, at most one per profile at a time
- **plan** — ordered list of steps, one per category, municipality and seed query; Mississauga and Toronto first
- **checkpoint** — saved campaign state after a finished step, from which the campaign resumes
- **daily budget** — maximum requests (20,000 by default) and language model tokens per local day

## Description

- **`StartCampaignHandler`** — in `Fonti.Application`. Refuses a second campaign for the same profile and durations outside 1 hour to 30 days; builds the plan with `CampaignPlanner` (L2-044).
- **`CampaignPlanner`** — in `Fonti.Domain`. Builds steps for each category and municipality pair and each seed query, in the order of L2-045.
- **`CampaignRunner`** — hosted service in `Fonti.Worker`. Takes the next step, runs discovery for it with the limits of L2-004, applies `AutoApprovalPolicy`, generates and tests adapters, queues first jobs, schedules approved sources daily, and checkpoints (L2-047).
- **`CampaignBudget`** — counts requests and tokens per local day; when either runs out, the runner waits for the next day and the state reads "Waiting for tomorrow's budget" (L2-046).
- **`CampaignCheckpoint`** — the step index, counters and budget usage, saved in the catalog after each step; `fonti serve` resumes unfinished campaigns on start-up.
- **`CoverageQuery`** — counts sources and events per category and municipality for the coverage grid (L2-056).

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-044` | `L1-017` | A campaign shall start, stop within 30 seconds at a checkpoint, resume without repeating steps, run 1 hour to 30 days, and run once per profile at a time. |
| `L2-045` | `L1-017` | A campaign shall plan one step per category, municipality and query, Mississauga and Toronto first, and report its progress. |
| `L2-046` | `L1-017` | A campaign shall use at most 20,000 requests and its model budget per local day, waiting for the next day when either runs out. |
| `L2-047` | `L1-017` | A campaign shall approve, build, test, run and schedule sources that pass every rule, and leave the rest for review. |

## Diagrams

### System context

The owner starts a campaign and checks on it; Fonti searches, samples and collects for days.

![C4 system context: run a campaign for days](diagrams/c4-context.png)

### Containers

The worker inside `fonti serve` runs the campaign; the interface and CLI start, stop and follow it.

![C4 container view: run a campaign for days](diagrams/c4-container.png)

### Components

The runner takes steps from the plan and drives discovery, approval, adapters and jobs, checkpointing after each step.

![C4 component view: run a campaign for days](diagrams/c4-component.png)

### Class structure

The class diagram shows the types the feature introduces and how they relate.

![Class diagram: run a campaign for days](diagrams/class-structure.png)

### Behaviour — run one campaign step

The sequence traces each step that enforces a requirement to its L2 identifier.

![Sequence diagram: run one campaign step](diagrams/sequence-step.png)
