# Install Fonti on the owner's computer

## Overview

`node scripts/install.mjs` turns a checkout into a Fonti that is always running on the owner's Windows or macOS computer and opens at a name they type, `www.fonti.com` unless they choose another, over HTTPS so that the browser does not warn. `node scripts/uninstall.mjs` takes it away again. Neither touches the data folder, so the catalog, the adapters, the output and the logs outlive every upgrade and a removal.

- **install folder** — where the installed build lives, outside the checkout: `%LOCALAPPDATA%\Fonti` on Windows, `~/Library/Application Support/Fonti` on macOS. It holds `app/` and `install.json`
- **hosts block** — the lines between `# >>> fonti` and `# <<< fonti` in the hosts file that point the name at `127.0.0.1` and `::1`
- **start-up entry** — what starts Fonti when the owner signs in: a Scheduled Task on Windows, a `launchd` agent on macOS
- **port forward** — on macOS, `pf` rules that send the port in the address to the port Fonti listens on, because only an administrator's program may listen below 1024
- **link file** — `sign-in-link` in the data folder, where a Fonti with no terminal keeps a sign-in link that works
- **certificate** — `certificates/<name>.crt` in the data folder, which Fonti makes for the name and the owner's account is told to trust (L2-086)
- **step** — one change that may need an administrator, such as adding the hosts block

## Description

- **`install.mjs`** — the command (L2-083). In this order:
  - It refuses to go on while a Fonti from `start.mjs` uses the same data folder, while another program has the port, or while the hosts file already sends the name elsewhere.
  - It builds the interface and publishes `Fonti.Cli`, with .NET inside it, to `app.new` in the install folder.
  - It does the steps: the hosts block, on Windows the task, on macOS the port forward. If an administrator's permission is refused it undoes the steps it did, removes `app.new` and says that nothing was changed.
  - It stops the installed Fonti as Ctrl+C does, puts `app.new` in place of `app`, writes `install.json` and starts Fonti through the start-up entry.
  - It waits for Fonti to answer and for the link file. Fonti has by then made its certificate; if the account does not trust it yet, the install says so and has it trusted, which Windows or macOS asks the owner about. It records the certificate's fingerprint in `install.json`, and takes back the trust in the one recorded before if it differs.
  - It prints the address and the link, and checks that the name reaches Fonti: over HTTPS, accepting that certificate only.
  - `--status` reports seven checks, one of them that the certificate is trusted, and exits with 1 if any fails. `--open` opens the link in the link file. `--name` and `--port` choose the address; an upgrade keeps the ones it was installed with.
- **`uninstall.mjs`** — the command (L2-084). It does the steps that remove the hosts block, the task and the port forward, then stops Fonti, takes back the trust in the certificate, and removes the agent, the link file and the install folder. `--purge` deletes the data folder after the owner types `delete`, and never without a terminal to ask in.
- **`installing.mjs`** — what both share. The functions that work something out take the platform and the folders as arguments, so that the tests check Windows and macOS from any computer:
  - `places` — the install folder, the hosts file, the link file and the log. `FONTI_INSTALL`, `FONTI_HOSTS_FILE` and `FONTI_SERVICE` move them for a trial that touches nothing else.
  - `withHostsBlock`, `withoutHostsBlock`, `hostsName`, `hostsConflict` — the hosts file as text. The block is replaced, never added twice; the file keeps its line endings; a block that was never closed is left alone.
  - `plan` — the address, the port Fonti listens on, whether it is forwarded, and the arguments of `fonti serve`. With port 80 the address is `https://<name>` and Fonti also gets `--https`: 443 on Windows, a second port of its own on macOS. With another port the address is `http://<name>:<port>`, as it was.
  - `taskXml` and `windowsArguments` — the task: at this person's sign-in, as them, with least privilege, no time limit, and again a minute after it fails. It runs `conhost.exe --headless cmd.exe /d /s /c` with one command that sets `FONTI_HOME`, starts `fonti serve` and keeps what it prints. A folder with a character that a command line would misread is refused.
  - `agentPlist` — the agent: `RunAtLoad`, `KeepAlive`, `FONTI_HOME`, and Fonti started through the owner's login shell, so that it sees the language model's key that their profile exports.
  - `forwardRules` and `forwardPlist` — two `rdr` rules on `lo0` for port 80 and two for 443, loaded into the anchor `com.apple/fonti` by a daemon when the computer starts. macOS's own `pf.conf` reads every anchor under `com.apple`, so that file is not edited. With `own`, chosen when another program holds port 80 or 443 on every address, the rules forward only `OWN_V4` and `OWN_V6`, the daemon adds them to `lo0` first, and the hosts block names them. pf drops connections made straight to the ports it forwards to, so `answersInstalled` asks Fonti through its name when there is a forward, and `inUse` and `stopInstalled` ask `lsof` what holds a port.
  - `perform`, `performAll` and `asAdministrator` — the steps. Each is tried as the owner first. Those that are denied are written to a file and done by `install.mjs --as-administrator`, started once through UAC on Windows or `sudo` on macOS. That process does only steps `checkStep` accepts: six kinds, with a host name, ports and paths it has checked, and it builds the task itself rather than take a command.
  - `trustCommands`, `trusted`, `trust` and `distrust` — the certificate. On Windows `certutil -user` adds it to the account's own Root store, and on macOS `security add-trusted-cert` adds it to the login keychain for `ssl`: the one account, no administrator, and the system's own question to the owner. The commands name the certificate by its file or its SHA-1 fingerprint, which must be 40 hex digits. It is the certificate itself that is trusted, as `dotnet dev-certs https --trust` does: it is not an authority and vouches for nothing but the name.
  - `answersSecurely` — asks `https://<name>/api/session` and accepts only that certificate, as a browser that trusts it would.
  - `stopInstalled` and `startInstalled` — on Windows, Ctrl+C to Fonti's console and `schtasks /run`; on macOS, `launchctl bootout` and `bootstrap`.
- **On macOS, after the start** — `install.mjs` writes `~/.local/bin/fonti`, a shell script that sets `FONTI_HOME` unless it is set and runs the installed build (L2-089); it replaces only a file it wrote, which a marker line shows. It copies `deploy.mjs` and the scripts it needs into `scripts/` in the install folder and loads the agent `com.fonti.deploy` (L2-088), which watches the main checkout's `.git/refs/remotes/origin` and `packed-refs` and runs every five minutes. When a deploy is what runs the install, reloading the agent would end that deploy, so the reload waits 20 seconds in a process of its own. `install.json` now records `revision`, `version`, `deploy` and `deployFrom`.
- **`deploy.mjs`** — fetches `origin main` in the main checkout and, when `origin/main` is not the recorded `revision`, checks it out in the worktree `source` in the install folder, runs `npm ci` and that commit's own `install.mjs` with no terminal. A lock file keeps it to one run at a time. Without a terminal, `elevate` asks for the password with `osascript ... with administrator privileges`, which reads the command from `FONTI_ELEVATE_COMMAND`, so a deploy or another program can still change the hosts file if it ever needs to.
- **`versioning.mjs`** — `nextVersion`, which `ship.mjs` uses after its rebase to raise `VERSION` (L2-087). `Directory.Build.props` reads `VERSION` into `<Version>`.
- **`serving.mjs`** — what `start.mjs` and `stop.mjs` already shared, and now `interrupt`, `run` and `buildInterface`, which the install uses too. `start.mjs` says that Fonti is installed, and starts nothing, when the installed Fonti is running on its data folder.
- **`fonti serve --name`, `--https` and `--link-file`** — the options the installed Fonti runs with (L2-085, L2-086). Their design is in [Serve the web interface locally](../../web/serve-locally/README.md).
- **Tests** — `scripts/test/installing.test.mjs`, `deploying.test.mjs` and `versioning.test.mjs`, run by `scripts/verify.mjs` with the backend. It checks what would be written and the administrator's steps against a stand-in hosts file. It changes no real hosts file, registers nothing and asks for no permission.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-083` | `L1-023` | `install.mjs` shall install or upgrade Fonti outside the checkout, point a name at this computer, start it at each sign-in and leave the data folder alone. |
| `L2-084` | `L1-023` | `uninstall.mjs` shall remove everything the install added and keep the data folder unless the owner confirms `--purge`. |
| `L2-085` | `L1-023`, `L1-010` | `fonti serve` shall answer to one given name as well as the loopback names, and keep a working sign-in link in a file. |
| `L2-086` | `L1-023`, `L1-010` | The installed Fonti shall open at its name over HTTPS with no warning, with a certificate it makes and the owner's account trusts. |
| `L2-087` | `L1-023` | Every change that reaches main shall raise the version in `VERSION`. |
| `L2-088` | `L1-023` | On macOS the installed Fonti shall be upgraded to each change that reaches main. |
| `L2-089` | `L1-023`, `L1-014` | On macOS the install shall put the `fonti` command where any new terminal finds it. |

## Diagrams

### System context

The owner installs once; from then on the browser reaches Fonti by its name.

![C4 system context: install Fonti on the owner's computer](diagrams/c4-context.png)

### Containers

The scripts write to four places on the computer; the data folder is not one they change.

![C4 container view: install Fonti on the owner's computer](diagrams/c4-container.png)

### Components

The commands share one module, which tries each step as the owner before it asks for an administrator.

![C4 component view: install Fonti on the owner's computer](diagrams/c4-component.png)

### Class structure

The diagram shows the records the scripts pass around and the functions that make them.

![Class diagram: install Fonti on the owner's computer](diagrams/class-structure.png)

### Behaviour — install or upgrade

The sequence traces each step that enforces a requirement to its L2 identifier.

![Sequence diagram: install or upgrade](diagrams/sequence-install.png)
