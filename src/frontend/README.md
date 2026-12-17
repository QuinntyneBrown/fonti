# Fonti web interface

The Angular workspace behind `fonti serve`. Layout and rules are in [AGENTS.md](../../AGENTS.md).

| Command | What it does |
|---|---|
| `npm ci` | Install the dependencies |
| `npm start` | Serve the app on http://localhost:4200 |
| `npm run build` | Build the app into `dist/fonti` |
| `npm run lint` | Lint every project and the tests, including the library import rules |
| `npm run e2e` | Build the app, then run the Playwright tests against the build, with no server and the API faked |
| `npm run e2e:built` | Run the Playwright tests against the last build |

- `projects/fonti` is the shell: `app.config.ts`, `app.routes.ts` and one lazy route per feature library.
- `projects/api` is the only code that calls the API. `projects/components` holds the design-system components.
- Feature libraries (`dashboard`, `sources`, `jobs`, `campaigns`, `profiles`, `settings`) import only `@fonti/api` and `@fonti/components`. ESLint enforces it.
- Playwright: page objects in `e2e/pages`, tests in `e2e/tests`, the fake API in `e2e/fixtures/api.ts`, and the built app served by `e2e/fixtures/app.ts`. Rules are in [verification.md](../../docs/verification.md). Any API request a test has not faked fails the test.
