# Verification and the git workflow

One command checks a change, locally and in CI, in under two minutes. One command takes it to `main`.

```sh
node scripts/verify.mjs             # everything
node scripts/verify.mjs --changed   # only the areas that differ from origin/main
node scripts/verify.mjs frontend    # or: backend
```

`verify` runs the backend build and tests beside the frontend lint and build, then the Playwright tests. With the backend it runs the scripts' own tests in `scripts/test`, which take a second. It prints one line per step, and a step's output only if it fails. It stops and fails at 120 seconds. Installing npm packages and the browser, which a fresh clone needs, is not counted. If a change makes it too slow, make the change faster: do not raise the budget, and do not split the check.

CI runs the same file, so a change that passes here passes there. Add a check to `scripts/verify.mjs`, never to `ci.yml` alone. CI does not check out `docs/videos`, because the films are large. Nothing that is built or tested may read from it. CI splits the browser tests across six machines, `--shard=1/6` to `--shard=6/6`, because they are its slowest step. The third was added when the axe checks on every screen came in. The fourth was added with the Tags screens: the first part holds every axe check, and on a slow machine it passed Playwright's one-minute limit. The fifth and sixth were added when the third part reached that limit with no failing test in two runs of four. With five, the three tests of `performance.spec.ts` were the first of the third part, and failed twice in two runs: they time a page against one second, and took 1.0 to 1.4 seconds while every worker was still starting its browser. With six they run in the middle of a part. Playwright cuts the list of tests into equal parts in order, so when you add tests or a shard, run `npx playwright test --config e2e/playwright.config.ts --list --shard=N/M` in `src/frontend` and check that no part starts with them. Each machine has the same two-minute limit, and Playwright's own one-minute limit for the run. If a part gets close to either, add another shard to the matrix in `ci.yml`. Never raise a limit.

## While you work

| To run | Use |
|---|---|
| One browser test file | `npm run build && npm run e2e:built -- sources.spec.ts` in `src/frontend` |
| Browser tests again, with no change to the app | `npm run e2e:built`, which skips the build |
| One backend class | `dotnet test tests/Fonti.Cli.Tests --filter ConfigSetTests` |

`e2e:built` tests whatever is in `dist/`. After changing the app, build first or use `npm run e2e`.

## Browser tests

There is no web server, no port and no backend. [`e2e/fixtures/app.ts`](../src/frontend/e2e/fixtures/app.ts) answers the browser's requests from the production build, and [`e2e/fixtures/api.ts`](../src/frontend/e2e/fixtures/api.ts) fakes the API. This is why worktrees can run tests at the same time without reaching each other's app.

- The fixture serves each page with the Content Security Policy that `fonti serve` sends, so a screen that needs inline script or style fails as it would for real.
- Every test starts signed in: `GET /api/session` answers with the address and version. A test of signing in, or of an error, answers it differently.
- `GET /api/dashboard` answers `EMPTY_DASHBOARD` and `GET /api/sources` answers `NO_SOURCES`, so a test that only passes through those screens need not fake them. Typed fake sources are in `fixtures/sources.ts`.
- `/api/hub` is answered by the fixture over Playwright's `routeWebSocket`, which speaks SignalR's handshake and pings. `api.push('job', {})` sends a change, as `fonti serve` does when it sees one, `api.push('stopping', {})` says it is stopping, and `api.disconnect()` drops the connection. Both wait until the page has connected. A screen that shows live data reloads on `push`.
- Import `test` and `expect` from `../fixtures/api`, never from `@playwright/test`. Lint enforces it.
- Fake every API request the screen makes: `api.json('GET', '/api/sources', [...])`. A request that is not faked, or that goes to any other address, fails the test.
- Test behaviour: what a person sees and does. Find elements by role, label or text. Do not assert on CSS classes, component internals or signals.
- Wait with `expect(locator)`. `waitForTimeout` fails lint, and so do `test.only`, `test.skip` and `test.fixme`.
- Tests run in parallel and are never retried. Each must pass alone and in any order. One that passes only sometimes is a bug.
- A failed test keeps a trace in `e2e/test-results`. In CI it is a `playwright-traces-N` artifact of the run, one for each part. Open it with `npx playwright show-trace <trace.zip>` to see each step, request and screenshot. Fix the cause: do not raise a timeout or add a wait.

### Testing a screen

Each screen has a page object in `e2e/pages/<screen>.page.ts`, which finds things the way a person does, and a spec in `e2e/tests/<screen>.spec.ts` that names the L2 criteria it covers. Type fake data with the DTOs from `@fonti/api`: `import type { SourceDto } from '@fonti/api'`.

| To test | Use |
|---|---|
| Data on the screen | `api.json('GET', '/api/sources', [...])` before `page.goto` |
| An error, or not signed in | `api.json('GET', '/api/sources', { title: 'Broken' }, 500)`, or `401` |
| A loading state | `const release = api.hold('GET', '/api/sources', [...])`, check the loading state, then `release()` |
| What an action sent | `await expect.poll(() => api.sent('POST', '/api/sources/src_0001/approve')).toHaveLength(1)`. Each entry has `query` and `body` |
| A filter in the address | `api.sent('GET', '/api/sources')[0].query.get('state')` |
| A live update (L2-057) | `await api.push('source', { id: 'src_0001', state: 'Approved' })` |
| Losing the connection | `await api.disconnect()` |
| A retry, delay or anything else on a timer | `await page.clock.install({ time: new Date('2026-12-17T10:00:00') })` before `page.goto`, then `await page.clock.pauseAt(new Date('2026-12-17T10:00:05'))`. The clock runs in real time until it is paused. Then `await page.clock.runFor(2_000)` moves the page's time on at once. Never wait for real time: CI is slower than your computer, and a 2-second retry can use up a 10-second test |

`push` and `disconnect` drive `/api/hub` through `page.routeWebSocket`, so no server runs. The app must connect with WebSockets and no negotiation, as `LiveUpdates` does.

## Why the tests take turns

`verify.mjs` builds the backend and the frontend side by side, then runs their tests one after the other. Each test run uses every core. Run together on a busy computer, the browser tests timed out at random, in 1 run of 4. Taking turns adds a few seconds and removes those failures. Keep it that way. If a browser test still fails only when the computer is busy, it is waiting for something it should not: see "Testing a screen".

## Building the backend

`dotnet build` copies the built interface from `src/frontend/dist` into `wwwroot` beside the `fonti` command, so that `fonti serve` can host it. `verify.mjs` builds with `-p:FontiWithoutInterface=true` instead. No backend test needs the interface, and the frontend build rewrites `dist` at the same time, so copying it would fail the build at random. To try `fonti serve` by hand, build the frontend first, then run `dotnet build` without that property.

## Backend tests

No test runs a database engine, not even SQLite in memory. No test uses the network, reads the real time or waits for it to pass. [`tests/BannedSymbols.txt`](../tests/BannedSymbols.txt) makes breaking these rules a build error. Do not suppress it: use one of these instead.

| The code under test uses | In the test, use |
|---|---|
| `IDbContextFactory<CatalogContext>` with LINQ | `new FakeCatalog()`, from `tests/Fonti.Testing`. One instance stands for one `fonti.db` across several runs |
| SQL of its own, such as `ExecuteSqlAsync` or `ExecuteUpdateAsync` | Nothing: the fake cannot run it. Put it behind a port, as `IRobotsStore` is, keep the class free of decisions, and fake the port |
| Migrations | `FakeCatalogDatabase` |
| A `fonti` command | `CliRunner.Run(home, ...)`. Seed and check through its fakes: `home.Catalog`, `home.Sites`, `home.Model` and `home.Clock` |
| `IPoliteHttpClient` | `FakeSites`: `sites.Has(url, body)`. `Visits` lists what was requested |
| `ILanguageModel` | `FakeLanguageModel`: `model.Finds(url)` sets what a search returns |
| `HttpClient` itself | A fake `HttpMessageHandler`, such as `FakeWeb` |
| `fonti serve`, or the web host in `Fonti.Api` | An in-memory `TestServer`: `home.Server` in CLI tests, which records the addresses it was told to listen on and can act as a busy port, and `WebHost` in API tests. `home.Browser` records the link instead of opening a browser |
| The time | `MovableClock`. It stands still until the test calls `Advance`, so assert the exact time. Its local zone is Toronto on every computer |
| A pause between requests | `FakeClock`, which moves on by itself when Fonti pauses |

- Test behaviour through a command, a handler or a port. Do not test a private helper on its own: cover it through what uses it.
- Files are allowed, in a temporary folder of the test's own.
- Tests pass on Windows, macOS and Linux. CI runs Linux only, so `verify` on your own computer is the check for the others. Compare JSON by parsing it, never as text: line endings and indenting differ.
- Test projects need only their project reference. `tests/Directory.Build.props` gives them xUnit and the analyzer.

### Keeping them fast

The backend's share of the two minutes is its build, about 30 seconds in CI, and its tests. Each test project runs in a process of its own, several at the same time, and the machine in CI has four cores. So the tests take as long as the work they give the processor, and about a third of that is each process compiling the code it runs for the first time.

- `dotnet test` starts as many test projects at once as the computer has cores, four in CI, in the order `src/backend/Fonti.sln` lists them, and starts the next when one ends. So the solution lists the test projects from the longest to the shortest: `Fonti.Cli.Tests`, `Fonti.Cli.Memory.Tests` and `Fonti.Api.Tests` start first. Keep that order when adding a project.
- To see where the time goes, run `dotnet test src/backend/Fonti.sln --no-build --logger "console;verbosity=normal"`, which prints each test's time. Measure a change on a quiet computer, or by the `backend test` line of the CI run: other work on the same computer can double a time.
- A test that measures the memory of its process goes in `tests/Fonti.Cli.Memory.Tests`, and nowhere else. That project's tests run one at a time, in the collection `MeasuredAlone`, in a process that holds no other test, beside the other projects. In a project with other tests, they would run alone after all of them, and every second of theirs would be a second of the whole run.
- Set a large test up with as little as it needs. `LargeSourceTests` records and tests its adapter on two items, and only the job it measures reads 100,000. A test needs that many only where the requirement names the number.
- Moving a `MovableClock` costs what the code does on the way. A waiting campaign saves a check-in every 5 seconds, so 14 hours of waiting is 10,000 saves. Start the clock near the moment the test is about, and move it no further than the behaviour needs.

Fakes have a limit: no test proves that SQLite accepts a migration or a store's own SQL. EF Core checks that the migrations match the model, without a database. After adding a migration or SQL, run the command once by hand with `FONTI_HOME` set to an empty folder.

## Git workflow

1. Work in your own worktree, so that agents never share a checkout:

   ```sh
   git fetch
   git worktree add ../fonti-<change> -b <change> origin/main
   ```

2. Keep the branch to one change and merge it soon. Sign off commits with `git commit -s`.
3. Write the pull request's description, from the [template](../.github/pull_request_template.md), in a file outside the repository. Then ship:

   ```sh
   node scripts/ship.mjs --title "Add the CSV adapter" --body-file <file>
   ```

   `ship` rebases on `origin/main`, checks the sign-offs, raises `VERSION` and commits it if the branch has not raised it (L2-087), verifies what changed, pushes, and opens the pull request. Do not raise `VERSION` yourself unless the change needs a minor or major step: two branches that raise it by hand conflict. Run it again after more commits; the title and file are then not needed.
4. With `--merge`, it also waits for CI on that exact commit, merges, deletes the remote branch, and fetches, so that a Fonti installed on this Mac deploys the merge (L2-088). Use it only if you maintain the repository, or a maintainer told you to merge.
5. Remove the worktree: `git worktree remove ../fonti-<change>`.

If `ship` reports a conflict, it has left your branch as it was. Run `git rebase origin/main`, resolve it, and ship again.

CI verifies a branch through its pull request, and `main` after each merge. Pushing a branch without a pull request runs nothing.
