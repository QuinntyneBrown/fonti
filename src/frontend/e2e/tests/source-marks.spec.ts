// Acceptance Test
// Traces to: L2-063, L2-064, L2-068, L2-072, L2-074, L2-075
// Description: the source drawer shows and changes the owner's marks (favourite, rating, tags, note
// and visibility, with "Private" in words), shows the quality score with each part, its weight and
// its figures, sets a score with a reason and clears it, adds the source to collections and takes it
// out, flags it for troubleshooting with a log of what was tried, and lists the other sources on its
// domain. A change the catalog refuses says why beside the field.

import type { BulkResultDto, SourceDetailsDto } from '@fonti/api';
import { expect, test, type FakeApi } from '../fixtures/api';
import { LIBRARY, SOURCES, details, line } from '../fixtures/sources';
import { SourcesPage } from '../pages/sources.page';

const DONE: BulkResultDto = { changed: 1, failed: [], undo: null };
const LIBRARY_DETAILS = details(LIBRARY);

async function openSource(page: import('@playwright/test').Page, api: FakeApi, source: SourceDetailsDto = LIBRARY_DETAILS) {
  api.json('GET', '/api/sources', SOURCES);
  api.json('GET', `/api/sources/${source.line.id}`, source);
  api.json('POST', '/api/sources/bulk', DONE);
  const sources = new SourcesPage(page);
  await sources.open(`/sources/${source.line.id}`);
  await expect(sources.drawer.getByRole('heading', { name: new RegExp(source.line.name) })).toBeVisible();
  return sources;
}

/** What the drawer sent to POST /api/sources/bulk, oldest first. */
function bulk(api: FakeApi) {
  return api.sent('POST', '/api/sources/bulk').map((request) => request.body);
}

/** The details as the catalog answers after a change to the source's line. */
function changed(lineChange: Partial<SourceDetailsDto['line']>, extra: Partial<SourceDetailsDto> = {}) {
  return details({ ...LIBRARY, ...lineChange }, extra);
}

test('favouriting, rating and choosing a visibility are kept and shown in the drawer', async ({ page, api }) => {
  const sources = await openSource(page, api);
  const marks = sources.drawer.getByRole('region', { name: 'Your marks' });
  const favourite = marks.getByRole('button', { name: 'Favourite' });
  // Each change reloads the drawer. The next answer is set only once that reload has gone, or the
  // reload would already show the next change and the app would rightly send nothing for it.
  const reloads = () => api.sent('GET', '/api/sources/src_0001').length;
  let seen = reloads();
  const reloaded = async () => {
    await expect.poll(reloads).toBeGreaterThan(seen);
    seen = reloads();
  };
  await expect(favourite).toHaveAttribute('aria-pressed', 'false');
  await expect(marks.getByRole('radio', { name: 'No rating' })).toBeChecked();

  api.json('GET', '/api/sources/src_0001', changed({ favourite: true }));
  await favourite.click();
  await expect.poll(() => bulk(api)).toEqual([{ ids: ['src_0001'], action: 'favourite', value: null }]);
  await reloaded();
  await expect(favourite).toHaveAttribute('aria-pressed', 'true');

  api.json('GET', '/api/sources/src_0001', changed({ favourite: true, rating: 4 }));
  await marks.getByRole('radio', { name: '4 stars' }).check();
  await expect.poll(() => bulk(api).at(-1)).toEqual({ ids: ['src_0001'], action: 'rate', value: '4' });
  await reloaded();
  await expect(marks.getByRole('radio', { name: '4 stars' })).toBeChecked();

  api.json('GET', '/api/sources/src_0001', changed({ favourite: true, rating: 4, visibility: 'private' }));
  await marks.getByRole('combobox', { name: 'Visibility' }).selectOption({ label: 'Private' });
  await expect.poll(() => bulk(api).at(-1)).toEqual({ ids: ['src_0001'], action: 'visibility', value: 'private' });
  await reloaded();
  await expect(marks).toContainText('Private: left out of exports unless you include it.');

  api.json('GET', '/api/sources/src_0001', changed({ favourite: false, rating: 4, visibility: 'private' }));
  await favourite.click();
  await expect.poll(() => bulk(api).at(-1)).toEqual({ ids: ['src_0001'], action: 'unfavourite', value: null });
  await reloaded();
  await expect(favourite).toHaveAttribute('aria-pressed', 'false');

  api.json('GET', '/api/sources/src_0001', changed({ favourite: false, rating: null, visibility: 'private' }));
  await marks.getByRole('radio', { name: 'No rating' }).check();
  await expect.poll(() => bulk(api).at(-1)).toEqual({ ids: ['src_0001'], action: 'rate', value: 'none' });
  await reloaded();
  await expect(marks.getByRole('radio', { name: 'No rating' })).toBeChecked();
});

test('tags are added and removed, and a tag the catalog refuses says why beside the field', async ({ page, api }) => {
  const sources = await openSource(page, api, changed({ tags: ['library'] }));
  const tags = sources.drawer.getByRole('region', { name: 'Tags' });
  await expect(tags.getByRole('listitem')).toHaveText(['library']);

  api.json('GET', '/api/sources/src_0001', changed({ tags: ['drop-in', 'library'] }));
  await tags.getByRole('textbox', { name: 'Add a tag' }).fill('Drop-in');
  await tags.getByRole('button', { name: 'Add tag' }).click();
  await expect.poll(() => bulk(api)).toEqual([{ ids: ['src_0001'], action: 'tag', value: 'Drop-in' }]);
  await expect(tags.getByRole('listitem')).toHaveText(['drop-in', 'library']);
  await expect(tags.getByRole('textbox', { name: 'Add a tag' })).toHaveValue('');

  api.json('GET', '/api/sources/src_0001', changed({ tags: ['drop-in'] }));
  await tags.getByRole('button', { name: 'Remove the tag library' }).click();
  await expect.poll(() => bulk(api).at(-1)).toEqual({ ids: ['src_0001'], action: 'untag', value: 'library' });
  await expect(tags.getByRole('listitem')).toHaveText(['drop-in']);

  const asked = bulk(api).length;
  await tags.getByRole('textbox', { name: 'Add a tag' }).fill('a'.repeat(61));
  await tags.getByRole('textbox', { name: 'Add a tag' }).press('Enter');
  await expect(tags.getByRole('alert')).toHaveText('Use 1 to 60 letters, digits, spaces or hyphens.');
  await tags.getByRole('textbox', { name: 'Add a tag' }).fill('baby & me');
  await tags.getByRole('textbox', { name: 'Add a tag' }).press('Enter');
  await expect(tags.getByRole('alert')).toHaveText('Use 1 to 60 letters, digits, spaces or hyphens.');
  expect(bulk(api)).toHaveLength(asked);
  await expect(tags.getByRole('textbox', { name: 'Add a tag' })).toHaveAttribute('aria-invalid', 'true');
  await expect(tags.getByRole('textbox', { name: 'Add a tag' })).toHaveValue('baby & me');
});

test('a note is saved with the time it changed, and one the catalog refuses says why', async ({ page, api }) => {
  const sources = await openSource(page, api);
  const note = sources.drawer.getByRole('textbox', { name: 'Note' });
  const save = sources.drawer.getByRole('button', { name: 'Save note' });

  api.json('GET', '/api/sources/src_0001', changed({}, { note: 'Call before the holidays.', noteChangedAt: '2026-12-18T15:30:00Z' }));
  await note.fill('Call before the holidays.');
  await save.click();
  await expect.poll(() => bulk(api)).toEqual([{ ids: ['src_0001'], action: 'note', value: 'Call before the holidays.' }]);
  await expect(sources.drawer).toContainText('Changed Dec 18');
  await expect(note).toHaveValue('Call before the holidays.');

  api.json('POST', '/api/sources/bulk', { title: 'Keep the note to 2,000 characters.' }, 400);
  await note.fill('x'.repeat(2001));
  await save.click();
  await expect(sources.drawer.getByRole('alert').filter({ hasText: 'Keep the note to 2,000 characters.' })).toBeVisible();
  await expect(note).toHaveAttribute('aria-invalid', 'true');
});

test('the quality score shows each part with its weight and the figures it came from', async ({ page, api }) => {
  const sources = await openSource(page, api);
  const score = sources.drawer.getByRole('region', { name: 'Quality score' });

  await expect(score).toContainText('82');
  await expect(score).toContainText('Computed from the last 30 days');
  const rows = score.getByRole('table', { name: 'Parts of the score' }).getByRole('row');
  await expect(rows).toHaveCount(5);
  await expect(rows.nth(1)).toContainText(/Reliability\s*40%\s*100\s*12 of 12 finished runs worked/);
  await expect(rows.nth(2)).toContainText(/Yield\s*25%\s*60\s*12 events a successful run/);
  await expect(rows.nth(3)).toContainText(/Freshness\s*20%\s*100\s*Last wrote events/);
  await expect(rows.nth(4)).toContainText(/Completeness\s*15%\s*40\s*144 of 360 items read were written/);

  const health = sources.drawer.getByRole('region', { name: 'Health' });
  await expect(health.getByRole('term').filter({ hasText: 'Failures in a row' }).locator('xpath=following-sibling::dd[1]')).toHaveText('0');
});

test('a source with no finished run says it is not scored', async ({ page, api }) => {
  const sources = await openSource(page, api, changed({ score: null }, { score: null, stats: { finished: 0, worked: 0, read: 0, written: 0, withEvents: 0, lastWroteAt: null } }));
  const score = sources.drawer.getByRole('region', { name: 'Quality score' });
  await expect(score).toContainText('Not scored');
  await expect(score.getByRole('table')).toBeHidden();
});

test('the owner sets a score with a reason, sees it beside the computed one, and clears it', async ({ page, api }) => {
  const sources = await openSource(page, api);
  const score = sources.drawer.getByRole('region', { name: 'Quality score' });

  await score.getByRole('button', { name: 'Set a score' }).click();
  await score.getByRole('spinbutton', { name: 'Your score' }).fill('95');
  await score.getByRole('button', { name: 'Save score' }).click();
  await expect(score.getByRole('alert')).toHaveText('Give a reason of 1 to 200 characters.');
  expect(api.sent('POST', '/api/sources/src_0001/score')).toHaveLength(0);

  const set = changed({ score: 95, scoreSet: true }, { scoreReason: 'The city’s own listing, always right.' });
  api.json('POST', '/api/sources/src_0001/score', set);
  api.json('GET', '/api/sources/src_0001', set);
  await score.getByRole('textbox', { name: 'Reason' }).fill('The city’s own listing, always right.');
  await score.getByRole('button', { name: 'Save score' }).click();
  await expect.poll(() => api.sent('POST', '/api/sources/src_0001/score').map((r) => r.body)).toEqual([
    { score: 95, reason: 'The city’s own listing, always right.' },
  ]);
  await expect(score).toContainText('95');
  await expect(score).toContainText('Set by you');
  await expect(score).toContainText('The city’s own listing, always right.');
  await expect(score).toContainText('Computed: 82');

  api.json('POST', '/api/sources/src_0001/score', LIBRARY_DETAILS);
  api.json('GET', '/api/sources/src_0001', LIBRARY_DETAILS);
  await score.getByRole('button', { name: 'Clear your score' }).click();
  await expect.poll(() => api.sent('POST', '/api/sources/src_0001/score').at(-1)?.body).toEqual({ score: null, reason: null });
  await expect(score).not.toContainText('Set by you');
});

test('a source is added to a collection and taken out of one', async ({ page, api }) => {
  api.json('GET', '/api/collections', [
    { id: 'col_1', name: 'Peel libraries', count: 3 },
    { id: 'col_2', name: 'Story times', count: 0 },
  ]);
  const sources = await openSource(page, api, changed({}, { collections: [{ id: 'col_1', name: 'Peel libraries' }] }));
  const collections = sources.drawer.getByRole('group', { name: 'Collections' });
  await expect(collections.getByRole('checkbox', { name: 'Peel libraries' })).toBeChecked();
  await expect(collections.getByRole('checkbox', { name: 'Story times' })).not.toBeChecked();

  api.json('GET', '/api/sources/src_0001', changed({}, { collections: [{ id: 'col_1', name: 'Peel libraries' }, { id: 'col_2', name: 'Story times' }] }));
  await collections.getByRole('checkbox', { name: 'Story times' }).check();
  await expect.poll(() => bulk(api)).toEqual([{ ids: ['src_0001'], action: 'collect', value: 'col_2' }]);
  // The drawer reloads the source after a change; the next answer is for the change after this one.
  await expect.poll(() => api.sent('GET', '/api/sources/src_0001').length).toBe(2);

  api.json('GET', '/api/sources/src_0001', changed({}, { collections: [{ id: 'col_2', name: 'Story times' }] }));
  await collections.getByRole('checkbox', { name: 'Peel libraries' }).uncheck();
  await expect.poll(() => bulk(api).at(-1)).toEqual({ ids: ['src_0001'], action: 'uncollect', value: 'col_1' });
  await expect(collections.getByRole('checkbox', { name: 'Peel libraries' })).not.toBeChecked();
  await expect(collections.getByRole('checkbox', { name: 'Story times' })).toBeChecked();
});

test('flagging for troubleshooting keeps a dated log of what was tried, newest first', async ({ page, api }) => {
  const sources = await openSource(page, api);
  const trouble = sources.drawer.getByRole('region', { name: 'Troubleshooting' });

  const flagged = changed(
    { troubleshooting: true },
    { troubleshootingLog: [{ at: '2026-12-17T14:00:00Z', text: 'Flagged: the times look an hour off.' }] },
  );
  api.json('GET', '/api/sources/src_0001', flagged);
  await trouble.getByRole('textbox', { name: 'Why (optional)' }).fill('The times look an hour off.');
  await trouble.getByRole('button', { name: 'Flag for troubleshooting' }).click();
  await expect.poll(() => bulk(api)).toEqual([{ ids: ['src_0001'], action: 'flag', value: 'The times look an hour off.' }]);
  await expect(sources.drawer.getByRole('region', { name: 'Your marks' })).toContainText('Needs troubleshooting');
  await expect(trouble.getByRole('link', { name: 'Troubleshoot' })).toHaveAttribute('href', '/sources/troubleshoot');

  api.json(
    'GET',
    '/api/sources/src_0001',
    changed(
      { troubleshooting: true },
      {
        troubleshootingLog: [
          { at: '2026-12-17T14:00:00Z', text: 'Flagged: the times look an hour off.' },
          { at: '2026-12-18T09:00:00Z', text: 'Recorded a new fixture.' },
        ],
      },
    ),
  );
  await trouble.getByRole('textbox', { name: 'What you’ve tried' }).fill('Recorded a new fixture.');
  await trouble.getByRole('button', { name: 'Add to the log' }).click();
  await expect.poll(() => bulk(api).at(-1)).toEqual({ ids: ['src_0001'], action: 'log', value: 'Recorded a new fixture.' });
  const log = trouble.getByRole('list', { name: 'What you’ve tried' }).getByRole('listitem');
  await expect(log).toHaveCount(2);
  await expect(log.first()).toContainText('Recorded a new fixture.');
  await expect(log.last()).toContainText('Flagged: the times look an hour off.');

  api.json('GET', '/api/sources/src_0001', changed({}, { troubleshootingLog: flagged.troubleshootingLog }));
  await trouble.getByRole('button', { name: 'Clear the flag' }).click();
  await expect.poll(() => bulk(api).at(-1)).toEqual({ ids: ['src_0001'], action: 'unflag', value: null });
  await expect(trouble.getByRole('button', { name: 'Flag for troubleshooting' })).toBeVisible();
  await expect(trouble.getByRole('list', { name: 'What you’ve tried' }).getByRole('listitem')).toHaveCount(1);
});

test('the drawer lists the other sources on the same domain, each a link to it', async ({ page, api }) => {
  const other = line('src_0009', 'Mississauga Library · story times', { score: 64 });
  const sources = await openSource(
    page,
    api,
    changed({}, { sameDomain: [{ id: other.id, name: other.name, state: 'proposed', score: null }] }),
  );
  const domain = sources.drawer.getByRole('region', { name: 'Also on src0001.example' });
  const link = domain.getByRole('link', { name: 'Mississauga Library · story times' });
  await expect(link).toHaveAttribute('href', '/sources/src_0009');
  await expect(domain).toContainText('Awaiting review');
  await expect(domain).toContainText('Not scored');

  api.json('GET', '/api/sources/src_0009', details(other));
  await link.click();
  await expect(page).toHaveURL('/sources/src_0009');
  await expect(sources.drawer.getByRole('heading', { name: /Mississauga Library · story times/ })).toBeVisible();
});
