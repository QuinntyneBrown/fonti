# Command-line interface and catalog set-up

## Overview

Everything the web interface does is also available from the `fonti` command, so scripts and scheduled tasks can drive Fonti. The first command run on a computer creates the data folder and the catalog.

- **data folder** — `~/.fonti`, or the path in `FONTI_HOME`, holding `fonti.db`, `profiles/`, `adapters/`, `output/` and `logs/`
- **exit code** — 0 success, 1 failure, 2 invalid input, 3 batch with some failures

## Description

- **`Program`** — `Fonti.Cli` entry point, packed as the .NET tool `fonti`. It hands the arguments and the standard streams to `FontiCli`.
- **`FontiCli`** — parses the arguments with `System.CommandLine`. Invalid input (an unknown command or option, a missing argument, a group run without a subcommand) prints the problem and a pointer to `--help` on standard error and exits with 2. Otherwise it runs the command's action. Tests call it in process with their own writers.
- **`CommandTree`** — builds the commands, each with a one-line description, and the recursive `--json` option: `discover`, `sources`, `source`, `approve`, `reject`, `retire`, `adapter generate|test|record`, `run`, `schedule`, `import`, `target add`, `topics`, `profiles`, `profile`, `campaign start|stop|resume|status`, `runs`, `config set`, `serve`. Until a command's slice lands, its action reports `fonti <command> is not available yet.` and exits with 1.
- **`ExitCodes`** — the constants 0, 1, 2 and 3 (L2-037).
- **`OutputFormatter`** — human-readable tables by default; with `--json`, one JSON document on standard output and messages on standard error (L2-037).
- **`Suggestions`** — for an unknown command or option, suggests the closest valid one by edit distance, counting a swap of two neighbouring letters as one edit. It suggests nothing when no name is close.
- **`DataFolder`** — resolves `FONTI_HOME` or `~/.fonti` and creates its sub-folders.
- **`CatalogMigrator`** — EF Core migrations applied in order in one transaction before any command; a failed migration leaves the database unchanged (L2-005).

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-005` | `L1-002` | The catalog shall be one SQLite file in the Fonti data folder, created and migrated on first use, with failed migrations leaving it unchanged. |
| `L2-037` | `L1-014` | The CLI shall offer help, `--json` output and exit codes 0, 1, 2 and 3. |

## Diagrams

### System context

The owner, or a script, runs `fonti` in a terminal.

![C4 system context: command-line interface and catalog set-up](diagrams/c4-context.png)

### Containers

The CLI reads and writes the catalog and the data folder directly.

![C4 container view: command-line interface and catalog set-up](diagrams/c4-container.png)

### Components

Each command parses its options and sends one application request; the formatter turns the result into text or JSON.

![C4 component view: command-line interface and catalog set-up](diagrams/c4-component.png)

### Class structure

The class diagram shows the types the feature introduces and how they relate.

![Class diagram: command-line interface and catalog set-up](diagrams/class-structure.png)

### Behaviour — run any command

The sequence traces each step that enforces a requirement to its L2 identifier.

![Sequence diagram: run any command](diagrams/sequence-start.png)
