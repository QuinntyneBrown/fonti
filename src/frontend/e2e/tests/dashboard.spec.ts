// Acceptance Test
// Traces to: L2-053, L2-057
// Description: the dashboard shows sources by state, running jobs, campaign progress, events
// written today and the last 10 runs; an empty catalog offers to start a campaign; a job that
// finishes shows on the open dashboard within 2 seconds, without a reload.

import { expect, test } from '../fixtures/api';
import { BUSY } from '../fixtures/dashboard';
import { DashboardPage } from '../pages/dashboard.page';

test('the dashboard shows counts, running jobs, campaign progress and the last 10 runs', async ({ page, api }) => {
  api.json('GET', '/api/dashboard', BUSY);
  const dashboard = new DashboardPage(page);

  await dashboard.open();

  await expect(dashboard.heading).toHaveText('Dashboard');
  await expect(dashboard.subtitle).toHaveText('Thu Dec 17, 2026 · 1 campaign running · 2 jobs running · 5 queued');
  await expect(dashboard.stat('Sources')).toContainText('148');
  await expect(dashboard.stat('Sources')).toContainText('89 approved · 21 to review');
  await expect(dashboard.stat('Need attention')).toContainText('7');
  await expect(dashboard.stat('Jobs')).toContainText('running · 5 queued');
  await expect(dashboard.stat('Events written today')).toContainText('1,284');
  await expect(dashboard.stat('Events written today')).toContainText('9,412 this campaign');
  await expect(dashboard.campaign.getByRole('link', { name: 'Pregnancy and the early years in the GTA' })).toHaveAttribute(
    'href',
    '/campaigns/cmp_0001',
  );
  await expect(dashboard.campaign.getByRole('progressbar')).toHaveAttribute('aria-valuenow', '34.8');
  await expect(dashboard.campaign).toContainText('Now: Prenatal classes · Brampton · 233 candidates · 96 approved by rule');
  await expect(dashboard.runs()).toHaveCount(10);
  await expect(dashboard.runs().first()).toContainText('Mississauga Library · events');
  await expect(dashboard.runs().first()).toContainText('run_4822 · src_0006');
  await expect(dashboard.runs().first()).toContainText('Running');
  await expect(dashboard.runs().nth(1)).toContainText('Failed');
  await expect(dashboard.runs().nth(1)).toContainText('The page answered 500 three times.');
  await expect(dashboard.lastRuns.getByRole('link', { name: 'All jobs' })).toHaveAttribute('href', '/jobs');
});

test('what needs the owner links to the sources that need attention and those awaiting review', async ({ page, api }) => {
  api.json('GET', '/api/dashboard', BUSY);
  const dashboard = new DashboardPage(page);

  await dashboard.open();

  await expect(dashboard.needsYou.getByRole('link', { name: '7 sources need attention' })).toHaveAttribute(
    'href',
    '/sources?tab=attention',
  );
  await expect(dashboard.needsYou.getByRole('link', { name: '21 sources awaiting review' })).toHaveAttribute(
    'href',
    '/sources?tab=review',
  );
  await dashboard.needsYou.getByRole('button', { name: /^Review/ }).click();
  await expect(page).toHaveURL('/sources?tab=review');
});

test('an empty catalog says there are no sources yet and offers to start a campaign', async ({ page }) => {
  const dashboard = new DashboardPage(page);

  await dashboard.open();

  await expect(page.getByRole('heading', { name: 'No sources yet.' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Start a campaign' })).toHaveAttribute('href', '/campaigns');
  await expect(page.getByRole('link', { name: 'Check settings first' })).toHaveAttribute('href', '/settings');
});

test('a dashboard that cannot load says so and tries again', async ({ page, api }) => {
  api.json('GET', '/api/dashboard', { title: 'Fonti hit an error' }, 500);
  const dashboard = new DashboardPage(page);
  await dashboard.open();
  await expect(page.getByRole('heading', { name: 'Couldn’t load the dashboard.' })).toBeVisible();

  api.json('GET', '/api/dashboard', BUSY);
  await page.getByRole('button', { name: 'Try again' }).click();

  await expect(dashboard.runs()).toHaveCount(10);
});

test('a job that finishes shows on the open dashboard within 2 seconds', async ({ page, api }) => {
  api.json('GET', '/api/dashboard', BUSY);
  const dashboard = new DashboardPage(page);
  await dashboard.open();
  await expect(dashboard.runs().first()).toContainText('Running');

  const [first, ...rest] = BUSY.lastRuns;
  api.json('GET', '/api/dashboard', {
    ...BUSY,
    jobsRunning: 1,
    eventsToday: 1296,
    lastRuns: [{ ...first, result: 'succeeded', endedAt: new Date().toISOString() }, ...rest],
  });
  await api.push('job', {});

  await expect(dashboard.runs().first()).toContainText('Succeeded', { timeout: 2000 });
  await expect(dashboard.stat('Events written today')).toContainText('1,296', { timeout: 2000 });
});
