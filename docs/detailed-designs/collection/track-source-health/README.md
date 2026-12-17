# Track source health

## Overview

Sources change: a page gets a new layout, an API moves, a site adds a bot check. Fonti notices when an adapter stops working and marks the source so that the owner can fix it.

- **needs attention** — a flag on a source, with its reason and time, that batches and the scheduler skip until the owner clears it
- **unreadable entry** — an entry an adapter skips because it cannot read it, such as a feed entry or CSV row without a key
- **complete run** — a successful run in which the adapter read the whole source: no `304`, no `--limit`

## Description

- **`JobRun`** and **`SourceHealth`** — in `Fonti.Domain/Sources`. After every job that is not a dry run, `RunJobHandler` gives the source a `JobRun`: when it started, whether it succeeded, how many items the adapter read, how many entries it could not read, whether it was complete, and whether the source asked for a sign-in or a bot check.
- **`Source.Ran(JobRun)`** — applies the rules of L2-035 with two counts kept on the source, so that no run history is read:
  - `RunsWithItemsInARow` counts complete successful runs that returned items. A complete run with no items after 3 of them marks the source "Returned no items". A `304` or a run stopped by `--limit` is not complete and changes nothing.
  - More than 10% of entries unreadable marks it "20% of items could not be read", with the share rounded to a whole percent.
  - `FailuresInARow` counts failed jobs since the last success; the third marks it "Failed 3 runs in a row".
  - A sign-in page, paywall or bot check marks it at once with "The source asked for a sign-in or a bot check" (L2-026).
  - The first reason is kept until the owner clears it.
- **Unreadable entries** — `AdapterContext.CouldNotRead(why)` counts an entry an adapter skips, and `Finish(read)` fails the job with the first reason if no entry could be read. The built-in feed, CSV and JSON API adapters use both, and the adapter writer asks generated adapters to. `AdapterProgress.Unreadable` carries the count back to the job.
- **Batches skip it** — `RunBatchHandler` leaves out approved sources that need attention, and `fonti run` lists each with its reason and the command to clear it. `Source.IsDue` is false for them, so the scheduler skips them too. `fonti run <source-id>` still runs one, so that the owner can try a fix.
- **`fonti source <id> --clear`** — `Source.ClearAttention` removes the flag and starts both counts again. `fonti sources --attention` lists the sources that need attention, and `fonti source` shows the reason and the command.
- **Later** — the 30-day health share for lists and the drawer comes with the web interface (#31).

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-035` | `L1-012` | A source that returns no items, fails parsing for over 10% of items, or fails 3 runs in a row shall be marked `Needs attention`. |

## Diagrams

### System context

Fonti judges each source from its own runs; the owner sees and clears the result.

![C4 system context: track source health](diagrams/c4-context.png)

### Containers

The worker evaluates health after each run; the interface and CLI read and clear it.

![C4 container view: track source health](diagrams/c4-container.png)

### Components

The runner hands every finished run to the evaluator, which may change the source state.

![C4 component view: track source health](diagrams/c4-component.png)

### Class structure

The class diagram shows the types the feature introduces and how they relate.

![Class diagram: track source health](diagrams/class-structure.png)

### Behaviour — evaluate a run

The sequence traces each step that enforces a requirement to its L2 identifier.

![Sequence diagram: evaluate a run](diagrams/sequence-evaluate.png)
