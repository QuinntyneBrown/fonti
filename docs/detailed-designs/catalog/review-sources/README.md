# Review and approve sources

## Overview

A candidate cannot run until it is approved. Approval happens in one of two ways: the owner approves it, or the source's profile has automatic approval turned on and the candidate passes every rule.

- **terms verdict** — record of whether a source's terms of use allow, say nothing about, or forbid automated access
- **approved by rule** — approval given by the automatic approval rules of a profile, not by the owner

The owner can reject a candidate with a reason, which keeps later campaigns from proposing it again, and can retire an approved source, which stops it for good while keeping its history.

## Description

- **`Source`** — entity in `Fonti.Domain`. Its `Approve`, `Reject` and `Retire` methods hold the allowed transitions. Each returns the reason it refused, or nothing if it changed the state. A source can be rejected while `Proposed` or `Approved`, and retired only while `Approved`. `Rejected` and `Retired` are final.
- **`ApproveSourceHandler`** — application handler. A source with a terms of use URL needs a terms verdict, recorded once; a source with no known terms does not. The verdict `forbids` refuses approval. A verdict is kept even when approval is refused, so giving `forbids` for an `Approved` source stops it from running (L2-010, L2-025).
- **`RejectSourceHandler`** and **`RetireSourceHandler`** — application handlers for the other transitions; rejecting requires a reason.
- **`ISourceStore.ChangeAsync`** — port that loads a source, applies a change and saves it. The catalog uses the state as a concurrency token: if another run changed the state first, the change is decided again on what that run saved.
- **`ReviewCommands`** — `fonti approve`, `fonti reject` and `fonti retire` in `Fonti.Cli`. A refusal is printed and exits with 2.
- **`AutoApprovalPolicy`** — in `Fonti.Domain`. It checks a candidate against the four rules of L2-048: access, robots.txt, terms and sample. It returns each rule with whether it passed, in the words the owner reads. The agent says whether a sample item is in the area and in scope; the policy itself checks that it is dated, still to come and not excluded by one of the profile's phrases.
- **`AutoApprover`** — in `Fonti.Application`. `DiscoverSourcesHandler` calls it for each new candidate once it is saved, if the profile has automatic approval on. It has the terms read only if every other rule passes, then approves the source or records why it waits. A source that is already in the catalog is not reviewed again, so the owner's decision stands. If the run reaches its limit first, the candidate stays `Proposed`.
- **`TermsReader`** — in `Fonti.Agent`, behind the port `ITermsReader`. It opens the terms through the polite client and has the model give a verdict and the sentence it is based on. There is no verdict, and so the candidate stays `Proposed`, if the model is unsure, the sentence is not in the page, the page cannot be read, or the page was cut and the verdict is not `forbids`. `DiscoveryAgent` also uses it for the API of an event platform, which is not proposed if its terms forbid automated access (L2-043).
- **`ProfileCommand`** — `fonti profile` in `Fonti.Cli`. It shows a profile, or sets its automatic approval through `IProfileStore`.
- **`SourcesEndpoints`** — planned (#32): routes in `Fonti.Api` used by the source drawer and its dialogs.
- **`RunGate`** — in `Fonti.Application`. Every job asks it whether a source may run, before any request (L2-010). `fonti run` uses it; the job itself arrives with slice 13 (#21).

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-008` | `L1-002` | The owner shall be able to list, filter and inspect sources and their last 10 runs. |
| `L2-009` | `L1-003` | Only the owner, or automatic approval under L2-048, shall move a `Proposed` source to `Approved`; rejecting shall require a reason; a retired source shall keep its history and never run. |
| `L2-010` | `L1-003` | A job shall run only against an `Approved` source whose terms do not forbid automated access. |
| `L2-025` | `L1-008` | A terms verdict shall be recorded before approval, and a source whose terms forbid automated access shall not be approved. |
| `L2-043` | `L1-016` | An event platform shall not be proposed if the terms of its API forbid automated access. |
| `L2-048` | `L1-003` | A profile with automatic approval shall approve only open, robots-allowed, terms-allowed candidates with an in-scope future event, and mark them "Approved by rule". |

## Diagrams

### System context

The owner reviews candidates in the web interface or the CLI; under automatic approval, Fonti reads the terms itself.

![C4 system context: review and approve sources](diagrams/c4-context.png)

### Containers

The web interface and the CLI both change a source through the same application handlers; discovery applies automatic approval to each new candidate.

![C4 container view: review and approve sources](diagrams/c4-container.png)

### Components

Handlers load the source, ask it to change state, and save it; the policy and terms reader serve automatic approval.

![C4 component view: review and approve sources](diagrams/c4-component.png)

### Class structure

The class diagram shows the types the feature introduces and how they relate.

![Class diagram: review and approve sources](diagrams/class-structure.png)

### Behaviour — approve a source

The sequence traces each step that enforces a requirement to its L2 identifier.

![Sequence diagram: approve a source](diagrams/sequence-approve.png)

### Behaviour — approve by rule

Discovery reviews each new candidate of a profile with automatic approval on.

![Sequence diagram: approve by rule](diagrams/sequence-approve-by-rule.png)
