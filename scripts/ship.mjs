// Takes a finished branch to a pull request and, with --merge, into main.
// Usage and rules: docs/verification.md
import { execFileSync, spawnSync } from 'node:child_process';
import { readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { parseArgs } from 'node:util';
import { nextVersion } from './versioning.mjs';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const { values: options } = parseArgs({
  options: { title: { type: 'string' }, 'body-file': { type: 'string' }, merge: { type: 'boolean', default: false } },
});

const read = (command, ...args) => execFileSync(command, args, { cwd: root, encoding: 'utf8' }).trim();
const run = (command, ...args) => spawnSync(command, args, { cwd: root, stdio: 'inherit' }).status === 0;
const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));
const fail = (message) => {
  console.error(`ship: ${message}`);
  process.exit(1);
};
const must = (message, command, ...args) => run(command, ...args) || fail(message);

const branch = read('git', 'branch', '--show-current');
if (!branch || branch === 'main') fail('switch to a branch first.');
if (read('git', 'status', '--porcelain')) fail('commit or stash your changes first.');

const findPullRequest = () => JSON.parse(read('gh', 'pr', 'list', '--head', branch, '--state', 'open', '--json', 'number'))[0]?.number;
let pullRequest = findPullRequest();
if (!pullRequest && !(options.title && options['body-file'])) {
  fail('a new pull request needs --title and --body-file (follow .github/pull_request_template.md).');
}

must('could not fetch.', 'git', 'fetch', '--quiet', 'origin');
if (!run('git', 'rebase', '--quiet', 'origin/main')) {
  run('git', 'rebase', '--abort');
  fail('the branch conflicts with main. Run git rebase origin/main, resolve it, and ship again.');
}

const commits = read('git', 'rev-list', '--no-merges', 'origin/main..HEAD').split('\n').filter(Boolean);
if (commits.length === 0) fail('the branch has no commits that main lacks.');
const unsigned = commits.filter((commit) => !/^Signed-off-by: /m.test(read('git', 'show', '-s', '--format=%B', commit)));
if (unsigned.length > 0) fail(`these commits are not signed off (git rebase --signoff origin/main): ${unsigned.join(' ')}`);

// Every change raises the version (L2-087). Done after the rebase, so that two branches never ship the same one.
const versionFile = join(root, 'VERSION');
const mainVersion = spawnSync('git', ['show', 'origin/main:VERSION'], { cwd: root, encoding: 'utf8' }).stdout ?? '';
const ownVersion = readFileSync(versionFile, 'utf8').trim();
const version = nextVersion(mainVersion, ownVersion);
if (version !== ownVersion) {
  writeFileSync(versionFile, `${version}\n`);
  must('could not commit the version.', 'git', 'commit', '--quiet', '--signoff', '-m', `Version ${version}`, '--', 'VERSION');
  console.log(`ship: VERSION is now ${version}.`);
}

must('verification failed.', process.execPath, join(root, 'scripts/verify.mjs'), '--changed');

const head = read('git', 'rev-parse', 'HEAD');
must('could not push.', 'git', 'push', '--quiet', '--force-with-lease', '--set-upstream', 'origin', branch);
if (!pullRequest) {
  must('could not open the pull request.', 'gh', 'pr', 'create', '--base', 'main', '--head', branch, '--title', options.title, '--body-file', options['body-file']);
  pullRequest = findPullRequest();
}
if (!options.merge) process.exit(0);

// Find the run for this exact commit, so that an earlier run's result is never mistaken for it.
let ci;
for (let attempt = 0; attempt < 30 && !ci; attempt++) {
  await sleep(2000);
  [ci] = JSON.parse(read('gh', 'run', 'list', '--workflow', 'ci.yml', '--event', 'pull_request', '--commit', head, '--json', 'databaseId'));
}
if (!ci) fail(`CI did not start for ${head}.`);
must('CI failed. Read it with gh run view --log-failed.', 'gh', 'run', 'watch', String(ci.databaseId), '--exit-status', '--interval', '3');

// Not --delete-branch: it checks out main, which fails when another worktree has main checked out.
must('could not merge.', 'gh', 'pr', 'merge', String(pullRequest), '--merge', '--match-head-commit', head);
run('git', 'push', '--quiet', 'origin', '--delete', branch);
// The fetch moves origin/main here, which a Fonti installed with deploy-on-push watches for (L2-088).
run('git', 'fetch', '--quiet', 'origin');
console.log(`Merged #${pullRequest}. Start the next change with: git fetch && git switch -c <branch> origin/main`);
