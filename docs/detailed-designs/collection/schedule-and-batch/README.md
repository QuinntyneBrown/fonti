# Schedule and batch jobs

## Overview

Approved sources run on a schedule and can run together as a batch. Fonti has no background service of its own outside `fonti serve`: while it runs, its worker starts due sources; without it, `fonti run --due` runs them once.

- **interval** — time between a source's successful runs, at least 15 minutes
- **due source** — approved source whose interval has passed since its last successful run
- **batch** — set of jobs started together, run up to 4 at once and never 2 against one host

## Description

- **`JobQueue`** — in `Fonti.Application`. A bounded channel of queued jobs shared by the API, the CLI and the scheduler.
- **`JobDispatcher`** — in `Fonti.Worker`. It takes jobs from the queue, runs up to 4 at once, and holds a per-host lock so that 2 jobs never reach one host together (L2-016).
- **`Scheduler`** — hosted service in `Fonti.Worker`. Every minute it finds due sources and queues them (L2-018).
- **`BatchSummary`** — the per-source results and the exit code of a batch: 0, 3 or 1.
- **`ScheduleSourceHandler`** — sets a source's interval and refuses intervals under 15 minutes.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-016` | `L1-005` | A batch shall run every approved source in a topic, isolate failures, run up to 4 jobs at once and never 2 against one host. |
| `L2-018` | `L1-005` | Sources shall run on an interval of at least 15 minutes, through `fonti serve` or `fonti run --due`. |

## Diagrams

### System context

The owner starts batches or sets schedules; Fonti reads many sources, one per host at a time.

![C4 system context: schedule and batch jobs](diagrams/c4-context.png)

### Containers

The worker inside `fonti serve` runs schedules; the CLI covers batches and due sources without it.

![C4 container view: schedule and batch jobs](diagrams/c4-container.png)

### Components

The scheduler and the API feed the queue; the dispatcher drains it within the concurrency and per-host limits.

![C4 component view: schedule and batch jobs](diagrams/c4-component.png)

### Class structure

The class diagram shows the types the feature introduces and how they relate.

![Class diagram: schedule and batch jobs](diagrams/class-structure.png)

### Behaviour — run a batch

The sequence traces each step that enforces a requirement to its L2 identifier.

![Sequence diagram: run a batch](diagrams/sequence-batch.png)
