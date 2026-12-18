// Acceptance Test
// Traces to: L2-082, L2-078, L2-079, L2-058, L2-059
// Description: a row of Manage tags merges its tag into another or deletes it; each dialog says
// what will change before the owner confirms, changes nothing when it is dismissed or fails, and
// after it succeeds both tabs, the numbers, the search and the focus follow, also after a reload.

import AxeBuilder from '@axe-core/playwright';
import { expect, test } from '../fixtures/api';
import { FakeTagCatalog } from '../fixtures/tag-removal';
import { tagId } from '../fixtures/tagged';
import { WEEKEND } from '../fixtures/tags';
import { TagRemovalPage } from '../pages/tag-removal.page';

const [DROP_IN, DROP_INS, PEEL, PRENATAL, TORONTO, TWINS] = ['Drop-in', 'Drop-ins', 'Peel', 'Prenatal', 'Toronto', 'Twins'].map(tagId);

test('each row has named actions with tooltips, and Merge tags says which tag stays and what changes before it is confirmed', async ({ page, api }) => {
  const catalog = new FakeTagCatalog(api);
  const merge = catalog.canMerge('Drop-ins', 'Drop-in');
  const screen = new TagRemovalPage(page);
  await screen.open();

  const actions = screen.row('Twins').getByRole('button');
  await expect(actions).toHaveCount(3);
  await expect(actions.nth(0)).toHaveAccessibleName('Rename or edit Twins');
  await expect(actions.nth(1)).toHaveAccessibleName('Merge Twins into another tag');
  await expect(actions.nth(2)).toHaveAccessibleName('Delete Twins');
  await expect(actions.nth(1)).toHaveAttribute('title', 'Merge into another tag');
  await expect(actions.nth(2)).toHaveAttribute('title', 'Delete');

  await screen.find('Drop-ins').focus();
  await page.keyboard.press('Tab');
  await page.keyboard.press('Tab');
  await expect(screen.merge('Drop-ins')).toBeFocused();
  await page.keyboard.press('Enter');

  await expect(screen.mergeDialog).toBeVisible();
  await expect(screen.mergeInto).toBeFocused();
  await expect(screen.mergeInto).toHaveValue(DROP_IN);
  await expect(screen.mergeInto.getByRole('option')).toHaveCount(13);
  await expect(screen.mergeInto.getByRole('option', { name: 'Drop-ins' })).toHaveCount(0);
  await expect(screen.pills).toHaveText(['Drop-ins', 'Drop-in']);
  await expect(screen.mergeDialog.getByRole('img', { name: 'into' })).toBeVisible();
  await expect(screen.effect).toHaveText('2 records will change to Drop-in. 1 already has both, so it keeps one. Drop-in stays; Drop-ins is removed.');
  await expect(screen.button('Merge')).toBeEnabled();

  await screen.mergeInto.selectOption({ label: 'Twins' });
  await expect(screen.pills).toHaveText(['Drop-ins', 'Twins']);
  await expect(screen.effect).toHaveText('2 records will change to Twins. Twins stays; Drop-ins is removed.');

  await page.keyboard.press('Escape');
  await expect(screen.mergeDialog).toBeHidden();
  await expect(screen.merge('Drop-ins')).toBeFocused();

  await screen.merge('Twins').click();
  await expect(screen.mergeInto).toHaveValue(tagId('Breastfeeding'));
  await expect(screen.effect).toHaveText('Nothing is tagged with Twins, so no records change. Breastfeeding stays; Twins is removed.');
  await screen.button('Cancel').click();
  await expect(screen.mergeDialog).toBeHidden();
  await expect(screen.merge('Twins')).toBeFocused();

  await expect(screen.names).toHaveCount(14);
  expect(api.sent('POST', merge)).toHaveLength(0);
});

test('merging Drop-ins into Drop-in leaves four records that each hold it once, and the search follows, also after a reload', async ({ page, api }) => {
  const catalog = new FakeTagCatalog(api);
  const merge = catalog.canMerge('Drop-ins', 'Drop-in');
  const screen = new TagRemovalPage(page);
  await screen.open(`/tags?has=${DROP_INS},${PEEL}&not=${DROP_IN}`);
  await expect(screen.summary).toHaveText('1 record tagged with all of ‘Drop-ins’ and ‘Peel’, leaving out ‘Drop-in’');
  await screen.tab('Manage tags').click();
  await expect(screen.row('Drop-ins').getByRole('cell')).toContainText(['Sources 1', 'Jobs 0', 'Campaigns 1']);
  await expect(screen.row('Drop-in').getByRole('cell')).toContainText(['Sources 2', 'Jobs 0', 'Campaigns 1']);

  await screen.merge('Drop-ins').click();
  await expect(screen.effect).toContainText('2 records will change to Drop-in.');
  await screen.button('Merge').dblclick();

  await expect(screen.mergeDialog).toBeHidden();
  await expect(screen.toast('Merged “Drop-ins” into “Drop-in”.')).toBeVisible();
  await expect(screen.subtitle).toHaveText('Only you · 13 tags across sources, jobs and campaigns');
  await expect(screen.names).toHaveText(['Toronto', 'Prenatal', 'Free', 'Drop-in', 'Online', 'Peel', 'Newborn', 'Breastfeeding', 'EarlyON', 'Library', 'Postpartum', 'For fathers', 'Twins']);
  await expect(screen.row('Drop-in').getByRole('cell')).toContainText(['Sources 3', 'Jobs 0', 'Campaigns 1']);
  // Drop-ins was the ninth row; the row that is ninth now has the focus.
  await expect(screen.find('EarlyON')).toBeFocused();
  expect(api.sent('POST', merge).map((r) => r.body)).toEqual([{ into: DROP_IN }]);

  // The search used Drop-ins and left Drop-in out: it now needs Drop-in.
  await expect(page).toHaveURL(new RegExp(`has=${DROP_IN},${PEEL}`));
  await expect(page).not.toHaveURL(/not=/);
  await screen.tab('Find by tag').click();
  await expect(screen.summary).toHaveText('2 records tagged with all of ‘Drop-in’ and ‘Peel’');
  await screen.picker.fill('drop');
  await expect(screen.offered).toHaveCount(0);
  await screen.picker.fill('');

  await page.reload();
  await expect(screen.summary).toHaveText('2 records tagged with all of ‘Drop-in’ and ‘Peel’');
  await expect(screen.titles).toHaveText(['Brampton Library · storytimes', 'Pregnancy and the early years in the GTA']);

  await screen.tab('Manage tags').click();
  await expect(screen.names).toHaveCount(13);
  await screen.find('Drop-in').click();
  await expect(screen.summary).toHaveText('4 records tagged with ‘Drop-in’');
  await expect(screen.kinds).toHaveText(['Sources 3', 'Jobs 0', 'Campaigns 1']);
  await expect(screen.record('cmp_0001').locator('.tag-pill')).toHaveText(['Drop-in', 'Peel']);
  await expect(screen.record('src_0005').locator('.tag-pill')).toHaveText(['Drop-in', 'Library', 'Peel', 'Newborn']);
});

test('Delete says what loses the tag and which saved views filter by it, and only Delete tag removes it', async ({ page, api }) => {
  const catalog = new FakeTagCatalog(api, {
    Prenatal: [
      { name: 'Prenatal in Toronto', leavesOut: false },
      { name: 'Everything else', leavesOut: true },
    ],
  });
  const [prenatal, twins] = [catalog.canDelete('Prenatal'), catalog.canDelete('Twins')];
  const screen = new TagRemovalPage(page);
  await screen.open(`/tags?has=${PRENATAL},${TORONTO}`);
  await expect(screen.summary).toHaveText('5 records tagged with all of ‘Prenatal’ and ‘Toronto’');
  await screen.tab('Manage tags').click();
  await expect(page.getByText('2 unused')).toBeVisible();

  await screen.delete('Twins').click();
  const unused = screen.deleteDialog('Twins');
  await expect(screen.button('Keep it')).toBeFocused();
  await expect(screen.pills).toHaveText(['Twins']);
  await expect(screen.effect).toHaveText('Nothing is tagged with it. Every record stays — only the tag goes.');
  await page.keyboard.press('Escape');
  await expect(unused).toBeHidden();
  await expect(screen.delete('Twins')).toBeFocused();

  await screen.delete('Prenatal').click();
  const dialog = screen.deleteDialog('Prenatal');
  await expect(screen.button('Keep it')).toBeFocused();
  await expect(screen.effect).toHaveText('3 sources, 3 jobs and 1 campaign will lose this tag. Every record stays — only the tag goes.');
  await expect(dialog.getByText('2 saved views filter by this tag. Each keeps its filter:')).toBeVisible();
  await expect(dialog.getByRole('listitem')).toHaveText([
    'Prenatal in Toronto needs it, so it will find no sources.',
    'Everything else leaves it out, so it will stop leaving sources out.',
  ]);
  await screen.button('Keep it').click();
  await expect(dialog).toBeHidden();
  await expect(screen.delete('Prenatal')).toBeFocused();
  await expect(screen.names).toHaveCount(14);
  expect([...api.sent('DELETE', prenatal), ...api.sent('DELETE', twins)]).toHaveLength(0);

  // An unused tag, the last row: the focus goes to the row that is last now.
  await screen.delete('Twins').click();
  await screen.button('Delete tag').dblclick();
  await expect(unused).toBeHidden();
  await expect(screen.toast('Deleted “Twins”. Every record was kept.')).toBeVisible();
  await expect(screen.subtitle).toHaveText('Only you · 13 tags across sources, jobs and campaigns');
  await expect(page.getByText('1 unused')).toBeVisible();
  await expect(screen.find('For fathers')).toBeFocused();
  expect(api.sent('DELETE', twins)).toHaveLength(1);

  // A tag the search uses: it leaves the search, which the toast says, and every record stays.
  await screen.delete('Prenatal').click();
  await screen.button('Delete tag').click();
  await expect(screen.toast('Deleted “Prenatal”. Every record was kept. It left your search in Find by tag.')).toBeVisible();
  await expect(screen.names).toHaveText(['Toronto', 'Free', 'Online', 'Peel', 'Drop-in', 'Newborn', 'Breastfeeding', 'Drop-ins', 'EarlyON', 'Library', 'Postpartum', 'For fathers']);
  await expect(screen.row('Toronto').getByRole('cell')).toContainText(['Sources 4', 'Jobs 3', 'Campaigns 1']);
  await expect(screen.find('Free')).toBeFocused();
  await expect(page).toHaveURL(new RegExp(`has=${TORONTO}(&|$)`));

  await page.reload();
  await expect(screen.subtitle).toHaveText('Only you · 12 tags across sources, jobs and campaigns');
  await screen.tab('Find by tag').click();
  await expect(screen.summary).toHaveText('8 records tagged with ‘Toronto’');
  await expect(screen.record('src_0001').locator('.tag-pill')).toHaveText(['Toronto', 'Free']);
  await page.getByRole('button', { name: 'Remove Toronto' }).click();
  await expect(screen.summary).toHaveText('14 records, no tags chosen');
  await expect(screen.kinds).toHaveText(['Sources 7', 'Jobs 4', 'Campaigns 3']);
});

test('a merge or a delete that fails keeps its dialog, changes nothing and can be tried again', async ({ page, api }) => {
  const catalog = new FakeTagCatalog(api);
  const screen = new TagRemovalPage(page);
  await screen.open();
  const [merge, remove, use] = [`/api/tags/${DROP_INS}/merge`, `/api/tags/${TWINS}`, `/api/tags/${DROP_INS}/use`];

  // What will change cannot be read: nothing can be confirmed until it is.
  api.json('GET', use, { title: 'Broken' }, 500);
  await screen.merge('Drop-ins').click();
  await expect(screen.mergeDialog.getByRole('alert')).toHaveText('Couldn’t count the records. Fonti didn’t answer. Nothing changed.');
  await expect(screen.button('Merge')).toHaveCount(0);
  const counted = api.hold('GET', use, catalog.use('Drop-ins'));
  await screen.button('Try again').click();
  await expect(screen.effect).toHaveText('Counting the records…');
  await expect(screen.button('Merge')).toBeDisabled();
  counted();
  await expect(screen.effect).toContainText('2 records will change to Drop-in.');

  api.fail('POST', merge);
  await screen.button('Merge').click();
  await expect(screen.mergeDialog.getByRole('alert')).toHaveText('Couldn’t merge the tags. Fonti didn’t answer. Nothing changed; try again.');
  api.json('POST', merge, { title: 'The tag to merge into is no longer there.' }, 400);
  await screen.button('Merge').click();
  await expect(screen.mergeDialog.getByRole('alert')).toHaveText('Couldn’t merge the tags. The tag to merge into is no longer there.');
  await expect(screen.mergeInto).toHaveValue(DROP_IN);

  const merged = api.hold('POST', merge, { ...catalog.list().find((tag) => tag.id === DROP_IN), sources: 3 });
  await screen.button('Merge').click();
  await expect(screen.button('Merging…')).toBeDisabled();
  await expect(screen.button('Cancel')).toBeDisabled();
  await page.keyboard.press('Escape');
  await expect(screen.mergeDialog).toBeVisible();
  merged();
  await expect(screen.mergeDialog).toBeHidden();
  await expect(screen.toast('Merged “Drop-ins” into “Drop-in”.')).toBeVisible();
  expect(api.sent('POST', merge)).toHaveLength(3);

  // The saved views cannot be read, then the delete itself fails.
  api.fail('GET', `${remove}/use`);
  await screen.delete('Twins').click();
  const dialog = screen.deleteDialog('Twins');
  await expect(dialog.getByRole('alert')).toHaveText('Couldn’t check your saved views. Fonti didn’t answer. Nothing changed.');
  await expect(screen.button('Delete tag')).toHaveCount(0);
  const checked = api.hold('GET', `${remove}/use`, { shared: [], views: [] });
  await screen.button('Try again').click();
  await expect(dialog.getByText('Checking your saved views…')).toBeVisible();
  await expect(screen.button('Delete tag')).toBeDisabled();
  checked();
  await expect(screen.button('Delete tag')).toBeEnabled();

  api.json('DELETE', remove, { title: 'No tag with that ID.' }, 404);
  await screen.button('Delete tag').click();
  await expect(dialog.getByRole('alert')).toHaveText('Couldn’t delete the tag. No tag with that ID.');
  await expect(screen.row('Twins')).toBeVisible();
  const deleted = api.hold('DELETE', remove, { sources: 0, jobs: 0, campaigns: 0, views: [] });
  await screen.button('Delete tag').click();
  await expect(screen.button('Deleting…')).toBeDisabled();
  await expect(screen.button('Keep it')).toBeDisabled();
  deleted();
  await expect(dialog).toBeHidden();
  await expect(screen.toast('Deleted “Twins”. Every record was kept.')).toBeVisible();
});

test('the only tag has nothing to merge into, and deleting it puts the focus on New tag', async ({ page, api }) => {
  api.json('GET', '/api/tags', [WEEKEND]);
  api.json('GET', '/api/tags/tag_0004/use', { shared: [], views: [{ name: 'Weekends', leavesOut: false }] });
  const screen = new TagRemovalPage(page);
  await screen.open();

  await screen.merge('Weekend').click();
  await expect(screen.effect).toHaveText('There is no other tag to merge into.');
  await expect(screen.mergeInto).toBeDisabled();
  await expect(screen.button('Merge')).toBeDisabled();
  await screen.mergeDialog.getByRole('button', { name: 'Close' }).click();
  await expect(screen.merge('Weekend')).toBeFocused();
  expect(api.sent('GET', '/api/tags/tag_0004/use')).toHaveLength(0);

  await screen.delete('Weekend').click();
  await expect(screen.deleteDialog('Weekend').getByText('1 saved view filters by this tag. It keeps its filter:')).toBeVisible();
  api.json('DELETE', '/api/tags/tag_0004', { sources: 0, jobs: 0, campaigns: 0, views: [{ name: 'Weekends', leavesOut: false }] });
  api.json('GET', '/api/tags', []);
  await screen.button('Delete tag').click();

  await expect(page.getByRole('heading', { name: 'No tags yet' })).toBeVisible();
  await expect(screen.subtitle).toHaveText('Only you · No tags yet');
  await expect(screen.newTag).toBeFocused();
});

for (const dialog of ['Merge tags', 'Delete'] as const) {
  test(`the ${dialog} dialog has no accessibility violations in either theme and fits 320 px`, async ({ page, api }) => {
    new FakeTagCatalog(api, { Peel: [{ name: 'Public in Peel', leavesOut: false }] });
    const screen = new TagRemovalPage(page);
    await page.emulateMedia({ colorScheme: 'light', reducedMotion: 'reduce' });
    await page.setViewportSize({ width: 320, height: 640 });
    await screen.open();
    if (dialog === 'Delete') {
      await screen.delete('Peel').click();
      await expect(screen.deleteDialog('Peel').getByRole('listitem')).toHaveCount(1);
    } else {
      await screen.merge('Drop-ins').click();
      await expect(screen.effect).toContainText('2 records will change');
    }

    for (const colorScheme of ['light', 'dark'] as const) {
      await page.emulateMedia({ colorScheme, reducedMotion: 'reduce' });
      await expect.poll(() => page.evaluate(() => getComputedStyle(document.documentElement).colorScheme)).toContain(colorScheme);
      const { violations } = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa']).analyze();
      expect(violations.map((v) => `${colorScheme} ${v.id}: ${v.help} (${v.nodes.map((n) => n.target.join(' ')).join(', ')})`)).toEqual([]);
    }
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(320);
  });
}
