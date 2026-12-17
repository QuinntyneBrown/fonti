# Track source health

## Overview

Sources change: a page gets a new layout, an API moves, a site adds a bot check. Fonti notices when an adapter stops working and marks the source so that the owner can fix it.

- **needs attention** — state of an approved source that batch runs skip until the owner clears it
- **health** — share of a source's runs over the last 30 days that succeeded

## Description

- **`HealthEvaluator`** — in `Fonti.Domain`. After every run it applies the rules of L2-035: zero items after 3 successful runs that returned items, more than 10% of items failing to parse, or 3 failed runs in a row.
- **`Source.MarkNeedsAttention(reason)`** and **`ClearAttention()`** — lifecycle methods for the state.
- **`ClearAttentionHandler`** — `fonti source <id> --clear` and the drawer's "Clear and retry".
- **`HealthStats`** — query that computes the 30-day health shown in lists and the drawer.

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
