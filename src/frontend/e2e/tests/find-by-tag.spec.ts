// Acceptance Test
// Traces to: L2-079, L2-078, L2-077, L2-074, L2-058, L2-059
// Description: Find by tag finds sources, job runs and campaigns by the tags they must have and
// the tags to leave out, with all or any of them; narrows by text and by record type; keeps the
// search in the address; opens a record and comes back; and tells its states apart in words.

import { expect, test } from '../fixtures/api';
import { DESIGN_TAGS, RECORDS, fillTagged, findTagged, tagId } from '../fixtures/tagged';
import { TagsPage } from '../pages/tags.page';

const [PRENATAL, TORONTO, ONLINE, LIBRARY] = ['Prenatal', 'Toronto', 'Online', 'Library'].map(tagId);

test('the design’s example finds five records, then three without Online, then eight with any of them', async ({ page, api }) => {
  fillTagged(api);
  const screen = new TagsPage(page);
  await screen.open('/tags');

  await expect(screen.query).toHaveText('No tags chosen — showing everything');
  await expect(screen.kinds).toHaveText(['Sources 7', 'Jobs 4', 'Campaigns 3']);
  await expect(screen.summary).toHaveText('14 records, no tags chosen');
  await expect(screen.titles).toHaveCount(14);

  await screen.choose('pren');
  await screen.popular('Toronto').click();

  await expect(page.getByRole('radio', { name: 'All of them · AND' })).toBeChecked();
  await expect(screen.query).toHaveText('tags has all ("Prenatal", "Toronto")');
  await expect(screen.kinds).toHaveText(['Sources 2', 'Jobs 2', 'Campaigns 1']);
  await expect(screen.summary).toHaveText('5 records tagged with all of ‘Prenatal’ and ‘Toronto’');
  await expect(screen.titles).toHaveText([
    'Mount Sinai · prenatal classes',
    'Toronto Public Health · prenatal classes',
    'Mount Sinai · prenatal classes',
    'Toronto Public Health · prenatal classes',
    'Pregnancy and the early years in the GTA',
  ]);

  await screen.choose('onl', true);

  await expect(screen.query).toHaveText('tags has all ("Prenatal", "Toronto") and not tags has "Online"');
  await expect(screen.kinds).toHaveText(['Sources 1', 'Jobs 1', 'Campaigns 1']);
  await expect(screen.summary).toHaveText('3 records tagged with all of ‘Prenatal’ and ‘Toronto’, leaving out ‘Online’');
  await expect(screen.titles).toHaveCount(3);

  await page.getByRole('radio', { name: 'Any of them · OR' }).check();

  await expect(screen.query).toHaveText('tags has any ("Prenatal", "Toronto") and not tags has "Online"');
  await expect(screen.kinds).toHaveText(['Sources 4', 'Jobs 3', 'Campaigns 1']);
  await expect(screen.summary).toHaveText('8 records tagged with any of ‘Prenatal’ or ‘Toronto’, leaving out ‘Online’');
  await expect(screen.titles).toHaveCount(8);
  await expect(page).toHaveURL(new RegExp(`/tags\\?has=${PRENATAL},${TORONTO}&not=${ONLINE}&match=any$`));
  const sent = api.sent('GET', '/api/tagged').at(-1)!.query;
  expect([sent.get('has'), sent.get('not'), sent.get('match')]).toEqual([`${PRENATAL},${TORONTO}`, ONLINE, 'any']);
});

test('Tagged with offers the tags that are not chosen, and the keyboard chooses, leaves out and removes them', async ({ page, api }) => {
  fillTagged(api);
  const screen = new TagsPage(page);
  await screen.open('/tags');
  await expect(screen.titles).toHaveCount(14);

  // With no text: the eight most used. With text: names that start with it, then the most used.
  await screen.picker.focus();
  await expect(screen.offered).toHaveCount(8);
  await expect(screen.offered.first()).toHaveAccessibleName('Toronto, on 8 records');
  await screen.picker.fill('O');
  await expect(screen.offered.first()).toHaveAccessibleName('Online, on 4 records');
  await expect(screen.offered.nth(1)).toHaveAccessibleName('Toronto, on 8 records');
  await expect(screen.offered.first()).toHaveAttribute('aria-selected', 'true');
  await expect(screen.offered.first().getByRole('button', { name: 'Leave out Online' })).toBeVisible();

  await screen.picker.press('ArrowDown');
  await expect(screen.offered.nth(1)).toHaveAttribute('aria-selected', 'true');
  await screen.picker.press('ArrowUp');
  await screen.picker.press('Escape');
  await expect(screen.offered).toHaveCount(0);
  await expect(screen.picker).toBeFocused();

  await screen.picker.press('ArrowDown');
  await screen.picker.press('Enter');
  await expect(page.getByRole('button', { name: 'Remove Online' })).toBeVisible();
  await expect(screen.picker).toHaveValue('');
  await expect(screen.picker).toBeFocused();

  // A chosen tag is no longer offered, in the list or under Popular.
  await screen.picker.fill('o');
  await expect(screen.offered.first()).toHaveAccessibleName('Toronto, on 8 records');
  await expect(screen.offered.filter({ hasText: 'Online' })).toHaveCount(0);
  await expect(screen.popular('Online')).toHaveCount(0);
  await screen.offered.first().getByRole('button', { name: 'Leave out Toronto' }).click();
  await expect(screen.query).toHaveText('tags has "Online" and not tags has "Toronto"');
  await expect(screen.summary).toHaveText('2 records tagged with ‘Online’, leaving out ‘Toronto’');

  // Backspace in the empty box takes the left-out tag first, then the last needed one.
  await screen.picker.press('Backspace');
  await expect(page.getByRole('button', { name: 'Stop leaving out Toronto' })).toHaveCount(0);
  await expect(screen.query).toHaveText('tags has "Online"');
  await page.getByRole('button', { name: 'Remove Online' }).click();
  await expect(screen.query).toHaveText('No tags chosen — showing everything');

  // Only left-out tags: every record that holds none of them, tagged or not.
  await screen.choose('pre', true);
  await expect(screen.query).toHaveText('not tags has "Prenatal"');
  await expect(screen.summary).toHaveText('7 records, leaving out ‘Prenatal’');
});

test('text and record types narrow the result, and each row shows what its kind shows', async ({ page, api }) => {
  fillTagged(api);
  const screen = new TagsPage(page);
  await screen.open(`/tags?has=${TORONTO}`);
  await expect(screen.kinds).toHaveText(['Sources 4', 'Jobs 3', 'Campaigns 1']);

  const sinai = screen.record('src_0002');
  await expect(sinai).toContainText('Source · Healthy · Private');
  await expect(sinai).toContainText('sinaihealth.example/patient-education');
  // The tag that was asked for comes first.
  await expect(sinai.getByRole('list', { name: 'Tags' }).getByRole('listitem')).toHaveText(['Toronto', 'Prenatal', 'Online']);
  await expect(screen.record('src_0007')).toContainText('Source · Awaiting review');
  await expect(screen.record('run_0002')).toContainText('Job · Failed');
  await expect(screen.record('run_0002')).toContainText('Started 20 min ago · HTTP 403 Forbidden');
  await expect(screen.record('run_0001')).toContainText('Started 30 min ago · 14 events');
  await expect(screen.record('cmp_0003')).toContainText('Campaign · Running');
  await expect(screen.record('cmp_0003')).toContainText('Campaign 3 · 233 sources found · started Dec 15');

  await screen.text.fill('PRENATAL');
  await expect(screen.kinds).toHaveText(['Sources 2', 'Jobs 2', 'Campaigns 1']);
  await screen.kind('Campaigns').click();

  // A kind that is off keeps its number, and only the kinds that are on are listed.
  await expect(screen.kind('Campaigns')).toHaveAttribute('aria-pressed', 'false');
  await expect(screen.kinds).toHaveText(['Sources 2', 'Jobs 2', 'Campaigns 1']);
  await expect(screen.summary).toHaveText('4 records tagged with ‘Toronto’, matching “PRENATAL” · sources and jobs only');
  await expect(screen.titles).toHaveCount(4);
  await expect(page).toHaveURL(new RegExp(`/tags\\?has=${TORONTO}&q=PRENATAL&kinds=source,job$`));

  await page.getByRole('button', { name: 'Clear search' }).click();
  await expect(screen.text).toHaveValue('');
  await expect(screen.text).toBeFocused();
  await expect(screen.summary).toHaveText('7 records tagged with ‘Toronto’ · sources and jobs only');
  await screen.kind('Campaigns').click();
  await expect(screen.titles).toHaveCount(8);
});

test('a record opens from its title, going back restores the search, and Manage tags opens a tag alone', async ({ page, api }) => {
  fillTagged(api);
  api.json('GET', '/api/runs/run_0001', {}, 404);
  const screen = new TagsPage(page);
  const search = `/tags?has=${PRENATAL},${TORONTO}&not=${ONLINE}&q=health&kinds=job,campaign`;
  await screen.open(search);
  await expect(screen.titles).toHaveText(['Toronto Public Health · prenatal classes']);
  await expect(page.getByRole('button', { name: 'Stop leaving out Online' })).toBeVisible();
  await expect(screen.text).toHaveValue('health');

  await screen.titles.first().click();
  await expect(page).toHaveURL(/\/jobs\/run_0001$/);
  await page.goBack();

  await expect(page).toHaveURL(new RegExp(search.replace('?', '\\?') + '$'));
  await expect(screen.titles).toHaveText(['Toronto Public Health · prenatal classes']);
  await expect(screen.kind('Sources')).toHaveAttribute('aria-pressed', 'false');
  await expect(screen.summary).toHaveText('1 record tagged with all of ‘Prenatal’ and ‘Toronto’, leaving out ‘Online’, matching “health” · jobs and campaigns only');

  // The source opens in its drawer on Sources and the campaign on its page.
  await screen.kind('Sources').click();
  await screen.text.fill('');
  await expect(screen.record('src_0001').getByRole('link')).toHaveAttribute('href', '/sources/src_0001');
  await expect(screen.record('cmp_0003').getByRole('link')).toHaveAttribute('href', '/campaigns/cmp_0003');

  await screen.tab('Manage tags').click();
  await page.getByRole('link', { name: 'Find records tagged Library' }).click();

  await expect(page).toHaveURL(new RegExp(`/tags\\?has=${LIBRARY}$`));
  await expect(screen.tab('Find by tag')).toHaveAttribute('aria-selected', 'true');
  await expect(screen.query).toHaveText('tags has "Library"');
  await expect(screen.summary).toHaveText('2 records tagged with ‘Library’');
});

test('Find by tag tells loading, an empty catalog, no answer, a failed search and no match apart', async ({ page, api }) => {
  api.json('GET', '/api/tags', DESIGN_TAGS);
  const release = api.hold('GET', '/api/tagged', findTagged(new URLSearchParams({ has: `${PRENATAL},${LIBRARY}` })));
  const screen = new TagsPage(page);
  await screen.open(`/tags?has=${PRENATAL},${LIBRARY}`);

  await expect(page.getByRole('tabpanel').getByRole('status').filter({ hasText: 'Loading' })).toBeAttached();
  await expect(screen.kinds).toHaveText(['Sources –', 'Jobs –', 'Campaigns –']);
  await expect(page.getByRole('heading', { name: 'Nothing has all of those tags' })).toBeHidden();
  release();
  await expect(page.getByRole('heading', { name: 'Nothing has all of those tags' })).toBeVisible();
  await expect(page.getByText('No record carries ‘Prenatal’ and ‘Library’ together.')).toBeVisible();

  // A result that is being replaced stays until the new one arrives.
  const any = api.hold('GET', '/api/tagged', findTagged(new URLSearchParams({ has: `${PRENATAL},${LIBRARY}`, match: 'any' })));
  await page.getByRole('button', { name: 'Match any of them instead' }).click();
  await expect(page.getByRole('radio', { name: 'Any of them · OR' })).toBeChecked();
  await expect(page.getByRole('heading', { name: 'Nothing has all of those tags' })).toBeVisible();
  any();
  await expect(screen.summary).toHaveText('9 records tagged with any of ‘Prenatal’ or ‘Library’');

  fillTagged(api);
  await screen.text.fill('swimming');
  await expect(page.getByRole('heading', { name: 'No records match' })).toBeVisible();
  await expect(page.getByText('Try fewer tags, another record type or a shorter search.')).toBeVisible();

  api.fail('GET', '/api/tagged');
  await screen.text.fill('');
  await expect(page.getByRole('heading', { name: 'Couldn’t reach Fonti.' })).toBeVisible();
  await expect(page.getByRole('tabpanel').getByText('fonti serve')).toBeVisible();

  api.json('GET', '/api/tagged', { title: 'Fonti hit an error' }, 500);
  await page.getByRole('button', { name: 'Try again' }).click();
  await expect(page.getByRole('heading', { name: 'Couldn’t search the catalog.' })).toBeVisible();
  await expect(page.getByRole('heading', { name: 'Couldn’t reach Fonti.' })).toBeHidden();

  fillTagged(api, []);
  await page.getByRole('button', { name: 'Try again' }).click();
  await expect(page.getByRole('heading', { name: 'Nothing to find yet' })).toBeVisible();
  await expect(page.getByRole('tabpanel').getByRole('link', { name: 'Go to sources' })).toHaveAttribute('href', '/sources');
  // The search is kept through all of it.
  await expect(screen.query).toHaveText('tags has any ("Prenatal", "Library")');
});

test('a long result is paged fifty rows at a time, and a tag that is gone leaves the search', async ({ page, api }) => {
  const centres = Array.from({ length: 120 }, (_, i) => ({ ...RECORDS[1], id: `src_${1001 + i}`, title: `Centre ${1001 + i}` }));
  fillTagged(api, [...centres, ...RECORDS.filter((r) => r.kind !== 'source')]);
  const screen = new TagsPage(page);
  await screen.open('/tags?has=tag_9999&page=2');

  // tag_9999 is not a tag: the search goes on without it.
  await expect(screen.query).toHaveText('No tags chosen — showing everything');
  await expect(page.getByText('Showing 51–100 of 127')).toBeVisible();
  await expect(screen.titles).toHaveCount(50);
  await expect(screen.titles.first()).toHaveText('Centre 1051');

  await page.getByRole('navigation', { name: 'Pages' }).getByRole('button', { name: 'Next' }).click();
  await expect(page.getByText('Showing 101–127 of 127')).toBeVisible();
  await expect(screen.titles).toHaveCount(27);
  await expect(page).toHaveURL(/\/tags\?page=3$/);
  expect(api.sent('GET', '/api/tagged').at(-1)!.query.get('page')).toBe('3');

  // A new search starts on its first page.
  await screen.choose('earlyon');
  await expect(page.getByText('Showing 1–50 of 121')).toBeVisible();
  await expect(page).toHaveURL(new RegExp(`/tags\\?has=${tagId('EarlyON')}$`));
});
