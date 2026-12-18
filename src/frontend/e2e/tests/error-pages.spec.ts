// Acceptance Test
// Traces to: L2-058, L2-052
// Description: an address with no page says so and points back to its section; an error in the API
// shows its reference and where the log is; no page needs inline script or style beyond the policy.

import { expect, test } from '../fixtures/api';
import { ShellPage } from '../pages/shell.page';

test('an address with no page says so and points to its section', async ({ page }) => {
  const shell = new ShellPage(page);

  await shell.open('/sources/src_0001/history');

  await expect(shell.heading).toHaveText('Page not found');
  await expect(page.getByText('Nothing lives at /sources/src_0001/history')).toBeVisible();
  await expect(page.getByRole('link', { name: 'Go to sources' })).toHaveAttribute('href', '/sources');
  await expect(page).toHaveTitle('Page not found · Fonti');
});

test('an address outside every section points to the dashboard', async ({ page }) => {
  const shell = new ShellPage(page);

  await shell.open('/nowhere');

  await expect(page.getByRole('link', { name: 'Go to the dashboard' })).toHaveAttribute('href', '/');
});

test('an error in the API shows its reference and the log', async ({ page, api }) => {
  api.json('GET', '/api/session', { title: 'Fonti hit an error', status: 500, reference: 'F-500-7c2e', log: '~/.fonti/logs/fonti-2026-12-17.log' }, 500);
  const shell = new ShellPage(page);

  await shell.open('/');

  await expect(shell.heading).toHaveText('Something went wrong');
  await expect(page.getByText('Error reference F-500-7c2e')).toBeVisible();
  await expect(page.getByText('Details are in today’s log at ~/.fonti/logs/fonti-2026-12-17.log.')).toBeVisible();
  await expect(page.getByRole('button', { name: 'Reload' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Go to the dashboard' })).toBeVisible();
});

test('no screen breaks the Content Security Policy', async ({ page }) => {
  const violations: string[] = [];
  await page.exposeFunction('reportViolation', (what: string) => violations.push(what));
  await page.addInitScript(() =>
    document.addEventListener('securitypolicyviolation', (event) =>
      (window as unknown as { reportViolation(what: string): void }).reportViolation(`${event.violatedDirective} ${event.blockedURI}`),
    ),
  );
  const shell = new ShellPage(page);

  for (const path of ['/', '/sources', '/jobs', '/campaigns', '/profiles', '/settings', '/nowhere', '/sign-in']) {
    await shell.open(path);
    await expect(shell.heading).toBeVisible();
  }

  expect(violations).toEqual([]);
});
