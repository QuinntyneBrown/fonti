// Acceptance Test
// Traces to: L2-055, L2-009, L2-013, L2-014, L2-018, L2-025
// Description: the source drawer approves with a terms verdict, rejects with a reason, retires,
// schedules, records a fixture, tests an adapter and generates one with live steps; each dialog
// has its invalid, busy and failed states, and each action ends with a toast.

import type { GenerationDto, SourceDetailsDto } from '@fonti/api';
import { expect, test } from '../fixtures/api';
import { LIBRARY, PEEL_DETAILS, TRILLIUM, TRILLIUM_DETAILS, details, line } from '../fixtures/sources';
import { SourcesPage } from '../pages/sources.page';

/** How often the generate dialog asks how generation is going. The tests move the page's clock by it. */
const GENERATION_POLL_MS = 1000;

const CANDIDATE: SourceDetailsDto = { ...TRILLIUM_DETAILS, termsUrl: 'https://trilliumhealth.example/terms' };
const LIBRARY_DETAILS = details(LIBRARY);
const HALTON = line('src_0011', 'Halton Region · breastfeeding clinics', {
  url: 'https://halton.example/clinics',
  type: 'html',
  lastRunAt: null,
  lastResult: null,
  lastCount: null,
  health: null,
});
const HALTON_DETAILS = details(HALTON, { recentRuns: [], runCount: 0, eventsWritten: 0 });

async function openSource(page: import('@playwright/test').Page, api: import('../fixtures/api').FakeApi, source: SourceDetailsDto) {
  api.json('GET', '/api/sources', { counts: {}, matching: 1, page: 1, pages: 1, rows: [source.line], needAttention: [] });
  api.json('GET', `/api/sources/${source.line.id}`, source);
  const sources = new SourcesPage(page);
  await sources.open(`/sources/${source.line.id}`);
  await expect(sources.drawer.getByRole('heading', { name: new RegExp(source.line.name) })).toBeVisible();
  return sources;
}

test('approving without a verdict asks for one, then approves with it and says so', async ({ page, api }) => {
  const sources = await openSource(page, api, CANDIDATE);

  await sources.drawer.getByRole('button', { name: 'Approve' }).click();
  const approve = sources.dialog('Approve this source?');
  await expect(approve.getByRole('link', { name: /Read the terms at trilliumhealth\.example\/terms/ })).toBeVisible();
  await approve.getByRole('button', { name: 'Approve' }).click();

  await expect(approve.getByText('Choose what the terms say before approving.')).toBeVisible();
  await expect(approve.getByRole('radio', { name: /Say nothing about it/ })).toHaveAttribute('aria-invalid', 'true');
  expect(api.sent('POST', '/api/sources/src_0005/approve')).toHaveLength(0);

  const approved = details({ ...TRILLIUM, state: 'approved' }, { approvedBy: 'owner' });
  api.json('POST', '/api/sources/src_0005/approve', approved);
  api.json('GET', '/api/sources/src_0005', approved);
  await approve.getByRole('radio', { name: /Say nothing about it/ }).check();
  await approve.getByRole('button', { name: 'Approve' }).click();

  await expect(approve).toBeHidden();
  await expect(page.getByRole('status').getByText('Approved Trillium Health · prenatal classes. It runs once its adapter passes a test.')).toBeVisible();
  expect(api.sent('POST', '/api/sources/src_0005/approve')[0].body).toEqual({ terms: 'silent' });
  await expect(sources.drawer).toContainText('No adapter yet');
  await expect(sources.drawer.getByRole('button', { name: 'Generate adapter' })).toBeVisible();
});

test('terms that forbid automated access keep a source from being approved, and offer to reject it', async ({ page, api }) => {
  const sources = await openSource(page, api, CANDIDATE);
  await sources.drawer.getByRole('button', { name: 'Approve' }).click();

  await sources.dialog('Approve this source?').getByRole('radio', { name: /Forbid automated access/ }).check();

  const refused = sources.dialog('This source can’t be approved');
  await expect(refused.getByRole('alert')).toContainText('Its terms forbid automated access, so Fonti won’t run it');
  await expect(refused.getByRole('button', { name: 'Approve' })).toHaveCount(0);
  await refused.getByRole('button', { name: 'Reject instead' }).click();
  await expect(sources.dialog('Reject this source?')).toBeVisible();
  expect(api.sent('POST', '/api/sources/src_0005/approve')).toHaveLength(0);
});

test('rejecting needs a reason, and keeps what was typed when the catalog fails', async ({ page, api }) => {
  const sources = await openSource(page, api, CANDIDATE);
  await sources.drawer.getByRole('button', { name: 'Reject' }).click();
  const reject = sources.dialog('Reject this source?');

  await reject.getByRole('button', { name: 'Reject' }).click();
  await expect(reject.getByText('Write a reason. It stops later campaigns from proposing this source again.')).toBeVisible();
  await expect(reject.getByRole('textbox', { name: 'Reason (required)' })).toHaveAttribute('aria-invalid', 'true');

  api.fail('POST', '/api/sources/src_0005/reject');
  await reject.getByRole('textbox', { name: 'Reason (required)' }).fill('Outside the GTA');
  await reject.getByRole('button', { name: 'Reject' }).click();
  await expect(reject.getByRole('alert')).toContainText('Couldn’t reject it.');
  await expect(reject.getByRole('textbox', { name: 'Reason (required)' })).toHaveValue('Outside the GTA');

  const rejected = details({ ...TRILLIUM, state: 'rejected' }, { rejectedReason: 'Outside the GTA', rejectedAt: '2026-12-18T15:00:00Z' });
  api.json('POST', '/api/sources/src_0005/reject', rejected);
  api.json('GET', '/api/sources/src_0005', rejected);
  await reject.getByRole('button', { name: 'Try again' }).click();

  await expect(reject).toBeHidden();
  await expect(page.getByRole('status').getByText('Rejected Trillium Health · prenatal classes. Later campaigns won’t propose it.')).toBeVisible();
  expect(api.sent('POST', '/api/sources/src_0005/reject').at(-1)?.body).toEqual({ reason: 'Outside the GTA' });
});

test('retiring asks first, and a refusal says why', async ({ page, api }) => {
  const sources = await openSource(page, api, LIBRARY_DETAILS);
  await sources.drawer.getByRole('button', { name: 'Retire' }).click();
  const retire = sources.dialog('Retire Mississauga Library · events?');
  await expect(retire).toContainText('stops running for good');

  api.json('POST', '/api/sources/src_0001/retire', { title: 'Only an approved source can be retired. This one is retired.' }, 400);
  await retire.getByRole('button', { name: 'Retire' }).click();
  await expect(retire.getByRole('alert')).toContainText('Couldn’t retire it. Only an approved source can be retired.');

  const retired = details({ ...LIBRARY, state: 'retired' }, { retiredAt: '2026-12-18T15:00:00Z' });
  api.json('POST', '/api/sources/src_0001/retire', retired);
  api.json('GET', '/api/sources/src_0001', retired);
  await retire.getByRole('button', { name: 'Try again' }).click();

  await expect(retire).toBeHidden();
  await expect(page.getByRole('status').getByText('Retired Mississauga Library · events. Its history stays.')).toBeVisible();
  await expect(sources.drawer).toContainText('Retired');
});

test('a schedule under 15 minutes asks for more, and a good one is saved', async ({ page, api }) => {
  const sources = await openSource(page, api, LIBRARY_DETAILS);
  await sources.drawer.getByRole('button', { name: 'Schedule' }).click();
  const schedule = sources.dialog('Schedule Mississauga Library · events');
  const count = schedule.getByRole('spinbutton', { name: 'Run every' });
  const unit = schedule.getByRole('combobox', { name: 'Unit' });

  await count.fill('5');
  await unit.selectOption('minutes');
  await schedule.getByRole('button', { name: 'Save schedule' }).click();
  await expect(schedule.getByText('Choose 15 minutes or more, to stay polite to the site.')).toBeVisible();
  await expect(count).toHaveAttribute('aria-invalid', 'true');
  expect(api.sent('POST', '/api/sources/src_0001/schedule')).toHaveLength(0);

  const scheduled = details({ ...LIBRARY, everyMinutes: 360 });
  api.json('POST', '/api/sources/src_0001/schedule', scheduled);
  api.json('GET', '/api/sources/src_0001', scheduled);
  await count.fill('6');
  await unit.selectOption('hours');
  await schedule.getByRole('button', { name: 'Save schedule' }).click();

  await expect(schedule).toBeHidden();
  expect(api.sent('POST', '/api/sources/src_0001/schedule')[0].body).toEqual({ every: '6h' });
  await expect(page.getByRole('status').getByText('Saved. Mississauga Library · events runs every 6 h.')).toBeVisible();
  await expect(sources.fact('Schedule')).toContainText('Every 6 h');
});

test('generating an adapter shows each step as it starts, and the failed test result', async ({ page, api }) => {
  await page.clock.install();
  const sources = await openSource(page, api, HALTON_DETAILS);
  api.json('GET', '/api/sources/src_0011/adapter', null, 204);
  await sources.drawer.getByRole('button', { name: 'Generate adapter' }).click();
  const generate = sources.dialog('Generate an adapter for Halton Region · breastfeeding clinics?');
  await expect(generate).toContainText('It makes 1 request to halton.example.');

  const running = (step: GenerationDto['step']): GenerationDto => ({
    running: true, step, registered: null, items: 0, problems: [], codePath: null, error: null,
  });
  api.json('POST', '/api/sources/src_0011/adapter', running('record'), 202);
  api.json('GET', '/api/sources/src_0011/adapter', running('record'));
  await generate.getByRole('button', { name: 'Generate' }).click();

  const busy = sources.dialog('Generate an adapter for Halton Region · breastfeeding clinics');
  const steps = busy.getByRole('listitem');
  await expect(busy.getByRole('button', { name: 'Generating…' })).toBeDisabled();
  await expect(steps.nth(0)).toHaveText(/In progress\s*Record a fixture from one live request/);
  await expect(steps.nth(4)).toHaveText(/Waiting\s*Run the test/);

  api.json('GET', '/api/sources/src_0011/adapter', running('check'));
  await page.clock.runFor(GENERATION_POLL_MS);
  await expect(steps.nth(2)).toHaveText(/Done\s*Write its test from the fixture/);
  await expect(steps.nth(3)).toHaveText(/In progress\s*Check what the adapter may do/);

  api.json('GET', '/api/sources/src_0011/adapter', {
    running: false,
    step: 'test',
    registered: false,
    items: 11,
    problems: ['It found 9 items, and 11 were expected.', 'c10: the date “Every 2nd Tuesday” was not read.'],
    codePath: null,
    error: null,
  } satisfies GenerationDto);
  await page.clock.runFor(GENERATION_POLL_MS);

  const failed = sources.dialog('Adapter not registered');
  await expect(failed.getByRole('alert')).toContainText('The test failed, so the adapter wasn’t registered.');
  await expect(failed.getByRole('alert')).toContainText('It found 9 items, and 11 were expected.');
  await expect(failed.getByRole('listitem').nth(4)).toHaveText(/Failed\s*Run the test/);
  await expect(failed.getByRole('button', { name: 'Try again' })).toBeEnabled();
});

test('a registered adapter says how many items it found and where its code is', async ({ page, api }) => {
  const sources = await openSource(page, api, HALTON_DETAILS);
  api.json('GET', '/api/sources/src_0011/adapter', {
    running: false, step: 'test', registered: true, items: 11, problems: [], codePath: '/home/owner/.fonti/adapters/src_0011/Adapter.cs', error: null,
  } satisfies GenerationDto);
  api.json('POST', '/api/sources/src_0011/adapter', {
    running: true, step: 'record', registered: null, items: 0, problems: [], codePath: null, error: null,
  } satisfies GenerationDto, 202);
  await sources.drawer.getByRole('button', { name: 'Generate adapter' }).click();
  await sources.dialog('Generate an adapter for Halton Region · breastfeeding clinics?').getByRole('button', { name: 'Generate' }).click();

  const done = sources.dialog('Adapter registered');
  await expect(done).toContainText('11 of 11 expected events found.');
  await expect(done.getByText('/home/owner/.fonti/adapters/src_0011/Adapter.cs', { exact: true })).toBeVisible();
  await expect(done.getByRole('listitem').filter({ hasText: 'Done' })).toHaveCount(5);
});

test('recording a fixture and testing the adapter say how it went', async ({ page, api }) => {
  const sources = await openSource(page, api, PEEL_DETAILS);

  api.json('POST', '/api/sources/src_0004/fixture', { items: 14, url: 'https://peelhealth.example/prenatal-classes' });
  await sources.drawer.getByRole('button', { name: 'Record fixture' }).click();
  await expect(page.getByRole('status').getByText('Recorded 14 items from peelhealth.example/prenatal-classes. Test the adapter against them next.')).toBeVisible();

  api.json('POST', '/api/sources/src_0004/test', { passed: false, expected: 14, found: 9, problems: ['e3: no start date'] });
  await sources.drawer.getByRole('button', { name: 'Test adapter' }).click();
  await expect(page.getByRole('alert').getByText('The adapter test failed. It found 9 items, and 14 were expected.')).toBeVisible();

  api.json('POST', '/api/sources/src_0004/test', { passed: true, expected: 14, found: 14, problems: [] });
  await sources.drawer.getByRole('button', { name: 'Test adapter' }).click();
  await expect(page.getByRole('status').getByText('The adapter test passed. It found all 14 expected items.')).toBeVisible();
});

test('a fixture that can’t be recorded says why and offers to try again', async ({ page, api }) => {
  const sources = await openSource(page, api, PEEL_DETAILS);
  api.json('POST', '/api/sources/src_0004/fixture', { title: 'The adapter found no items, so no fixture was saved.' }, 400);

  await sources.drawer.getByRole('button', { name: 'Record fixture' }).click();

  const toast = page.getByRole('alert').filter({ hasText: 'Couldn’t record a fixture. The adapter found no items, so no fixture was saved.' });
  await expect(toast).toBeVisible();
  api.json('POST', '/api/sources/src_0004/fixture', { items: 2, url: 'https://peelhealth.example/prenatal-classes' });
  await toast.getByRole('button', { name: 'Try again' }).click();
  await expect(page.getByRole('status').getByText(/Recorded 2 items/)).toBeVisible();
});
