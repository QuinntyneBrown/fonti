// Acceptance Test
// Traces to: L2-057, L2-051
// Description: when the page loses touch with fonti serve a banner says so and it keeps retrying;
// when it is back the page says so and shows the latest; when fonti serve stops the banner says
// how to start it again.

import { expect, test } from '../fixtures/api';
import { DashboardPage } from '../pages/dashboard.page';

/** RETRY_AFTER_MS in @fonti/api: how long a lost connection waits before it tries again. */
const RETRY_AFTER_MS = 2000;

// The page retries on a timer. The tests move the page's clock rather than wait for it.
test.beforeEach(async ({ page }) => {
  await page.clock.install();
});

test('a dropped connection says so, retries and reconnects', async ({ page, api }) => {
  const dashboard = new DashboardPage(page);
  await dashboard.open();
  await expect(dashboard.heading).toHaveText('Dashboard');
  await expect.poll(() => api.sent('GET', '/api/dashboard').length).toBe(1);

  await api.disconnect();

  const banner = page.getByRole('status').filter({ hasText: 'Lost connection to Fonti. Retrying…' });
  await expect(banner).toBeVisible();
  await page.clock.runFor(RETRY_AFTER_MS);
  await expect(page.getByRole('status').filter({ hasText: 'Reconnected' })).toBeVisible();
  await expect(banner).toBeHidden();
  await expect.poll(() => api.sent('GET', '/api/dashboard').length).toBe(2);
});

test('it keeps retrying while Fonti does not answer, and Retry now tries at once', async ({ page, api }) => {
  const dashboard = new DashboardPage(page);
  await dashboard.open();
  await expect(dashboard.heading).toHaveText('Dashboard');
  api.fail('GET', '/api/session');

  await api.disconnect();
  await expect(page.getByRole('status').filter({ hasText: 'Lost connection to Fonti. Retrying…' })).toBeVisible();
  await page.clock.runFor(RETRY_AFTER_MS);
  await expect.poll(() => api.sent('GET', '/api/session').length).toBe(2);
  await page.clock.runFor(RETRY_AFTER_MS);
  await expect.poll(() => api.sent('GET', '/api/session').length).toBe(3);
  await expect(page.getByRole('status').filter({ hasText: 'Lost connection to Fonti. Retrying…' })).toBeVisible();

  api.json('GET', '/api/session', { address: '127.0.0.1:4590', version: '0.1.0' });
  await page.getByRole('button', { name: 'Retry now' }).click();

  await expect(page.getByRole('status').filter({ hasText: 'Reconnected' })).toBeVisible();
});

test('stopping fonti serve says so, then says how to start it again', async ({ page, api }) => {
  const dashboard = new DashboardPage(page);
  await dashboard.open();
  await expect(dashboard.heading).toHaveText('Dashboard');
  api.fail('GET', '/api/session');

  await api.push('stopping', {});
  await expect(page.getByRole('status').filter({ hasText: 'Fonti is stopping' })).toBeVisible();
  await api.disconnect();

  const stopped = page.getByRole('alert').filter({ hasText: 'Fonti has stopped' });
  await expect(stopped).toBeVisible();
  await expect(stopped).toContainText('Run fonti serve in your terminal to start it again.');
});
