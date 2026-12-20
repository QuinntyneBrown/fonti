# Fonti detailed designs

Each folder below holds one vertical feature: a `README.md` with the overview, the building blocks, the L2 requirements it realizes and its diagrams, and a `diagrams/` folder with PlantUML sources and the rendered images. The designs refine the requirements in [`docs/specs`](../specs/L1.md) and follow the stack and folder structure in [`AGENTS.md`](../../AGENTS.md).

The system is one local process started by `fonti serve`, or one `fonti` command. It holds `Fonti.Api`, `Fonti.Worker` and the shared libraries `Fonti.Application`, `Fonti.Domain`, `Fonti.Infrastructure`, `Fonti.Agent` and `Fonti.Adapters`, with one SQLite catalog and a data folder on the owner's computer. Every L2 requirement appears in exactly one or more features listed here.

## Catalog

Finding sources and deciding which may run.

| Feature | L2 requirements |
|---------|-----------------|
| [Discover sources for a topic](catalog/discover-sources/README.md) | `L2-001`, `L2-002`, `L2-003`, `L2-004`, `L2-006`, `L2-007`, `L2-008`, `L2-025`, `L2-027`, `L2-028`, `L2-038`, `L2-043` |
| [Review and approve sources](catalog/review-sources/README.md) | `L2-008`, `L2-009`, `L2-010`, `L2-025`, `L2-043`, `L2-048` |
| [Import a list of sources](catalog/import-sources/README.md) | `L2-006`, `L2-007`, `L2-062` |
| [Manage thousands of sources](catalog/manage-sources/README.md) | `L2-063`, `L2-064`, `L2-065`, `L2-066`, `L2-067`, `L2-068`, `L2-069`, `L2-070`, `L2-071`, `L2-072`, `L2-073`, `L2-074`, `L2-075`, `L2-076` |
| [Share tags across the catalog](catalog/share-tags/README.md) | `L2-005`, `L2-052`, `L2-063`, `L2-077` |
| [Manage tags](catalog/manage-tags/README.md) | `L2-052`, `L2-058`, `L2-059`, `L2-063`, `L2-069`, `L2-077`, `L2-078` |
| [Find by tag](catalog/find-by-tag/README.md) | `L2-052`, `L2-058`, `L2-059`, `L2-060`, `L2-074`, `L2-077`, `L2-079` |
| [Edit a record's tags in Find by tag](catalog/edit-record-tags/README.md) | `L2-052`, `L2-057`, `L2-058`, `L2-059`, `L2-063`, `L2-077`, `L2-078`, `L2-079`, `L2-080` |
| [Edit a tag search as a query](catalog/query-tags/README.md) | `L2-052`, `L2-058`, `L2-059`, `L2-060`, `L2-079`, `L2-081` |
| [Merge and delete tags](catalog/merge-delete-tags/README.md) | `L2-052`, `L2-058`, `L2-059`, `L2-069`, `L2-070`, `L2-077`, `L2-078`, `L2-079`, `L2-082` |

## Profiles

Topic profiles and the first profile.

| Feature | L2 requirements |
|---------|-----------------|
| [Load and apply topic profiles](profiles/load-profiles/README.md) | `L2-038`, `L2-039`, `L2-040`, `L2-041`, `L2-042`, `L2-043` |

## Collection

Adapters, jobs, schedules, polite fetching and source health.

| Feature | L2 requirements |
|---------|-----------------|
| [Build and test adapters](collection/build-adapters/README.md) | `L2-011`, `L2-012`, `L2-013`, `L2-014`, `L2-028`, `L2-029`, `L2-030`, `L2-031` |
| [Run a job against a source](collection/run-jobs/README.md) | `L2-015`, `L2-017`, `L2-019`, `L2-029`, `L2-031`, `L2-033`, `L2-034` |
| [Schedule and batch jobs](collection/schedule-and-batch/README.md) | `L2-016`, `L2-018` |
| [Fetch politely](collection/fetch-politely/README.md) | `L2-023`, `L2-024`, `L2-026`, `L2-029`, `L2-033` |
| [Track source health](collection/track-source-health/README.md) | `L2-035` |

## Output

Event files in Oggio's format and imports into other databases.

| Feature | L2 requirements |
|---------|-----------------|
| [Write events in Oggio's format](output/write-oggio-events/README.md) | `L2-020`, `L2-049`, `L2-050` |
| [Import event files](output/import-events/README.md) | `L2-021`, `L2-022` |

## Campaigns

Unattended runs of a profile for days.

| Feature | L2 requirements |
|---------|-----------------|
| [Run a campaign for days](campaigns/run-campaign/README.md) | `L2-044`, `L2-045`, `L2-046`, `L2-047` |

## Web interface

The local web interface and its security.

| Feature | L2 requirements |
|---------|-----------------|
| [Serve the web interface locally](web/serve-locally/README.md) | `L2-027`, `L2-051`, `L2-052`, `L2-057`, `L2-085`, `L2-086` |
| [Browse and act in the web interface](web/browse-and-act/README.md) | `L2-053`, `L2-054`, `L2-055`, `L2-056`, `L2-058`, `L2-059`, `L2-060` |

## Agent

The model's work, queued for the Claude Code agent installed on the owner's computer.

| Feature | L2 requirements |
|---------|-----------------|
| [The installed agent does the model's work](agent/queued-agent/README.md) | `L2-057`, `L2-090`, `L2-091`, `L2-092`, `L2-093`, `L2-094`, `L2-095`, `L2-096`, `L2-097` |
| [Run jobs here or on Tutti](agent/tutti/README.md) | `L2-098` to `L2-101` |

## Platform

The CLI, catalog set-up, secrets, logs, performance and the install.

| Feature | L2 requirements |
|---------|-----------------|
| [Command-line interface and catalog set-up](platform/command-line/README.md) | `L2-005`, `L2-037`, `L2-061` |
| [Secrets, logs and performance](platform/secrets-logs-performance/README.md) | `L2-031`, `L2-032`, `L2-036` |
| [Install Fonti on the owner's computer](platform/install-locally/README.md) | `L2-083`, `L2-084`, `L2-085`, `L2-086` |

## Diagrams

Diagrams are PlantUML sources rendered to PNG. After editing a `.puml`, re-render with:

```sh
python .claude/skills/writing-software-design-documents/scripts/render_puml.py docs/detailed-designs
```
