import { defineConfig, devices } from '@playwright/test';
import { APP_ORIGIN } from './fixtures/app';

// No web server and no backend: fixtures/app.ts answers every request from the build output, and
// fixtures/api.ts fakes the API. `npm run e2e` builds first; `npm run e2e:built` does not.
export default defineConfig({
  testDir: './tests',
  outputDir: './test-results',
  fullyParallel: true,
  workers: process.env['CI'] ? '100%' : '50%',
  forbidOnly: !!process.env['CI'],
  // Nothing here depends on a network, so a test that needs a retry is a bug. Fail fast and show it.
  retries: 0,
  timeout: 10_000,
  expect: { timeout: 3_000 },
  globalTimeout: 60_000,
  reporter: process.env['CI'] ? [['github'], ['line']] : 'line',
  use: {
    baseURL: APP_ORIGIN,
    // Kept only when a test fails, so that a failure seen once can still be explained.
    trace: 'retain-on-failure',
  },
  projects: [
    {
      name: 'chromium',
      use: {
        ...devices['Desktop Chrome'],
        launchOptions: process.env['PLAYWRIGHT_CHROMIUM_PATH']
          ? { executablePath: process.env['PLAYWRIGHT_CHROMIUM_PATH'] }
          : {},
      },
    },
  ],
});
