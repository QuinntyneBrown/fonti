# Run a campaign for days

## Overview

A campaign runs a profile's whole pipeline unattended, for up to 30 days: discover, approve by rule, build and test adapters, run jobs and schedule sources. It works through a plan, saves a checkpoint after every step, and stays within daily budgets.

- **campaign** — unattended run of one profile's pipeline, at most one per profile at a time
- **plan** — ordered list of steps, one per category, municipality and seed query; Mississauga and Toronto first
- **checkpoint** — saved campaign state after a finished step, from which the campaign resumes
- **daily budget** — maximum requests (20,000 by default) and language model tokens per local day

## Description

- **`Campaign`** — in `Fonti.Domain/Campaigns`, kept in the catalog's `Campaigns` table. It holds the profile, the plan, the duration and the checkpoint: `StepsDone` and the counts of candidates found, approved by rule, awaiting review, working adapters, jobs run and events written. The duration counts only time spent running (`RunningSeconds`), so a stopped campaign keeps the time it has left. A campaign is `Running`, `Stopped` or `Finished` with `Plan complete` or `Time is up`.
- **The plan** — `CampaignStep.PlanFor(profile)` makes one step for each seed query in each municipality, using `Profile.PlanSearches`: the profile's municipalities in order (Mississauga, Toronto, Brampton and Caledon, then the others by population), and in each one the categories in order (L2-045). The shipped profile has 300 steps.
- **`StartCampaignHandler`** — in `Fonti.Application/Campaigns`. It refuses:
  - a duration outside 1 hour to 30 days;
  - a second running campaign for the profile, with "A campaign for this profile is already running.";
  - a missing contact.

  Otherwise it saves the plan (L2-044).
- **`RunCampaignHandler`** — runs a campaign from its checkpoint. Before each step it ends the campaign when the owner asked it to stop, the plan is finished, or the time is up.
  - **Each step** runs through `ICampaignStep` and is saved as a checkpoint as soon as it ends, so a finished step is never repeated.
  - **While a step runs**, the handler checks in every 5 seconds (`CheckEvery`). If the owner has asked the campaign to stop, it ends the step and stops at the checkpoint, well within 30 seconds; the unfinished step runs again on resume.
  - **Failures.** A failed step is counted and the campaign carries on. If Fonti is not set up (`SetupException`, such as a missing key), the campaign stops instead, because every step would fail the same way.
  - **Ctrl+C** stops the campaign at its checkpoint.
- **`DiscoveryStep`** — the `ICampaignStep` for now: discovery for the step's one search, with the profile and the limits of L2-004, which saves candidates and approves them by rule (L2-048). The adapter, first job and schedule of L2-047 come with #28.
- **`StopCampaignHandler`** and **`ResumeCampaignHandler`**:
  - A running campaign is asked to stop, and does so at its next checkpoint.
  - A campaign that has not checked in for 2 minutes (`Campaign.SilentAfter`) was interrupted by a crash or restart. Stopping it stops it at once, and resuming it carries on from its checkpoint (L2-044).
- **`fonti campaign start|stop|resume|status`** — `start` and `resume` run the campaign in the terminal and print each checkpoint. `status` lists campaigns, or shows one with its steps, next step, counts and time left (L2-045). `fonti serve` resumes unfinished campaigns from #29.
- **`CampaignBudget`** — requests and tokens per local day, with "Waiting for tomorrow's budget" (L2-046), comes with #28.
- **`CoverageQuery`** — counts sources and events per category and municipality for the coverage grid (L2-056), with #34.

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
