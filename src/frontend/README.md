# Fonti web interface

The Angular workspace behind `fonti serve`. Layout and rules are in [AGENTS.md](../../AGENTS.md).

| Command | What it does |
|---|---|
| `npm ci` | Install the dependencies |
| `npm start` | Serve the app on http://localhost:4200 |
| `npm run build` | Build the app into `dist/fonti` |
| `npm run lint` | Lint every project, including the library import rules |
| `npm run e2e` | Run the Playwright tests against `ng serve`, with the API faked by `page.route` |

- `projects/fonti` is the shell: `app.config.ts`, `app.routes.ts` and one lazy route per feature library.
- `projects/api` is the only code that calls the API. `projects/components` holds the design-system components.
- Feature libraries (`dashboard`, `sources`, `jobs`, `campaigns`, `profiles`, `settings`) import only `@fonti/api` and `@fonti/components`. ESLint enforces it.
- Playwright: page objects in `e2e/pages`, tests in `e2e/tests`, the fake API in `e2e/fixtures/api.ts`. Any API request a test has not faked fails the test.
