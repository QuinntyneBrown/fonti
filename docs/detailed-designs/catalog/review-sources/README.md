# Review and approve sources

## Overview

A candidate cannot run until it is approved. Approval happens in one of two ways: the owner approves it, or the source's profile has automatic approval turned on and the candidate passes every rule.

- **terms verdict** — record of whether a source's terms of use allow, say nothing about, or forbid automated access
- **approved by rule** — approval given by the automatic approval rules of a profile, not by the owner

The owner can reject a candidate with a reason, which keeps later campaigns from proposing it again, and can retire an approved source, which stops it for good while keeping its history.

## Description

- **`SourceLifecycle`** — state machine on the `Source` entity in `Fonti.Domain`. Its `Approve`, `Reject`, `Retire` and `ClearAttention` methods enforce the allowed transitions.
- **`ApproveSourceHandler`** — application handler. It requires a recorded terms verdict and refuses the verdict `forbids` (L2-025).
- **`RejectSourceHandler`** and **`RetireSourceHandler`** — application handlers for the other transitions; rejecting requires a reason.
- **`AutoApprovalPolicy`** — in `Fonti.Domain`. It evaluates the rules of L2-048 against a candidate and returns the rules passed and failed.
- **`TermsReader`** — in `Fonti.Agent`. Under automatic approval, it records a verdict and the sentence of the terms it based the verdict on; any doubt returns `Unclear`.
- **`SourcesEndpoints`** — routes in `Fonti.Api` used by the source drawer and its dialogs.
- **`RunGate`** — in `Fonti.Application`. Every job asks it whether a source may run (L2-010).

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-008` | `L1-002` | The owner shall be able to list, filter and inspect sources and their last 10 runs. |
| `L2-009` | `L1-003` | Only the owner, or automatic approval under L2-048, shall move a `Proposed` source to `Approved`; rejecting shall require a reason; a retired source shall keep its history and never run. |
| `L2-010` | `L1-003` | A job shall run only against an `Approved` source whose terms do not forbid automated access. |
| `L2-025` | `L1-008` | A terms verdict shall be recorded before approval, and a source whose terms forbid automated access shall not be approved. |
| `L2-048` | `L1-003` | A profile with automatic approval shall approve only open, robots-allowed, terms-allowed candidates with an in-scope future event, and mark them "Approved by rule". |

## Diagrams

### System context

The owner reviews candidates in the web interface or the CLI; under automatic approval, Fonti reads the terms itself.

![C4 system context: review and approve sources](diagrams/c4-context.png)

### Containers

The web interface and the CLI both change a source through the same application handlers; the worker applies automatic approval during campaigns.

![C4 container view: review and approve sources](diagrams/c4-container.png)

### Components

Handlers load the source, ask the lifecycle to change state, and save it; the policy and terms reader serve automatic approval.

![C4 component view: review and approve sources](diagrams/c4-component.png)

### Class structure

The class diagram shows the types the feature introduces and how they relate.

![Class diagram: review and approve sources](diagrams/class-structure.png)

### Behaviour — approve a source

The sequence traces each step that enforces a requirement to its L2 identifier.

![Sequence diagram: approve a source](diagrams/sequence-approve.png)
