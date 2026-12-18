# Command-line interface and catalog set-up

## Overview

Everything the web interface does is also available from the `fonti` command, so scripts and scheduled tasks can drive Fonti. The first command run on a computer creates the data folder and the catalog.

- **data folder** — `~/.fonti`, or the path in `FONTI_HOME`, holding `fonti.db`, `config.json`, `profiles/`, `adapters/`, `output/` and `logs/`
- **exit code** — 0 success, 1 failure, 2 invalid input, 3 batch with some failures

## Description

- **`Program`** — `Fonti.Cli` entry point, packed as the .NET tool `fonti`. It hands the arguments and the standard streams to `FontiCli`.
- **`FontiCli`** — parses the arguments with `System.CommandLine`. Invalid input (an unknown command or option, a missing argument, a group run without a subcommand) prints the problem and a pointer to `--help` on standard error and exits with 2. Otherwise it runs the command's action. Tests call it in process with their own writers.
- **`CommandTree`** — builds the commands, each with a one-line description, and the recursive `--json` option: `discover`, `sources`, `source`, `approve`, `reject`, `retire`, `adapter generate|test|record`, `run`, `schedule`, `import`, `target add`, `topics`, `profiles`, `profile`, `campaign start|stop|resume|status`, `runs`, `config set`, `serve`.
- **`ExitCodes`** — the constants 0, 1, 2 and 3 (L2-037). An `InvalidInputException`, such as an unknown source, campaign or profile ID or an unknown setting, ends a command with 2; any other `FontiException`, such as a profile file with problems, a failed run or a port in use, with 1; and a batch run in which some jobs failed and some succeeded with 3.
- **Output** — `CliContext.Write` prints a command's result as text, with tables from `TextTable`, or with `--json` as one JSON document on standard output. `WriteMessage` prints progress, such as each campaign step or `fonti serve` stopping, with the text, or on standard error with `--json`, so that standard output holds only the document. `WriteError` prints problems on standard error, prefixed `fonti:`. All three mask secrets and remove control characters (L2-037, L2-028). `fonti serve --json` prints its address and sign-in link as `{"address", "signIn"}`.
- **`Suggestions`** — for an unknown command or option, suggests the closest valid one by edit distance, counting a swap of two neighbouring letters as one edit. It suggests nothing when no name is close.
- **`CliContext`** — one run of the command. It builds the services on first use, prepares the data folder and the catalog before a command's action, and prints the result. Help, `--version` and invalid input never reach it, so they create nothing.
- **`DataFolder`** — resolves `FONTI_HOME` or `~/.fonti` and creates its sub-folders, readable by the owner only.
- **`CatalogContext`** — the EF Core model of `fonti.db`. Each slice adds its tables with a migration in `Catalog/Migrations`.
- **`CatalogMigrator`** — applies the pending EF Core migrations in order before any command. SQLite commits each migration on its own, so it copies the catalog first and puts the copy back if any migration fails (L2-005). It refuses a catalog made by a newer version of Fonti.
- **`ICatalogDatabase`** — what the migrator needs of the database file: its migrations, a backup and a restore. `SqliteCatalogDatabase` is `fonti.db`. Tests use a fake, so that they run no database.
- **`FontiSettings`** and **`SettingsFile`** — the settings, and the store that keeps them in `config.json`. It writes a new file and moves it into place.
- **`Setting`** — one setting: its key, how its text is read and the rule its value must meet. The same rules check `fonti config set`, a `config.json` edited by hand and, later, the settings screen (L2-061).
- **`FontiException`** and **`InvalidInputException`** — problems the owner can act on. `FontiCli` prints the message without a stack trace and exits with 1 or 2.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-005` | `L1-002` | The catalog shall be one SQLite file in the Fonti data folder, created and migrated on first use, with failed migrations leaving it unchanged. |
| `L2-037` | `L1-014` | The CLI shall offer help, `--json` output and exit codes 0, 1, 2 and 3. |
| `L2-061` | `L1-014` | The owner's settings shall be kept in `config.json` and changed with `fonti config set`, which refuses a value that breaks the setting's rule. |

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
