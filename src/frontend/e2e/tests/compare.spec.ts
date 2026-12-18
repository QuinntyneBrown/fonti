// Acceptance Test
// Traces to: L2-075, L2-064, L2-074, L2-076
// Description: 2 to 4 sources are compared side by side with their score and its four parts,
// health, events written, last run, type, topics, visibility and the owner's marks, the best of each
// row marked in words and a private source labelled "Private". A source can be removed; with fewer
// than two it says how to choose. Possible duplicates are listed by domain with each score, and
// keeping one rejects the others after a confirm, saying how many were rejected and which failed.

import type { BulkResultDto } from '@fonti/api';
import { expect, test, type FakeApi } from '../fixtures/api';
import { LIBRARY, PEEL, details } from '../fixtures/sources';
import { DUPLICATES } from '../fixtures/troubleshoot';
import { ComparePage } from '../pages/compare.page';

const LIBRARY_DETAILS = details({ ...LIBRARY, favourite: true, rating: 4, visibility: 'public' }, { eventsWritten: 212 });
const PEEL_DETAILS = details(
  { ...PEEL, visibility: 'private', health: 62 },
  { eventsWritten: 340, score: { total: 31, reliability: 62, yield: 70, freshness: 0, completeness: 55 } },
);

function fill(api: FakeApi): void {
  api.json('GET', '/api/sources/src_0001', LIBRARY_DETAILS);
  api.json('GET', '/api/sources/src_0004', PEEL_DETAILS);
}

test('shows two sources side by side and marks the best of each row in words', async ({ page, api }) => {
  fill(api);
  const compare = new ComparePage(page);
  await compare.open('?ids=src_0001,src_0004');

  await expect(compare.heading).toHaveText('Compare sources');
  await expect(compare.table.getByRole('columnheader', { name: /Mississauga Library · events/ })).toBeVisible();
  await expect(compare.table.getByRole('link', { name: 'Peel Public Health · prenatal classes' })).toHaveAttribute('href', '/sources/src_0004');

  await expect(compare.cells('Score').nth(0)).toHaveText(/82\s*Best/);
  await expect(compare.cells('Score').nth(1)).toHaveText('31');
  await expect(compare.cells('Reliability · 40%').nth(0)).toHaveText(/100\s*Best/);
  await expect(compare.cells('Yield · 25%').nth(1)).toHaveText(/70\s*Best/);
  await expect(compare.cells('Freshness · 20%').nth(0)).toContainText('Best');
  await expect(compare.cells('Completeness · 15%').nth(1)).toContainText('Best');
  await expect(compare.cells('Health').nth(0)).toHaveText(/100%.*Best/);
  await expect(compare.cells('Events written').nth(1)).toHaveText(/340\s*Best/);
  await expect(compare.cells('Type').nth(1)).toHaveText('Web page');
  await expect(compare.cells('Topics').nth(0)).toHaveText('Pregnancy and the early years in the GTA');
  await expect(compare.cells('Visibility').nth(0)).toHaveText('Public');
  await expect(compare.cells('Visibility').nth(1)).toHaveText('Private');
  await expect(compare.cells('Favourite').nth(0)).toHaveText('Favourite');
  await expect(compare.cells('Favourite').nth(1)).toHaveText('No');
  await expect(compare.cells('Rating').nth(0)).toHaveText(/4 of 5\s*Best/);
  await expect(compare.cells('Rating').nth(1)).toHaveText('Not rated');
  await expect(compare.cells('Last run').nth(0)).not.toBeEmpty();
});

test('removing a source leaves fewer than two, so it says how to choose', async ({ page, api }) => {
  fill(api);
  const compare = new ComparePage(page);
  await compare.open('?ids=src_0001,src_0004');

  await page.getByRole('button', { name: 'Remove Peel Public Health · prenatal classes from the comparison' }).click();

  await expect(page).toHaveURL(/ids=src_0001$/);
  await expect(page.getByRole('heading', { name: 'Choose 2 to 4 sources to compare' })).toBeVisible();
  await expect(page.getByText('Select 2 to 4 sources in the Sources list and choose Compare.')).toBeVisible();
  await expect(page.getByRole('link', { name: 'Go to sources' })).toHaveAttribute('href', '/sources');
});

test('says when a source could not be loaded', async ({ page, api }) => {
  fill(api);
  api.json('GET', '/api/sources/src_0004', { title: 'Broken' }, 500);
  const compare = new ComparePage(page);
  await compare.open('?ids=src_0001,src_0004');

  await expect(page.getByRole('heading', { name: 'Couldn’t load these sources.' })).toBeVisible();
  fill(api);
  await page.getByRole('button', { name: 'Try again' }).click();
  await expect(compare.table).toBeVisible();
});

test('lists possible duplicates by domain with each score, and keeping one rejects the others', async ({ page, api }) => {
  api.json('GET', '/api/sources/duplicates', DUPLICATES);
  const compare = new ComparePage(page);
  await compare.open('?tab=duplicates');

  await expect(compare.tab('Possible duplicates')).toHaveAttribute('aria-selected', 'true');
  const library = compare.set('torontopubliclibrary.example');
  await expect(library.getByRole('listitem')).toHaveCount(3);
  await expect(library.getByRole('listitem').filter({ hasText: 'events feed' })).toContainText('Score 88');
  await expect(library.getByRole('listitem').filter({ hasText: 'calendar' })).toContainText('Not scored');
  await expect(compare.set('peelregion.example')).toBeVisible();

  const result: BulkResultDto = {
    changed: 1,
    failed: [{ id: 'src_0033', name: 'Toronto Public Library · calendar', reason: 'It is running.' }],
    undo: null,
  };
  api.json('POST', '/api/sources/src_0031/keep', result);
  api.json('GET', '/api/sources/duplicates', DUPLICATES.slice(1));
  await library.getByRole('listitem').filter({ hasText: 'events feed' }).getByRole('button', { name: 'Keep this one' }).click();
  const confirm = compare.confirm('Keep Toronto Public Library · events feed?');
  await expect(confirm).toContainText('Duplicate of src_0031');
  await confirm.getByRole('button', { name: 'Keep this one' }).click();

  await expect(confirm).toBeHidden();
  await expect(compare.toast('Kept Toronto Public Library · events feed and rejected 1 other.')).toBeVisible();
  await expect(page.getByRole('alert')).toContainText('Toronto Public Library · calendar: It is running.');
  await expect(library).toBeHidden();
  expect(api.sent('POST', '/api/sources/src_0031/keep')[0].body).toEqual({ others: ['src_0032', 'src_0033'] });
});

test('with no possible duplicates it says so', async ({ page, api }) => {
  api.json('GET', '/api/sources/duplicates', []);
  const compare = new ComparePage(page);
  await compare.open('?ids=src_0001');

  await compare.tab('Possible duplicates').click();

  await expect(page.getByRole('heading', { name: 'No possible duplicates' })).toBeVisible();
});
