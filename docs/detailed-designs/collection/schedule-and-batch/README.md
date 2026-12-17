# Schedule and batch jobs

## Overview

Approved sources run on a schedule and can run together as a batch. Fonti has no background service of its own outside `fonti serve`: while it runs, its worker starts due sources; without it, `fonti run --due` runs them once.

- **interval** — time between a source's successful runs, at least 15 minutes
- **due source** — approved source whose interval has passed since its last successful run
- **batch** — set of jobs started together, run up to 4 at once and never 2 against one host

## Description

- **`Batch`** — in `Fonti.Application/Runs`. Runs a list of jobs with up to 4 at once and never 2 against the same host. A job waits for its host before it takes one of the 4 places, so it holds no place while another job has that host (L2-016). Every job runs even if another fails.
- **`RunBatchHandler`** — `fonti run --topic` takes every approved source in the topic, and refuses a topic that does not exist; `fonti run --due` takes every approved source that is due. It runs them through `Batch` and returns a `BatchReport` of each source's `JobOutcome`. `--limit`, `--dry-run` and `--full` apply to each job.
- **`IJobRunner`** and **`ScopedJobRunner`** — run one job in its own dependency-injection scope, so jobs that run together never share a catalog context. A source that may not run, such as one whose adapter is untested, fails in the batch with the reason instead of stopping it.
- **Summary and exit code** — `fonti run` prints `Ran 3 sources: 2 succeeded, 1 failed.` and a table of each source's result, event count and error. It exits with 0 if every source succeeded, 3 if some failed and 1 if all failed (L2-016). A job that found nothing new counts as a success.
- **Schedule** — `Source.EveryMinutes`, `LastRunAt` and `LastSucceededAt`. `Source.Schedule` refuses an interval under 15 minutes. `RunJobHandler` records each job's start on its source, except a dry run's. A source is due when it is approved and its interval has passed since it last succeeded, but never sooner than 15 minutes after its last try, so that a failing source is not retried every minute (L2-018).
- **`ScheduleSourceHandler`** — `fonti schedule <source-id> --every 6h` reads minutes, hours or days (`30m`, `6h`, `1d`), or `off` to stop the schedule, and says when the source is next due.
- **`Scheduler`** — hosted service in `Fonti.Worker`, now a library that `fonti serve` will host (#29). Every minute, on the `TimeProvider`'s timer, it runs the due sources as one batch; one check ends before the next begins, and a failed check is logged without stopping the schedule.
- **`AddFontiApplication`** — registers the commands and queries once for the CLI, the worker and later the API.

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

`fonti run` and the scheduler both ask the batch handler, which runs each job in its own scope within the concurrency and per-host limits.

![C4 component view: schedule and batch jobs](diagrams/c4-component.png)

### Class structure

The class diagram shows the types the feature introduces and how they relate.

![Class diagram: schedule and batch jobs](diagrams/class-structure.png)

### Behaviour — run a batch

The sequence traces each step that enforces a requirement to its L2 identifier.

![Sequence diagram: run a batch](diagrams/sequence-batch.png)
