// Acceptance Test
// Traces to: L2-063, L2-064, L2-065, L2-066, L2-067, L2-068, L2-069, L2-070, L2-071, L2-073, L2-074, L2-076
// Description: the Sources screen shows each source's marks and score, filters with chips and "not",
// groups and sorts, keeps views and collections, acts on chosen or every matching source with Undo,
// moves sources by drag and drop or the keyboard, and keeps the owner's fields and density.

import type { CollectionDto, SourceOverviewDto, ViewDto } from '@fonti/api';
import { expect, test } from '../fixtures/api';
import { LIBRARY, PEEL, SOURCES, TRILLIUM, details, line } from '../fixtures/sources';
import { SourcesPage } from '../pages/sources.page';

const PRIVATE = line('src_0007', 'Bump & Baby Mississauga · members', {
  visibility: 'private',
  favourite: true,
  tags: ['members', 'peel'],
  score: 72,
  scoreSet: true,
});

const PAGE = { ...SOURCES, rows: [LIBRARY, PEEL, TRILLIUM, PRIVATE] };

const VIEWS: ViewDto[] = [
  { id: 'favourites', name: 'Favourites', query: 'favourite=true', builtIn: true, count: 3 },
  { id: 'private', name: 'Private', query: 'visibility=private', builtIn: true, count: 12 },
  { id: 'view_1', name: 'Peel libraries by score', query: 'tag=peel&sort=-score', builtIn: false, count: 41 },
];

const COLLECTIONS: CollectionDto[] = [{ id: 'col_1', name: 'To fix this weekend', count: 9 }];

const OVERVIEW: SourceOverviewDto = {
  total: 148,
  working: 120,
  failing: 7,
  awaitingReview: 21,
  neverRun: 0,
  public: 100,
  private: 12,
  unknownVisibility: 36,
  scoreBands: [3, 10, 30, 60, 30],
  unscored: 15,
  changes: { found: 4, startedNeedingAttention: 2, recovered: 1, scoreMoved: 3 },
};

const done = (changed: number) => ({ changed, failed: [], undo: { sources: [], collection: null, field: 'favourite' } });

test.beforeEach(({ api }) => {
  api.json('GET', '/api/sources', PAGE);
  api.json('GET', '/api/views', VIEWS);
  api.json('GET', '/api/collections', COLLECTIONS);
  api.json('GET', '/api/sources/overview', OVERVIEW);
});

test('each row shows its score, marks and visibility in words, and what a search matched', async ({ page, api }) => {
  api.json('GET', '/api/sources', { ...PAGE, rows: [line('src_0002', 'Peel Public Health', { matchedIn: ['note'] }), PRIVATE] });
  const sources = new SourcesPage(page);
  await sources.open('/sources?search=brampton');

  const row = sources.row('Bump & Baby Mississauga · members');
  await expect(row).toContainText('Score 72, set by you');
  await expect(row).toContainText('Private');
  await expect(row).toContainText('#members');
  await expect(row.getByRole('button', { name: 'Remove Bump & Baby Mississauga · members from favourites' })).toBeVisible();
  await expect(sources.row('Peel Public Health')).toContainText('Matched in note');
  await expect(sources.row('Bump & Baby Mississauga · members').locator('mark')).toHaveCount(0);
});

test('the words a search matched are marked in each row\'s name and address', async ({ page, api }) => {
  api.json('GET', '/api/sources', { ...PAGE, rows: [line('src_0002', 'Brampton Library · Baby time', { url: 'https://brampton.example/baby' })] });
  const sources = new SourcesPage(page);
  await sources.open('/sources?search=brampton%20"baby%20time"');

  const marked = sources.row('Brampton Library · Baby time').locator('mark');
  await expect(marked).toHaveText(['Brampton', 'Baby time', 'brampton']);
});

test('choosing sources and an action changes them together, and Undo puts it back', async ({ page, api }) => {
  api.json('POST', '/api/sources/bulk', done(2));
  api.json('POST', '/api/sources/undo', { undone: 2 });
  const sources = new SourcesPage(page);
  await sources.open();

  await sources.select('Mississauga Library · events');
  await sources.select('Trillium Health · prenatal classes');
  await expect(sources.bulkBar).toContainText('2 selected');
  await sources.bulkBar.getByRole('button', { name: 'Favourite' }).click();

  await expect.poll(() => api.sent('POST', '/api/sources/bulk')[0]?.body).toEqual({ ids: ['src_0001', 'src_0005'], action: 'favourite', value: null });
  await expect(page.getByText('Marked 2 sources as favourite.')).toBeVisible();
  await page.getByRole('button', { name: 'Undo' }).click();
  await expect.poll(() => api.sent('POST', '/api/sources/undo')).toHaveLength(1);
  await expect(page.getByText('Undone.')).toBeVisible();
});

test('a tag added to the chosen sources is named as it was written', async ({ page, api }) => {
  api.json('POST', '/api/sources/bulk', done(2));
  const sources = new SourcesPage(page);
  await sources.open();

  await sources.select('Mississauga Library · events');
  await sources.select('Trillium Health · prenatal classes');
  await sources.bulkBar.getByRole('button', { name: 'Tag', exact: true }).click();
  const dialog = page.getByRole('dialog', { name: 'Tag the selected sources' });
  await dialog.getByRole('textbox', { name: 'Tag' }).fill('Drop-In Fridays');
  await dialog.getByRole('button', { name: 'Add tag' }).click();

  await expect.poll(() => api.sent('POST', '/api/sources/bulk')[0]?.body).toEqual({ ids: ['src_0001', 'src_0005'], action: 'tag', value: 'Drop-In Fridays' });
  await expect(page.getByText(/Tagged 2 sources #Drop-In Fridays\./)).toBeVisible();
});

test('every matching source can be chosen at once, including those on other pages, and more than 50 asks first', async ({ page, api }) => {
  api.json('POST', '/api/sources/bulk', done(148));
  const sources = new SourcesPage(page);
  await sources.open('/sources?tag=peel');

  await sources.selectPage();
  await sources.bulkBar.getByRole('button', { name: 'Select all 148 matching' }).click();
  await expect(sources.bulkBar).toContainText('148 selected');
  await sources.bulkBar.getByRole('button', { name: 'Visibility' }).click();
  await page.getByRole('menuitem', { name: /^Private/ }).click();
  const confirm = page.getByRole('alertdialog', { name: 'Set 148 sources to private?' });
  await expect(confirm).toContainText('every source that matches the view');
  await confirm.getByRole('button', { name: 'Set 148 sources to private' }).click();

  await expect.poll(() => api.sent('POST', '/api/sources/bulk')[0]?.body).toEqual({ query: 'tag=peel', action: 'visibility', value: 'private' });
  await expect(page.getByText('Set 148 sources to private.')).toBeVisible();
});

test('rejecting asks first, with a reason, and names each source that could not change', async ({ page, api }) => {
  api.json('POST', '/api/sources/bulk', {
    changed: 1,
    failed: [{ id: 'src_0001', name: 'Mississauga Library · events', reason: 'Only a proposed or approved source can be rejected. This one is retired.' }],
    undo: null,
  });
  const sources = new SourcesPage(page);
  await sources.open();
  await sources.select('Mississauga Library · events');
  await sources.select('Trillium Health · prenatal classes');

  await sources.bulkBar.getByRole('button', { name: 'Reject' }).click();
  const confirm = page.getByRole('alertdialog', { name: 'Reject 2 sources?' });
  await confirm.getByRole('textbox', { name: 'Why reject them?' }).fill('Not in the GTA');
  await confirm.getByRole('button', { name: 'Reject 2 sources' }).click();

  await expect.poll(() => api.sent('POST', '/api/sources/bulk')[0]?.body).toEqual({ ids: ['src_0001', 'src_0005'], action: 'reject', value: 'Not in the GTA' });
  const result = page.getByRole('alert').filter({ hasText: 'Rejected 1 of 2 sources.' });
  await expect(result).toContainText('Mississauga Library · events: Only a proposed or approved source can be rejected. This one is retired.');
});

test('a filter added as a chip goes in the address, can be turned into "not", and Clear all removes it', async ({ page, api }) => {
  const sources = new SourcesPage(page);
  await sources.open();

  await sources.addFilter('Visibility', 'Private');
  await expect(page).toHaveURL(/visibility=private/);
  await expect.poll(() => api.sent('GET', '/api/sources').at(-1)?.query.get('visibility')).toBe('private');
  const chip = sources.chip('Visibility is Private');
  await expect(chip).toBeVisible();

  await chip.getByRole('button', { name: 'Turn Visibility is Private into is not' }).click();
  await expect(page).toHaveURL(/visibility=(%21|!)private/);
  await expect(sources.chip('Visibility is not Private')).toBeVisible();

  await page.getByRole('button', { name: 'Clear all' }).click();
  await expect(page).not.toHaveURL(/visibility/);
});

test('filters that match nothing say how many each alone would match, and offer to remove each', async ({ page, api }) => {
  api.json('GET', '/api/sources', { ...PAGE, counts: { ...PAGE.counts, all: 0 }, matching: 0, pages: 1, rows: [], filterCounts: { visibility: 12, health: 7 } });
  const sources = new SourcesPage(page);
  await sources.open('/sources?visibility=private&health=attention');

  await expect(page.getByRole('heading', { name: 'No sources match this view' })).toBeVisible();
  const remedies = page.getByRole('list', { name: 'Ways to widen this view' }).getByRole('listitem');
  await expect(remedies).toHaveText([/Visibility is Private alone matches 12 sources\s*Remove/, /Health is Needs attention alone matches 7 sources\s*Remove/]);

  api.json('GET', '/api/sources', PAGE);
  await remedies.first().getByRole('button', { name: 'Remove' }).click();
  await expect(page).not.toHaveURL(/visibility/);
});

test('grouping shows each group with its count, average score and attention, and a group lists its sources when opened', async ({ page, api }) => {
  api.json('GET', '/api/sources/groups', {
    groups: [
      { key: 'visibility', value: 'private', label: 'private', count: 12, averageScore: 70, attention: 1, groups: null },
      { key: 'visibility', value: 'unknown', label: 'unknown', count: 36, averageScore: null, attention: 0, groups: null },
    ],
  });
  const sources = new SourcesPage(page);
  await sources.open();

  await page.getByRole('combobox', { name: 'Group' }).selectOption({ label: 'Visibility' });
  await expect(page).toHaveURL(/group=visibility/);
  const group = page.getByRole('button', { name: /^Private, 12 sources/ });
  await expect(group).toContainText('average score 70');
  await expect(group).toContainText('1 needs attention');
  await expect(group).toHaveAttribute('aria-expanded', 'false');

  await group.click();
  await expect(group).toHaveAttribute('aria-expanded', 'true');
  await expect.poll(() => api.sent('GET', '/api/sources').at(-1)?.query.get('visibility')).toBe('private');
  await expect(page.getByRole('region', { name: 'Private' }).getByRole('link', { name: 'Mississauga Library · events' })).toBeVisible();
});

test('sorting is kept in the address and sent with the request', async ({ page, api }) => {
  const sources = new SourcesPage(page);
  await sources.open();

  await page.getByRole('combobox', { name: 'Sort' }).selectOption({ label: 'Score, high first' });

  await expect(page).toHaveURL(/sort=-score/);
  await expect.poll(() => api.sent('GET', '/api/sources').at(-1)?.query.get('sort')).toBe('-score');
});

test('views open their address, and the current view can be saved under a name', async ({ page, api }) => {
  api.json('POST', '/api/views', { id: 'view_2', name: 'Private by score', query: 'visibility=private&sort=-score', builtIn: false, count: 12 });
  const sources = new SourcesPage(page);
  await sources.open('/sources?visibility=private&sort=-score');

  await expect(sources.views.getByRole('link', { name: /^Favourites\s*3$/ })).toHaveAttribute('href', '/sources?favourite=true');
  await expect(sources.views.getByRole('link', { name: /^Peel libraries by score\s*41$/ })).toBeVisible();

  await page.getByRole('button', { name: 'Save view' }).click();
  const dialog = page.getByRole('dialog', { name: 'Save this view' });
  await dialog.getByRole('textbox', { name: 'Name' }).fill('Private by score');
  await dialog.getByRole('button', { name: 'Save view' }).click();

  await expect.poll(() => api.sent('POST', '/api/views')[0]?.body).toEqual({ name: 'Private by score', query: 'visibility=private&sort=-score' });
});

test('sources dragged onto a collection are added to it, and Move to does the same from the keyboard', async ({ page, api }) => {
  api.json('POST', '/api/sources/bulk', { changed: 1, failed: [], undo: { sources: [], collection: { id: 'col_1', sourceIds: [] } } });
  const sources = new SourcesPage(page);
  await sources.open();
  await expect(sources.overview).toBeVisible();
  await expect(sources.rows()).toHaveCount(4);

  await sources.row('Mississauga Library · events').dragTo(sources.collections.getByRole('link', { name: /To fix this weekend/ }));
  await expect.poll(() => api.sent('POST', '/api/sources/bulk')[0]?.body).toEqual({ ids: ['src_0001'], action: 'collect', value: 'col_1' });
  await expect(page.getByText('Added 1 source to “To fix this weekend”.')).toBeVisible();

  await sources.select('Trillium Health · prenatal classes');
  await sources.bulkBar.getByRole('button', { name: 'Move to…' }).click();
  await page.getByRole('menuitem', { name: 'To fix this weekend' }).click();
  await expect.poll(() => api.sent('POST', '/api/sources/bulk')).toHaveLength(2);
  expect(api.sent('POST', '/api/sources/bulk')[1].body).toEqual({ ids: ['src_0005'], action: 'collect', value: 'col_1' });
});

test('sources dropped on a tag are tagged', async ({ page, api }) => {
  api.json('GET', '/api/sources', { ...PAGE, choices: { ...PAGE.choices, tags: ['drop-in', 'peel'] } });
  api.json('POST', '/api/sources/bulk', { changed: 1, failed: [], undo: { sources: [] } });
  const sources = new SourcesPage(page);
  await sources.open();
  await expect(sources.rows()).toHaveCount(4);

  await sources.row('Mississauga Library · events').hover();
  await page.mouse.down();
  await page.mouse.move(200, 200, { steps: 4 });
  const target = page.getByRole('region', { name: 'Drop to change' }).getByText('Tag #drop-in');
  await target.hover();
  await page.mouse.up();
  await expect.poll(() => api.sent('POST', '/api/sources/bulk')[0]?.body).toEqual({ ids: ['src_0001'], action: 'tag', value: 'drop-in' });
});

test('the selected sources can be exported from the action bar', async ({ page }) => {
  const sources = new SourcesPage(page);
  await sources.open();
  await sources.select('Trillium Health · prenatal classes');
  await sources.bulkBar.getByRole('button', { name: 'More' }).click();
  await page.getByRole('menuitem', { name: 'Export…' }).click();
  await expect(page.getByRole('dialog', { name: 'Export sources' })).toContainText('1 selected source');
});

test('a new collection is created from the panel', async ({ page, api }) => {
  api.json('POST', '/api/collections', { id: 'col_2', name: 'Prenatal classes, best of', count: 0 });
  const sources = new SourcesPage(page);
  await sources.open();

  await sources.collections.getByRole('button', { name: 'New collection' }).click();
  const dialog = page.getByRole('dialog', { name: 'New collection' });
  await dialog.getByRole('textbox', { name: 'Name' }).fill('Prenatal classes, best of');
  await dialog.getByRole('button', { name: 'Create collection' }).click();

  await expect.poll(() => api.sent('POST', '/api/collections')[0]?.body).toEqual({ name: 'Prenatal classes, best of' });
});

test('the keyboard searches, moves through rows, selects and marks a favourite', async ({ page, api }) => {
  api.json('POST', '/api/sources/bulk', done(1));
  const sources = new SourcesPage(page);
  await sources.open();
  await expect(sources.rows()).toHaveCount(4);

  await page.locator('body').press('/');
  await expect(sources.search).toBeFocused();
  await sources.search.press('Escape');
  await page.locator('body').press('j');
  await page.locator('body').press('j');
  await page.locator('body').press('x');
  await expect(sources.bulkBar).toContainText('1 selected');
  await page.locator('body').press('f');

  await expect.poll(() => api.sent('POST', '/api/sources/bulk')[0]?.body).toEqual({ ids: ['src_0004'], action: 'favourite', value: null });
  await page.locator('body').press('?');
  await expect(page.getByRole('dialog', { name: 'Keyboard shortcuts' })).toBeVisible();
});

test('the overview counts the catalog and says what changed since the last visit, each opening those sources', async ({ page, api }) => {
  await page.addInitScript(() => localStorage.setItem('fonti.sources.lastVisit', '2026-12-16T10:00:00.000Z'));
  const sources = new SourcesPage(page);
  await sources.open();

  await expect.poll(() => api.sent('GET', '/api/sources/overview')[0]?.query.get('since')).toBe('2026-12-16T10:00:00.000Z');
  await expect(sources.overview.getByRole('link', { name: '12 private' })).toHaveAttribute('href', '/sources?visibility=private');
  await expect(sources.overview.getByRole('link', { name: '7 failing' })).toHaveAttribute('href', '/sources?health=attention,failing');
  await expect(sources.overview).toContainText('Since your last visit');
  await expect(sources.overview.getByRole('link', { name: '2 stopped working' })).toBeVisible();

  await sources.overview.getByRole('link', { name: /recovered$/ }).click();
  await expect.poll(() => api.sent('GET', '/api/sources').at(-1)?.query.get('changed')).toBe('recovered');
  expect(api.sent('GET', '/api/sources').at(-1)?.query.get('since')).toBe('2026-12-16T10:00:00.000Z');
  await expect(sources.chip('Recovered since your last visit')).toBeVisible();

  await page.getByRole('button', { name: 'Remove filter Recovered since your last visit' }).click();
  await expect(page).toHaveURL(/\/sources$/);
});

test('an export leaves out private sources and says how many', async ({ page, api }) => {
  api.json('GET', '/api/sources/export', { exportedAt: '2026-12-18T12:00:00Z', leftOut: 12, sources: [{ id: 'src_0001' }] });
  const sources = new SourcesPage(page);
  await sources.open('/sources?tag=peel');

  await page.getByRole('button', { name: 'Export' }).first().click();
  const dialog = page.getByRole('dialog', { name: 'Export sources' });
  await expect(dialog.getByRole('checkbox', { name: 'Include private sources' })).not.toBeChecked();
  const download = page.waitForEvent('download');
  await dialog.getByRole('button', { name: 'Export' }).click();

  expect((await download).suggestedFilename()).toBe('fonti-sources.json');
  expect(api.sent('GET', '/api/sources/export')[0].query.get('tag')).toBe('peel');
  await expect(page.getByText('Exported 1 source. 12 private sources were left out.')).toBeVisible();
});

test('the chosen fields and density are kept on this computer', async ({ page }) => {
  const sources = new SourcesPage(page);
  await sources.open();

  await page.getByRole('radio', { name: 'Dense' }).check();
  await page.getByRole('button', { name: /^Fields/ }).click();
  await page.getByRole('checkbox', { name: 'Tags' }).uncheck();
  await page.reload();

  await expect(page.getByRole('radio', { name: 'Dense' })).toBeChecked();
  await expect(sources.row('Bump & Baby Mississauga · members')).not.toContainText('#members');
});

test('a collection opened with no sort keeps the order the owner gives it, by keyboard or by dragging', async ({ page, api }) => {
  api.json('POST', '/api/collections/col_1/order', { ids: [] });
  // Tall enough that dragging needs no scroll: a scroll under a moving pointer lands it on the wrong row.
  await page.setViewportSize({ width: 1280, height: 2000 });
  const sources = new SourcesPage(page);
  await sources.open('/sources?collection=col_1');
  await expect(sources.collections.getByRole('link', { name: /To fix this weekend/ })).toBeVisible();
  await expect(sources.overview).toBeVisible();
  await expect(page.getByText(/^In your order\./)).toBeVisible();

  const loads = api.sent('GET', '/api/sources').length;
  await page.locator('body').press('j');
  await page.locator('body').press('Alt+ArrowDown');
  await expect.poll(() => api.sent('POST', '/api/collections/col_1/order')[0]?.body).toEqual({ ids: ['src_0004', 'src_0001', 'src_0005', 'src_0007'] });
  await expect(page.getByText('Moved Mississauga Library · events to place 2.')).toBeVisible();
  await expect.poll(() => api.sent('GET', '/api/sources').length).toBeGreaterThan(loads);

  await sources.row('Bump & Baby Mississauga · members').dragTo(sources.row('Mississauga Library · events'));
  await expect.poll(() => api.sent('POST', '/api/collections/col_1/order')).toHaveLength(2);
  expect(api.sent('POST', '/api/collections/col_1/order')[1].body).toEqual({ ids: ['src_0007', 'src_0001', 'src_0004', 'src_0005'] });
});

test('the drawer moves through the list with Previous and Next, and closing it keeps the list as it was', async ({ page, api }) => {
  api.json('GET', '/api/sources/src_0004', details(PEEL));
  api.json('GET', '/api/sources/src_0005', details(TRILLIUM));
  const sources = new SourcesPage(page);
  await sources.open('/sources?tag=peel');
  await sources.select('Mississauga Library · events');

  await sources.list.getByRole('link', { name: 'Peel Public Health · prenatal classes' }).click();
  const steps = sources.drawer.getByRole('navigation', { name: 'Move through the list' });
  await expect(steps).toContainText('2 of 4');
  await steps.getByRole('link', { name: 'Next' }).click();
  await expect(sources.drawer.getByRole('heading', { name: /Trillium Health/ })).toBeVisible();
  await expect(page).toHaveURL(/\/sources\/src_0005\?tag=peel/);

  await sources.drawer.getByRole('button', { name: 'Close' }).last().click();
  await expect(page).toHaveURL(/\/sources\?tag=peel$/);
  await expect(sources.bulkBar).toContainText('1 selected');
});
