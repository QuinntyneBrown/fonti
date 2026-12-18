// Acceptance Test
// Traces to: L2-081, L2-079, L2-080, L2-059
// Description: Edit as query writes the search of the tag picker as a query and finds the same
// records; a typed query finds what the pills cannot, narrowed by the text and the record types;
// a query that Fonti cannot read shows what is wrong and where, and correcting it brings the
// records back; and Back to tags restores the picker's own search.

import { expect, test } from '../fixtures/api';
import { EXAMPLE } from '../fixtures/tag-queries';
import { fillTagged, tagId } from '../fixtures/tagged';
import { TagQueryPage } from '../pages/tag-query.page';
import { TagsPage } from '../pages/tags.page';

const [PRENATAL, TORONTO, ONLINE] = ['Prenatal', 'Toronto', 'Online'].map(tagId);
const BROKEN = 'tags has all ("Prenatal", "Toronot") and not';

test('Edit as query writes the pills as a query that finds the same records, and Back to tags restores them', async ({
  page,
  api,
}) => {
  fillTagged(api);
  const [screen, query] = [new TagsPage(page), new TagQueryPage(page)];
  await screen.open(`/tags?has=${PRENATAL},${TORONTO}&not=${ONLINE}&match=any`);
  await expect(screen.titles).toHaveCount(8);
  const found = await screen.titles.allTextContents();
  const tagsOf = (id: string) =>
    screen.record(id).getByRole('list', { name: 'Tags' }).getByRole('listitem');
  // The tag the pills asked for comes first.
  await expect(tagsOf('src_0003')).toHaveText(['Toronto', 'EarlyON', 'Drop-in', 'Free', 'Newborn']);

  await query.editAsQuery.click();

  await expect(query.editor).toBeFocused();
  await expect(query.editor).toHaveValue(
    'tags has any ("Prenatal", "Toronto") and not tags has "Online"',
  );
  await expect(query.editor).toHaveAccessibleDescription(
    /^AND · OR · NOT · \( \) — tags has "Free"/,
  );
  await expect(screen.picker).toHaveCount(0);
  await expect(page.getByRole('radio', { name: 'Any of them · OR' })).toHaveCount(0);
  await expect(screen.summary).toHaveText('8 records match the query');
  await expect(screen.kinds).toHaveText(['Sources 4', 'Jobs 3', 'Campaigns 1']);
  await expect(screen.titles).toHaveText(found);
  // A query asks for no tag by its pill, so a row's tags keep their order.
  await expect(tagsOf('src_0003')).toHaveText(['EarlyON', 'Toronto', 'Drop-in', 'Free', 'Newborn']);
  const sent = api.sent('GET', '/api/tagged').at(-1)!.query;
  expect([sent.get('query'), sent.get('has'), sent.get('not'), sent.get('match')]).toEqual([
    'tags has any ("Prenatal", "Toronto") and not tags has "Online"',
    null,
    null,
    null,
  ]);

  // Whatever is typed, also what cannot be read, leaves the picker's search as it was.
  await query.editor.fill(BROKEN);
  await expect(query.problem).toBeVisible();
  await query.backToTags.click();

  await expect(query.editAsQuery).toBeFocused();
  await expect(page.getByRole('radio', { name: 'Any of them · OR' })).toBeChecked();
  await expect(page.getByRole('button', { name: 'Remove Prenatal' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Remove Toronto' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Stop leaving out Online' })).toBeVisible();
  await expect(screen.summary).toHaveText(
    '8 records tagged with any of ‘Prenatal’ or ‘Toronto’, leaving out ‘Online’',
  );
  await expect(screen.titles).toHaveText(found);
  await expect(page).toHaveURL(
    new RegExp(`/tags\\?has=${PRENATAL},${TORONTO}&not=${ONLINE}&match=any$`),
  );

  // Opening the editor again starts from the picker's search, not from what was typed.
  await page.getByRole('radio', { name: 'All of them · AND' }).check();
  await page.getByRole('button', { name: 'Stop leaving out Online' }).click();
  await query.editAsQuery.click();
  await expect(query.editor).toHaveValue('tags has all ("Prenatal", "Toronto")');
  await expect(screen.titles).toHaveCount(5);
});

test('with no tag chosen the query is empty and finds every record', async ({ page, api }) => {
  fillTagged(api);
  const [screen, query] = [new TagsPage(page), new TagQueryPage(page)];
  await screen.open('/tags');
  await expect(screen.titles).toHaveCount(14);

  await query.editAsQuery.click();

  await expect(query.editor).toHaveValue('');
  await expect(screen.summary).toHaveText('14 records match the query');
  await expect(screen.kinds).toHaveText(['Sources 7', 'Jobs 4', 'Campaigns 3']);
  await expect(page).toHaveURL(/\/tags\?query=$/);
  expect(api.sent('GET', '/api/tagged').at(-1)!.query.get('query')).toBe('');
});

test('the design’s query finds two sources and the failed job, and the text and the record types narrow it', async ({
  page,
  api,
}) => {
  fillTagged(api);
  const [screen, query] = [new TagsPage(page), new TagQueryPage(page)];
  await screen.open(`/tags?has=${PRENATAL},${TORONTO}`);
  await query.editAsQuery.click();

  await query.editor.fill(EXAMPLE);

  await expect(screen.summary).toHaveText('3 records match the query');
  await expect(screen.kinds).toHaveText(['Sources 2', 'Jobs 1', 'Campaigns 0']);
  await expect(screen.titles).toHaveText([
    'Mount Sinai · prenatal classes',
    'Toronto Public Health · prenatal classes',
    'Mount Sinai · prenatal classes',
  ]);
  await expect(screen.record('run_0002')).toContainText('Job · Failed');
  await expect(
    screen
      .record('run_0002')
      .getByRole('button', { name: 'Edit tags for Mount Sinai · prenatal classes' }),
  ).toBeVisible();

  // Sources off leaves the job, and Sources keeps its number.
  await screen.kind('Sources').click();
  await expect(screen.titles).toHaveText(['Mount Sinai · prenatal classes']);
  await expect(screen.kinds).toHaveText(['Sources 2', 'Jobs 1', 'Campaigns 0']);
  await expect(screen.summary).toHaveText('1 record matches the query · jobs and campaigns only');

  await screen.kind('Sources').click();
  await screen.text.fill('sinai');
  await expect(screen.summary).toHaveText('2 records match the query, matching “sinai”');
  await expect(screen.kinds).toHaveText(['Sources 1', 'Jobs 1', 'Campaigns 0']);
  const sent = api.sent('GET', '/api/tagged').at(-1)!.query;
  expect([sent.get('query'), sent.get('search')]).toEqual([EXAMPLE, 'sinai']);

  // The editor, its text and the rest of the search are in the address, so they survive loading the page again.
  await page.reload();
  await expect(query.editor).toHaveValue(EXAMPLE);
  await expect(screen.text).toHaveValue('sinai');
  await expect(screen.summary).toHaveText('2 records match the query, matching “sinai”');
  // The picker's search was kept beside the query all along.
  await query.backToTags.click();
  await expect(screen.summary).toHaveText(
    '2 records tagged with all of ‘Prenatal’ and ‘Toronto’, matching “sinai”',
  );
});

test('a query that cannot be read says what is wrong and where, and correcting it brings the records back', async ({
  page,
  api,
}) => {
  fillTagged(api);
  const [screen, query] = [new TagsPage(page), new TagQueryPage(page)];
  await screen.open('/tags');
  await query.editAsQuery.click();
  await query.editor.fill(EXAMPLE);
  await expect(screen.titles).toHaveCount(3);
  await expect(query.editor).not.toHaveAttribute('aria-invalid');

  await query.editor.fill(BROKEN);

  await expect(query.problem).toHaveText('No tag called “Toronot” at character 27');
  await expect(query.editor).toHaveAttribute('aria-invalid', 'true');
  await expect(query.editor).toHaveAccessibleDescription(
    /^No tag called “Toronot” at character 27 AND · OR · NOT/,
  );
  // The rows of the last result are gone.
  await expect(page.getByRole('heading', { name: 'Fix the query to see results' })).toBeVisible();
  await expect(screen.records).toHaveCount(0);
  await expect(screen.summary).toHaveCount(0);
  await expect(screen.kinds).toHaveText(['Sources 0', 'Jobs 0', 'Campaigns 0']);

  await query.editor.fill('tags has "Prenatal" and colour = plum');
  await expect(query.problem).toHaveText(
    'Unknown field “colour”. Use tags, kind, title or status at character 25',
  );
  await query.editor.fill('kind = job and title ~ "prenatal classes');
  await expect(query.problem).toHaveText('This quote is never closed at character 24');
  await query.editor.fill('tags has "Prenatal" and');
  await expect(query.problem).toHaveText('The query ends too early at character 24');
  await expect(page.getByRole('heading', { name: 'Fix the query to see results' })).toBeVisible();

  await query.editor.fill(EXAMPLE);

  await expect(query.problem).toHaveCount(0);
  await expect(query.editor).not.toHaveAttribute('aria-invalid');
  await expect(screen.titles).toHaveCount(3);
  await expect(screen.kinds).toHaveText(['Sources 2', 'Jobs 1', 'Campaigns 0']);
  // The page was not loaded again: the tags were read once.
  expect(api.sent('GET', '/api/tags')).toHaveLength(1);

  // A query that reads but finds nothing is not an error.
  await query.editor.fill('tags has "Twins"');
  await expect(page.getByRole('heading', { name: 'No records match' })).toBeVisible();
  await expect(
    page.getByText('Try a wider query, another record type or a shorter search.'),
  ).toBeVisible();
  await expect(query.problem).toHaveCount(0);
});

test('the query editor fits a phone, and Fonti not answering keeps the query', async ({
  page,
  api,
}) => {
  fillTagged(api);
  await page.setViewportSize({ width: 320, height: 720 });
  const [screen, query] = [new TagsPage(page), new TagQueryPage(page)];
  await screen.open(`/tags?query=${encodeURIComponent(BROKEN)}`);

  await expect(query.problem).toBeVisible();
  expect(
    await page.evaluate(
      () => document.documentElement.scrollWidth <= document.documentElement.clientWidth,
    ),
  ).toBe(true);

  api.fail('GET', '/api/tagged');
  await query.editor.fill(EXAMPLE);
  await expect(page.getByRole('heading', { name: 'Couldn’t reach Fonti.' })).toBeVisible();
  await expect(query.problem).toHaveCount(0);
  await expect(query.editor).toHaveValue(EXAMPLE);

  fillTagged(api);
  await page.getByRole('button', { name: 'Try again' }).click();
  await expect(screen.titles).toHaveCount(3);
});
