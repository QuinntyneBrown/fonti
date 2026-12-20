// What install.mjs, uninstall.mjs and deploy.mjs share on macOS for the CLI on the PATH (L2-089)
// and deploying each change that reaches main (L2-088). The functions only work something out, so
// that scripts/test can check them on any computer.
import path from 'node:path';

const MARK = '# fonti: written by scripts/install.mjs, removed by scripts/uninstall.mjs';

/** The labels launchd knows the agent that deploys main by. */
export const deployLabel = (service) => `com.${service.toLowerCase()}.deploy`;

/** Where the `fonti` command goes: ~/.local/bin, which a login shell puts on the PATH. */
export const cliFile = (userHome) => path.posix.join(userHome, '.local', 'bin', 'fonti');

/** A word the shell reads back exactly as it is. */
export const shellQuote = (value) => `'${String(value).replace(/'/g, `'\\''`)}'`;

/** The `fonti` command in a terminal: the installed build, on the installed Fonti's data folder unless FONTI_HOME says otherwise. */
export function cliScript(command, home) {
  return `#!/bin/sh
${MARK}
FONTI_HOME="\${FONTI_HOME:-${home.replace(/[\\"$`]/g, '\\$&')}}"
export FONTI_HOME
exec ${shellQuote(command)} "$@"
`;
}

/** True if the file at the CLI's place is one install.mjs wrote, so it may be replaced or removed. */
export const isOurCli = (text) => text.split('\n')[1] === MARK;

/** What launchd watches in the checkout: the remote's branches, which a push or a fetch moves. */
export function watchedPaths(checkout) {
  const git = path.posix.join(checkout, '.git');
  return [path.posix.join(git, 'refs', 'remotes', 'origin'), path.posix.join(git, 'packed-refs')];
}

const xml = (text) => String(text).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
const strings = (values) => `  <array>\n${values.map((value) => `    <string>${xml(value)}</string>`).join('\n')}\n  </array>`;

/**
 * The agent that deploys main: at login, when the checkout's remote branches move (a push, or the
 * fetch after ship.mjs merges), and every few minutes for a merge made on GitHub. Through the login
 * shell, so that git, npm and dotnet are found as in a terminal.
 */
export function deployPlist({ service, shell, node, script, checkout, log, interval = 300 }) {
  return `<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>Label</key>
  <string>${xml(deployLabel(service))}</string>
  <key>ProgramArguments</key>
${strings([shell, '-lc', 'exec "$0" "$@"', node, script, '--checkout', checkout])}
  <key>WatchPaths</key>
${strings(watchedPaths(checkout))}
  <key>StartInterval</key>
  <integer>${interval}</integer>
  <key>RunAtLoad</key>
  <true/>
  <key>ThrottleInterval</key>
  <integer>30</integer>
  <key>ProcessType</key>
  <string>Background</string>
  <key>StandardOutPath</key>
  <string>${xml(log)}</string>
  <key>StandardErrorPath</key>
  <string>${xml(log)}</string>
</dict>
</plist>
`;
}

/** The label launchd knows fonti agent by (L2-095). */
export const workerLabel = (service) => `com.${service.toLowerCase()}.agent`;

/**
 * fonti agent, which answers Fonti's agent jobs with the installed Claude Code (L2-092, L2-095): in
 * the owner's login session only (Aqua), where Claude Code finds its sign-in in the keychain, at
 * login and again whenever it ends. Through the login shell, so that claude is found as in a terminal.
 */
export function workerPlist({ service, shell, command, home, server, log }) {
  return `<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>Label</key>
  <string>${xml(workerLabel(service))}</string>
  <key>ProgramArguments</key>
${strings([shell, '-lc', 'exec "$0" "$@"', command, 'agent', '--server', server])}
  <key>EnvironmentVariables</key>
  <dict>
    <key>FONTI_HOME</key>
    <string>${xml(home)}</string>
  </dict>
  <key>LimitLoadToSessionType</key>
  <string>Aqua</string>
  <key>RunAtLoad</key>
  <true/>
  <key>KeepAlive</key>
  <true/>
  <key>ThrottleInterval</key>
  <integer>10</integer>
  <key>ProcessType</key>
  <string>Standard</string>
  <key>StandardOutPath</key>
  <string>${xml(log)}</string>
  <key>StandardErrorPath</key>
  <string>${xml(log)}</string>
</dict>
</plist>
`;
}

/** The scripts copied beside the installed build, so that the deploy agent does not depend on what the checkout has checked out. */
export const DEPLOY_SCRIPTS = ['deploy.mjs', 'deploying.mjs', 'installing.mjs', 'serving.mjs', 'versioning.mjs'];
