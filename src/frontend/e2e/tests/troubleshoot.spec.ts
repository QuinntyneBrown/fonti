// Acceptance Test
// Traces to: L2-072, L2-064, L2-076
// Description: the Troubleshoot screen lists the sources needing attention, those failing longest
// first, then those flagged, and shows one at a time with its error, its last 10 runs, its last good
// run and what changed since; Previous and Next move through them. Run now, Snooze, Mark fixed and
// Retire act on it, and what the owner tried is kept in its log. It says what happened when the queue
// is empty, while it loads and when it fails to load.

import type { BulkResultDto } from '@fonti/api';
import { expect, test, type FakeApi } from '../fixtures/api';
import {
  BRAMPTON,
  BRAMPTON_DETAILS,
  MILTON_DETAILS,
  OAKVILLE,
  OAKVILLE_DETAILS,
  QUEUE,
} from '../fixtures/troubleshoot';
import { TroubleshootPage } from '../pages/troubleshoot.page';

const DONE: BulkResultDto = { changed: 1, failed: [], undo: null };

function fill(api: FakeApi): void {
  api.json('GET', '/api/sources/troubleshoot', QUEUE);
  api.json('GET', '/api/sources/src_0021', BRAMPTON_DETAILS);
  api.json('GET', '/api/sources/src_0022', OAKVILLE_DETAILS);
  api.json('GET', '/api/sources/src_0023', MILTON_DETAILS);
}

async function open(page: import('@playwright/test').Page, api: FakeApi): Promise<TroubleshootPage> {
  fill(api);
  const screen = new TroubleshootPage(page);
  await screen.open();
  await expect(screen.shown(BRAMPTON.name)).toBeVisible();
  return screen;
}

test('lists the queue longest failing first and shows the first source with its error, runs, last good run and what changed', async ({ page, api }) => {
  const screen = await open(page, api);

  await expect(screen.heading).toHaveText('Troubleshoot');
  await expect(screen.queue.getByRole('listitem')).toHaveCount(3);
  await expect(screen.queue.getByRole('listitem').first()).toContainText('Brampton Library · baby time');
  await expect(screen.item('Brampton Library')).toContainText('Failing for 9 days');
  await expect(screen.item('Oakville Parent Centre')).not.toContainText('Failing for');
  await expect(screen.item('Milton EarlyON')).toContainText('Flagged for troubleshooting');

  await expect(screen.position).toHaveText('1 of 3');
  await expect(screen.current).toContainText('Failed 12 runs in a row');
  await expect(screen.current).toContainText('The page has no events list');
  await expect(screen.runs.getByRole('listitem')).toHaveCount(10);
  await expect(screen.current).toContainText(/Last good run.*38 events/);

  const rows = screen.changed.getByRole('row');
  await expect(rows.filter({ hasText: 'Events written' })).toContainText(/38.*0/);
  await expect(rows.filter({ hasText: 'Result' })).toContainText(/Worked.*Failed/);
  await expect(rows.filter({ hasText: 'Error' })).toContainText('The page has no events list');
  await expect(screen.current.getByRole('link', { name: 'Open source' })).toHaveAttribute('href', '/sources/src_0021');
});

test('Next and Previous move through the queue, and choosing one in the list shows it', async ({ page, api }) => {
  const screen = await open(page, api);
  await expect(screen.action('Previous')).toBeDisabled();

  await screen.action('Next').click();
  await expect(screen.shown(OAKVILLE.name)).toBeVisible();
  await expect(screen.position).toHaveText('2 of 3');
  await expect(screen.item('Oakville Parent Centre').getByRole('button')).toHaveAttribute('aria-current', 'true');

  await screen.action('Previous').click();
  await expect(screen.shown(BRAMPTON.name)).toBeVisible();

  await screen.item('Milton EarlyON').getByRole('button').click();
  await expect(screen.shown('Milton EarlyON · programs')).toBeVisible();
  await expect(screen.current).toContainText('Flagged for troubleshooting');
  await expect(screen.action('Next')).toBeDisabled();
});

test('Mark fixed clears it, takes it off the list and shows the next one', async ({ page, api }) => {
  const screen = await open(page, api);
  api.json('POST', '/api/sources/src_0021/fixed', { ...BRAMPTON_DETAILS, line: { ...BRAMPTON, attention: null } });

  await screen.action('Mark fixed').click();

  await expect(screen.toast('Marked Brampton Library · baby time fixed. Showing the next one.')).toBeVisible();
  await expect(screen.shown(OAKVILLE.name)).toBeVisible();
  await expect(screen.queue.getByRole('listitem')).toHaveCount(2);
  await expect(screen.position).toHaveText('1 of 2');
  expect(api.sent('POST', '/api/sources/src_0021/fixed')).toHaveLength(1);
});

test('Snooze until a chosen date takes it off the list until then', async ({ page, api }) => {
  const screen = await open(page, api);
  api.json('POST', '/api/sources/bulk', DONE);

  await screen.action('Snooze').click();
  const snooze = screen.dialog('Snooze Brampton Library · baby time');
  await snooze.getByLabel('Until').fill('2027-01-15');
  await snooze.getByRole('button', { name: 'Snooze' }).click();

  await expect(snooze).toBeHidden();
  await expect(screen.toast(/Snoozed Brampton Library · baby time until .*15/)).toBeVisible();
  await expect(screen.shown(OAKVILLE.name)).toBeVisible();
  await expect(screen.queue.getByRole('listitem')).toHaveCount(2);
  expect(api.sent('POST', '/api/sources/bulk')[0].body).toEqual({ ids: ['src_0021'], action: 'snooze', value: '2027-01-15' });
});

test('Run now queues a run of the source shown', async ({ page, api }) => {
  const screen = await open(page, api);
  api.json('POST', '/api/sources/bulk', DONE);

  await screen.action('Run now').click();

  await expect(screen.toast('Queued Brampton Library · baby time. It starts when a slot is free.')).toBeVisible();
  expect(api.sent('POST', '/api/sources/bulk')[0].body).toEqual({ ids: ['src_0021'], action: 'run', value: null });
});

test('Retire asks first, then takes it off the list', async ({ page, api }) => {
  const screen = await open(page, api);
  api.json('POST', '/api/sources/src_0021/retire', { ...BRAMPTON_DETAILS, line: { ...BRAMPTON, state: 'retired' } });

  await screen.action('Retire').click();
  const retire = screen.dialog('Retire Brampton Library · baby time?');
  await retire.getByRole('button', { name: 'Retire' }).click();

  await expect(retire).toBeHidden();
  await expect(screen.shown(OAKVILLE.name)).toBeVisible();
  await expect(screen.queue.getByRole('listitem')).toHaveCount(2);
});

test('what the owner tried is added to the log, which shows newest first', async ({ page, api }) => {
  const screen = await open(page, api);
  const entries = screen.tried.getByRole('listitem');
  await expect(entries.first()).toContainText('Recorded a new fixture');

  await screen.tried.getByRole('button', { name: 'Add' }).click();
  await expect(screen.tried.getByText('Write what you tried.')).toBeVisible();
  expect(api.sent('POST', '/api/sources/bulk')).toHaveLength(0);

  api.json('POST', '/api/sources/bulk', DONE);
  api.json('GET', '/api/sources/src_0021', {
    ...BRAMPTON_DETAILS,
    troubleshootingLog: [{ at: new Date().toISOString(), text: 'Regenerated the adapter.' }, ...BRAMPTON_DETAILS.troubleshootingLog],
  });
  await screen.note.fill('Regenerated the adapter.');
  await screen.tried.getByRole('button', { name: 'Add' }).click();

  await expect(entries).toHaveCount(3);
  await expect(entries.first()).toContainText('Regenerated the adapter.');
  await expect(screen.note).toHaveValue('');
  expect(api.sent('POST', '/api/sources/bulk')[0].body).toEqual({ ids: ['src_0021'], action: 'log', value: 'Regenerated the adapter.' });
});

test('an empty queue says there is nothing to troubleshoot', async ({ page, api }) => {
  api.json('GET', '/api/sources/troubleshoot', []);
  const screen = new TroubleshootPage(page);
  await screen.open();

  await expect(page.getByRole('heading', { name: 'Nothing to troubleshoot' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Go to sources' })).toHaveAttribute('href', '/sources');
});

test('says it is loading, and when the queue fails to load offers Try again', async ({ page, api }) => {
  const release = api.hold('GET', '/api/sources/troubleshoot', { title: 'Broken' }, 500);
  const screen = new TroubleshootPage(page);
  await screen.open();
  await expect(page.getByRole('status').filter({ hasText: 'Loading the sources to troubleshoot…' })).toBeAttached();
  release();

  await expect(page.getByRole('heading', { name: 'Couldn’t load the sources to troubleshoot.' })).toBeVisible();

  fill(api);
  await page.getByRole('button', { name: 'Try again' }).click();
  await expect(screen.shown(BRAMPTON.name)).toBeVisible();
});
