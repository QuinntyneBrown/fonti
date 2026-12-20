// Acceptance Test
// Traces to: L2-054, L2-016, L2-034, L2-050
// Description: the Jobs screen lists runs newest first by result, source and topic with the queue, runs a
// source or every due source, cancels a running job after asking, and opens a run with its record,
// stats, first events, reasons left out, details, log and file; a failed run offers Retry.

import { expect, test } from '../fixtures/api';
import { FAILED, RUNNING, SUCCEEDED, jobs, run, runDetails } from '../fixtures/jobs';
import { LIBRARY, PEEL, details } from '../fixtures/sources';
import { JobsPage } from '../pages/jobs.page';
import { SourcesPage } from '../pages/sources.page';

const QUEUED = { sourceId: 'src_0009', name: 'EarlyON Peel · calendar', host: 'earlyonpeel.example', queuedAt: new Date().toISOString() };

test('the Jobs screen lists the queue and the runs, newest first, with what each did', async ({ page, api }) => {
  api.json('GET', '/api/jobs', jobs([RUNNING, SUCCEEDED, FAILED], { queued: [QUEUED], counts: { all: 3, running: 1, queued: 1, succeeded: 1, failed: 1, cancelled: 0 } }));
  const screen = new JobsPage(page);

  await screen.open();

  await expect(screen.heading).toHaveText('Jobs');
  await expect(screen.subtitle).toHaveText('1 running · 1 queued · 1,284 events written today');
  await expect(screen.rows()).toHaveCount(4);
  const queued = screen.row('EarlyON Peel · calendar');
  await expect(queued).toContainText('Queued');
  await expect(queued.getByRole('button', { name: 'Queued EarlyON Peel · calendar' })).toBeDisabled();
  await expect(screen.row('City of Mississauga · drop-in programs').getByRole('button', { name: 'Cancel City of Mississauga · drop-in programs' })).toBeEnabled();
  const succeeded = screen.row('Mississauga Library · events');
  await expect(succeeded).toContainText('Succeeded');
  await expect(succeeded).toContainText('12 events written');
  await expect(succeeded).toContainText('31 left out');
  await expect(succeeded).toContainText('Took 38 s');
  await expect(succeeded.getByRole('link', { name: 'Open Mississauga Library · events' })).toHaveAttribute('href', '/jobs/run_4821');
  const failed = screen.row('Peel Public Health · prenatal classes');
  await expect(failed).toContainText('Returned no items');
  await expect(failed).toContainText('run_4818 · src_0004');
  await expect(failed.getByRole('button', { name: 'Retry Peel Public Health · prenatal classes' })).toBeVisible();
});


test('a topic lists only the runs of its sources and stays in the address', async ({ page, api }) => {
  api.json('GET', '/api/jobs', jobs([RUNNING, SUCCEEDED, FAILED]));
  const screen = new JobsPage(page);
  await screen.open();
  await expect(screen.rows()).toHaveCount(3);
  await expect(screen.menu('Topic').getByRole('option')).toHaveText(['All', 'Pregnancy and the early years in the GTA', 'Seniors programs in Peel']);

  api.json('GET', '/api/jobs', jobs([SUCCEEDED], { counts: { all: 1, running: 0, queued: 0, succeeded: 1, failed: 0, cancelled: 0 } }));
  await screen.menu('Topic').selectOption({ label: 'Seniors programs in Peel' });

  await expect(page).toHaveURL('/jobs?topic=peel-seniors');
  await expect(screen.rows()).toHaveCount(1);
  await expect(screen.tab('All')).toContainText('1');
  expect(api.sent('GET', '/api/jobs').at(-1)?.query.get('topic')).toBe('peel-seniors');

  api.json('GET', '/api/jobs', jobs([RUNNING, SUCCEEDED, FAILED]));
  await screen.list.getByRole('button', { name: 'Clear filters' }).click();
  await expect(page).toHaveURL('/jobs');
  await expect(screen.rows()).toHaveCount(3);
});
test('the result tabs and the search ask for the runs they show, and say when none match', async ({ page, api }) => {
  api.json('GET', '/api/jobs', jobs([RUNNING, SUCCEEDED, FAILED]));
  const screen = new JobsPage(page);
  await screen.open();
  await expect(screen.rows()).toHaveCount(3);

  api.json('GET', '/api/jobs', jobs([FAILED]));
  await screen.tab('Failed').click();
  await expect(screen.rows()).toHaveCount(1);
  await expect(screen.tab('Failed')).toHaveAttribute('aria-pressed', 'true');
  await expect(page).toHaveURL(/result=failed/);
  expect(api.sent('GET', '/api/jobs').at(-1)!.query.get('result')).toBe('failed');

  api.json('GET', '/api/jobs', jobs([], { matching: 0 }));
  await screen.search.fill('Ajax');
  await expect(screen.list.getByText('No runs match “Ajax”.')).toBeVisible();
  await expect.poll(() => api.sent('GET', '/api/jobs').at(-1)!.query.get('search')).toBe('Ajax');
});

test('Run now on a source queues it, shows Queued and then Running, and disables the button meanwhile', async ({ page, api }) => {
  api.json('GET', '/api/sources', { counts: {}, matching: 1, page: 1, pages: 1, rows: [LIBRARY], needAttention: [] });
  api.json('GET', '/api/sources/src_0001', details(LIBRARY));
  api.json('POST', '/api/sources/src_0001/run', { queued: 1 }, 202);
  const sources = new SourcesPage(page);
  await sources.open('/sources/src_0001');
  await expect(sources.drawer.getByRole('button', { name: 'Run now' })).toBeEnabled();

  api.json('GET', '/api/sources/src_0001', details({ ...LIBRARY, queued: true }));
  await sources.drawer.getByRole('button', { name: 'Run now' }).click();

  await expect(page.getByRole('status').getByText('Queued Mississauga Library · events. It starts when a slot is free.')).toBeVisible();
  await expect(sources.drawer.getByRole('button', { name: 'Queued' })).toBeDisabled();
  expect(api.sent('POST', '/api/sources/src_0001/run')[0].body).toEqual({ clear: false });

  api.json('GET', '/api/sources/src_0001', details({ ...LIBRARY, lastResult: 'running' }));
  await api.push('job', {});
  await expect(sources.drawer.getByRole('button', { name: 'Running' })).toBeDisabled();
});

test('a source that cannot run says why, and Clear and retry queues one that needs attention', async ({ page, api }) => {
  api.json('GET', '/api/sources', { counts: {}, matching: 1, page: 1, pages: 1, rows: [PEEL], needAttention: [] });
  api.json('GET', '/api/sources/src_0004', details(PEEL));
  api.json('POST', '/api/sources/src_0004/run', { title: 'Test the adapter first: fonti adapter test src_0004.' }, 400);
  const sources = new SourcesPage(page);
  await sources.open('/sources/src_0004');

  await sources.drawer.getByRole('button', { name: 'Clear and retry' }).click();
  await expect(page.getByRole('status').getByText('Couldn’t queue it. Test the adapter first: fonti adapter test src_0004.')).toBeVisible();

  api.json('POST', '/api/sources/src_0004/run', { queued: 1 }, 202);
  await sources.drawer.getByRole('button', { name: 'Clear and retry' }).click();
  await expect(page.getByRole('status').getByText('Queued Peel Public Health · prenatal classes. It starts when a slot is free.')).toBeVisible();
  expect(api.sent('POST', '/api/sources/src_0004/run').at(-1)!.body).toEqual({ clear: true });
});

test('Run all due lists what is due and what is skipped, then queues them', async ({ page, api }) => {
  // At noon, so that an hour ago is still today: in the first hour of the day it read "due yesterday".
  const now = new Date('2026-12-17T12:00:00').getTime();
  await page.clock.install({ time: now });
  api.json('GET', '/api/jobs', jobs([SUCCEEDED]));
  api.json('GET', '/api/jobs/due', {
    due: [
      { id: 'src_0002', name: 'Toronto Public Library · programs', host: 'tpl.example', dueAt: new Date(now - 3_600_000).toISOString() },
      { id: 'src_0010', name: 'Brampton Library · events', host: 'bramptonlibrary.example', dueAt: new Date(now - 20 * 60_000).toISOString() },
    ],
    skipped: 1,
  });
  api.fail('POST', '/api/jobs/due');
  const screen = new JobsPage(page);
  await screen.open();

  await page.getByRole('button', { name: 'Run all due' }).click();
  const dialog = screen.dialog('Run 2 due sources now?');
  await expect(dialog).toContainText('They join the queue. Up to 4 run at once, one per site.');
  await expect(dialog).toContainText('Toronto Public Library · programs');
  await expect(dialog).toContainText('tpl.example · due 1 h ago');
  await expect(dialog).toContainText('1 source that needs attention is skipped.');

  await dialog.getByRole('button', { name: 'Run 2 now' }).click();
  await expect(dialog.getByRole('alert')).toContainText('Couldn’t queue them.');

  api.json('POST', '/api/jobs/due', { queued: 2 }, 202);
  await dialog.getByRole('button', { name: 'Try again' }).click();
  await expect(dialog).toBeHidden();
  await expect(screen.toast('Queued 2 sources. They start when a slot is free.')).toBeVisible();
});

test('Cancel asks first, then stops the run, which shows Cancelled', async ({ page, api }) => {
  api.json('GET', '/api/jobs', jobs([RUNNING, SUCCEEDED]));
  const screen = new JobsPage(page);
  await screen.open();
  const running = screen.row('City of Mississauga · drop-in programs');

  await running.getByRole('button', { name: 'Cancel City of Mississauga · drop-in programs' }).click();
  const dialog = screen.dialog('Cancel this run?');
  await expect(dialog).toContainText(
    'City of Mississauga · drop-in programs stops after its current request. No file is written and its cursor stays where the last good run left it.',
  );
  await dialog.getByRole('button', { name: 'Keep running' }).click();
  await expect(dialog).toBeHidden();
  expect(api.sent('POST', '/api/runs/run_4822/cancel')).toHaveLength(0);

  api.json('POST', '/api/runs/run_4822/cancel', { title: 'The run had already finished. Open it to see the result.' }, 409);
  await running.getByRole('button', { name: 'Cancel City of Mississauga · drop-in programs' }).click();
  await dialog.getByRole('button', { name: 'Cancel run' }).click();
  await expect(dialog.getByRole('alert')).toContainText('Couldn’t cancel it. The run had already finished. Open it to see the result.');

  api.json('POST', '/api/runs/run_4822/cancel', { id: 'run_4822' }, 202);
  api.json('GET', '/api/jobs', jobs([{ ...RUNNING, result: 'cancelled', endedAt: new Date().toISOString() }, SUCCEEDED]));
  await dialog.getByRole('button', { name: 'Try again' }).click();
  await expect(dialog).toBeHidden();
  await expect(running).toContainText('Cancelled');
  await expect(running.getByRole('link', { name: 'Open City of Mississauga · drop-in programs' })).toBeVisible();
});

test('a run shows its record, stats, first events, reasons left out, details and log, and downloads its JSON', async ({ page, api }) => {
  api.json('GET', '/api/runs/run_4821', runDetails(SUCCEEDED));
  api.json('POST', '/api/sources/src_0001/run', { queued: 1 }, 202);
  const screen = new JobsPage(page);

  await screen.open('/jobs/run_4821');

  await expect(screen.heading).toHaveText('Run run_4821');
  await expect(screen.subtitle).toContainText('Mississauga Library · events · ');
  await expect(screen.subtitle).toContainText(' · 38 s');
  await expect(page.getByRole('link', { name: 'Jobs', exact: true }).first()).toBeVisible();
  await expect(page.getByText('Succeeded', { exact: true })).toBeVisible();
  await expect(screen.stat('Events written')).toHaveText('12');
  await expect(screen.stat('Left out')).toHaveText('31');
  await expect(page.getByRole('heading', { name: 'First 2 of 12 events' })).toBeVisible();
  await expect(page.getByRole('table')).toContainText('Baby and me storytime');
  await expect(page.getByRole('table')).toContainText('No end time stated');
  const reasons = page.getByRole('region', { name: 'Why items were left out' });
  await expect(reasons).toContainText('Undated');
  await expect(reasons).toContainText('19');
  await expect(screen.fact('Run ID')).toHaveText('run_4821');
  await expect(screen.fact('Source').getByRole('link', { name: 'Mississauga Library · events' })).toHaveAttribute('href', '/sources/src_0001');
  await expect(screen.fact('Requests')).toHaveText('1');
  await expect(page.getByText('/home/me/.fonti/output/gta-pregnancy-early-years/src_0001/20261217T154112Z.json')).toBeVisible();
  const log = page.getByRole('list', { name: 'Log lines' });
  await expect(log.getByRole('listitem')).toHaveCount(2);
  await expect(log).toContainText('4 items have no start date and were left out');
  await expect(page.getByRole('link', { name: 'Download JSON' })).toHaveAttribute('href', '/api/runs/run_4821/file');

  await page.getByRole('button', { name: 'Run again' }).click();
  await expect(screen.toast('Queued Mississauga Library · events. It starts when a slot is free.')).toBeVisible();
});

test('a failed run shows its error, and Retry clears the source and queues it', async ({ page, api }) => {
  api.json('GET', '/api/runs/run_4818', runDetails(FAILED));
  api.json('POST', '/api/sources/src_0004/run', { queued: 1 }, 202);
  const screen = new JobsPage(page);

  await screen.open('/jobs/run_4818');

  await expect(page.getByRole('alert')).toContainText('Returned no items.');
  await expect(page.getByRole('link', { name: 'Download JSON' })).toHaveCount(0);
  await expect(page.getByRole('link', { name: 'Open source' })).toHaveAttribute('href', '/sources/src_0004');
  await expect(page.getByRole('list', { name: 'Log lines' })).toContainText('Returned no items');

  await page.getByRole('button', { name: 'Retry' }).click();
  await expect(screen.toast('Queued Peel Public Health · prenatal classes. It starts when a slot is free.')).toBeVisible();
  expect(api.sent('POST', '/api/sources/src_0004/run')[0].body).toEqual({ clear: true });
});

test('a running run shows its progress and can be cancelled from its page', async ({ page, api }) => {
  api.json('GET', '/api/runs/run_4822', runDetails(RUNNING));
  api.json('POST', '/api/runs/run_4822/cancel', { id: 'run_4822' }, 202);
  const screen = new JobsPage(page);
  await screen.open('/jobs/run_4822');

  await expect(page.getByRole('progressbar', { name: 'Run progress' })).toBeVisible();
  await expect(screen.subtitle).toContainText('City of Mississauga · drop-in programs · started ');

  api.json('GET', '/api/runs/run_4822', runDetails({ ...RUNNING, result: 'cancelled', endedAt: new Date().toISOString() }, { canCancel: false }));
  await page.getByRole('button', { name: 'Cancel' }).click();
  await screen.dialog('Cancel this run?').getByRole('button', { name: 'Cancel run' }).click();

  await expect(page.getByText('Cancelled by you.')).toBeVisible();
  await expect(page.getByRole('button', { name: 'Run again' })).toBeVisible();
  await expect(page.getByRole('progressbar')).toHaveCount(0);
});

test('a run that finished with nothing new says so', async ({ page, api }) => {
  const nothing = run('run_4816', 'src_0010', 'Brampton Library · events', { result: 'nothingNew', count: 0, leftOut: 0 });
  api.json('GET', '/api/runs/run_4816', runDetails(nothing));
  const screen = new JobsPage(page);

  await screen.open('/jobs/run_4816');

  await expect(page.getByText('Nothing new.', { exact: true })).toBeVisible();
  await expect(page.getByRole('table')).toHaveCount(0);
});

test('the Jobs screen says when nothing has run, and when the list could not load', async ({ page, api }) => {
  api.json('GET', '/api/jobs', jobs([], { counts: { all: 0, running: 0, queued: 0, succeeded: 0, failed: 0, cancelled: 0 }, eventsToday: 0, matching: 0 }));
  const screen = new JobsPage(page);
  await screen.open();

  await expect(page.getByRole('heading', { name: 'No jobs yet' })).toBeVisible();
  await expect(screen.subtitle).toHaveText('Nothing has run yet');

  api.fail('GET', '/api/jobs');
  await page.reload();
  await expect(page.getByRole('heading', { name: 'Couldn’t load the jobs.' })).toBeVisible();
  api.json('GET', '/api/jobs', jobs([SUCCEEDED]));
  await page.getByRole('button', { name: 'Try again' }).click();
  await expect(screen.rows()).toHaveCount(1);
});

test('a run that does not exist says so', async ({ page, api }) => {
  api.json('GET', '/api/runs/run_9999', { title: 'No run with that ID.' }, 404);
  const screen = new JobsPage(page);

  await screen.open('/jobs/run_9999');

  await expect(page.getByRole('heading', { name: 'No run with that ID' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Jobs', exact: true }).first()).toBeVisible();
});

test('a job that ends while the Jobs screen is open is announced politely (L2-059)', async ({ page, api }) => {
  api.json('GET', '/api/jobs', jobs([RUNNING, SUCCEEDED]));
  const screen = new JobsPage(page);
  await screen.open();
  await expect(page.getByRole('link', { name: 'City of Mississauga · drop-in programs' }).first()).toBeVisible();

  api.json('GET', '/api/jobs', jobs([{ ...RUNNING, result: 'succeeded', endedAt: new Date().toISOString(), count: 12 }, SUCCEEDED]));
  await api.push('job', {});

  const announcement = page.getByRole('status').filter({ hasText: 'Run run_4822 for City of Mississauga · drop-in programs succeeded: 12 events.' });
  await expect(announcement).toHaveAttribute('aria-live', 'polite');
});

test('a run that fails while its page is open is announced politely with its reason (L2-059)', async ({ page, api }) => {
  api.json('GET', '/api/runs/run_4822', runDetails(RUNNING));
  const screen = new JobsPage(page);
  await screen.open('/jobs/run_4822');
  await expect(screen.heading).toHaveText('Run run_4822');

  api.json('GET', '/api/runs/run_4822', runDetails({ ...RUNNING, result: 'failed', endedAt: new Date().toISOString(), error: 'The page answered 500 three times.' }));
  await api.push('job', {});

  await expect(
    page.getByRole('status').filter({ hasText: 'Run run_4822 for City of Mississauga · drop-in programs failed: The page answered 500 three times.' }),
  ).toHaveAttribute('aria-live', 'polite');
});
