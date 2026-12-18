// Acceptance Test
// Traces to: L2-080, L2-079, L2-078, L2-077, L2-059, L2-058, L2-057
// Description: Edit tags beside a result of Find by tag changes the tags of that one source, job
// run or campaign: it offers the tags the record does not hold, creates a tag, works by keyboard,
// keeps the search when the record leaves the result, and recovers from a change that fails.

import AxeBuilder from '@axe-core/playwright';
import { expect, test } from '../fixtures/api';
import { FakeTagCatalog, path } from '../fixtures/tag-edits';
import { RECORDS, tagId } from '../fixtures/tagged';
import { ShellPage } from '../pages/shell.page';
import { TagEditor } from '../pages/tag-editor.page';
import { TagsPage } from '../pages/tags.page';

const BOTH = `/tags?has=${tagId('Prenatal')},${tagId('Toronto')}`;
const [SOURCE, JOB, CAMPAIGN] = [{ kind: 'source', id: 'src_0001' }, { kind: 'job', id: 'run_0001' }, { kind: 'campaign', id: 'cmp_0003' }] as const;
const HEALTH = 'Toronto Public Health · prenatal classes';

test('Edit tags opens on a source, a job run and a campaign, with its tags and up to six tags it does not hold', async ({ page, api }) => {
  new FakeTagCatalog(api);
  const [screen, editor] = [new TagsPage(page), new TagEditor(page)];
  await screen.open(BOTH);

  // L2-080 (1), (2): a source.
  await editor.trigger(screen.record('src_0001')).click();
  await expect(editor.dialog).toHaveAccessibleName(`Edit tags for ${HEALTH}`);
  await expect(editor.title).toHaveText(HEALTH);
  await expect(editor.box).toBeFocused();
  await expect(editor.held).toHaveText(['Prenatal', 'Toronto', 'Free']);
  await expect(editor.remove('Toronto')).toHaveAccessibleName(`Remove Toronto from ${HEALTH}`);
  await expect(editor.options).toHaveCount(6);
  await expect(editor.options.nth(0)).toHaveAccessibleName(/^Online\s*, on 4 records$/);
  await expect(editor.options.nth(1)).toHaveAccessibleName(/^Peel\s*, on 4 records$/);
  await expect(editor.options.nth(5)).toHaveAccessibleName(/^Drop-ins\s*, on 2 records$/);
  await editor.box.fill('PE');
  await expect(editor.options).toHaveText([/^Peel/, /^Create tag “PE”$/]);

  // A job run, opened by keyboard while the first is open: it closes the other, so one editor is open at a time.
  await editor.trigger(screen.record('run_0001')).focus();
  await page.keyboard.press('Enter');
  await expect(editor.dialog).toHaveCount(1);
  await expect(editor.held).toHaveText(['Prenatal', 'Toronto']);
  await expect(editor.options.nth(0)).toHaveAccessibleName(/^Free\s*, on 5 records$/);
  await expect(editor.trigger(screen.record('run_0001'))).toHaveAttribute('aria-expanded', 'true');
  await expect(editor.trigger(screen.record('src_0001'))).toHaveAttribute('aria-expanded', 'false');

  // A campaign, and Edit tags again closes it.
  await editor.box.press('Escape');
  await editor.trigger(screen.record('cmp_0003')).click();
  await expect(editor.dialog).toHaveAccessibleName('Edit tags for Pregnancy and the early years in the GTA');
  await expect(editor.held).toHaveText(['Prenatal', 'Toronto', 'Free']);
  await editor.trigger(screen.record('cmp_0003')).click();
  await expect(editor.dialog).toHaveCount(0);
});

test('choosing a tag assigns it at once, and a new name makes a Slate tag that Manage tags shows with one record', async ({ page, api }) => {
  const catalog = new FakeTagCatalog(api);
  const [screen, editor] = [new TagsPage(page), new TagEditor(page)];
  await screen.open(BOTH);
  await expect(screen.subtitle).toContainText('14 tags');
  await editor.trigger(screen.record('run_0001')).click();

  // L2-080 (3): a tag there is.
  await editor.option(/^Free/).click();
  await expect(editor.held).toHaveText(['Prenatal', 'Toronto', 'Free']);
  await expect(editor.box).toBeFocused();
  await expect(screen.record('run_0001').getByRole('list', { name: 'Tags', exact: true }).getByRole('listitem')).toHaveText(['Prenatal', 'Toronto', 'Free']);
  expect(api.sent('POST', path(JOB)).map((sent) => sent.body)).toEqual([{ name: 'Free' }]);
  // Only that record: not the run's source, nor another record.
  expect(catalog.held('src_0001')).toEqual(['Prenatal', 'Toronto', 'Free']);
  expect(catalog.held('run_0002')).toEqual(['Prenatal', 'Toronto', 'Online']);

  // A new tag, with its name as Fonti keeps it.
  await editor.box.fill('  weekend   Plans ');
  await expect(editor.options).toHaveText(['Create tag “weekend Plans”']);
  await editor.box.press('Enter');
  await expect(editor.held).toHaveText(['Prenatal', 'Toronto', 'Free', 'weekend Plans']);
  await expect(editor.box).toHaveValue('');
  expect(api.sent('POST', path(JOB)).at(-1)!.body).toEqual({ name: 'weekend Plans' });
  await expect(screen.subtitle).toContainText('15 tags');
  // The name is a tag now, whatever its capitals: it is on the record, so it is not offered or made again.
  await editor.box.fill('WEEKEND plans');
  await expect(editor.options).toHaveCount(0);
  await expect(editor.dialog).toContainText('“weekend Plans” is already on this record.');
  await editor.box.press('Enter');
  await editor.box.press('Escape');
  expect(api.sent('POST', path(JOB))).toHaveLength(2);

  // L2-080 (6): Manage tags counts it, without loading the page again and after.
  await screen.tab('Manage tags').click();
  await expect(screen.row('weekend Plans').getByRole('cell')).toContainText(['No description', 'Sources 0', 'Jobs 1', 'Campaigns 0']);
  await expect(screen.row('weekend Plans').locator('.tag-pill')).toHaveAttribute('data-colour', 'slate');
  await expect(screen.row('Free').getByRole('cell')).toContainText(['Sources 4', 'Jobs 1', 'Campaigns 1']);
  await page.reload();
  await expect(screen.row('weekend Plans').getByRole('cell')).toContainText(['Jobs 1']);
  await screen.tab('Find by tag').click();
  await expect(screen.record('run_0001').getByRole('list', { name: 'Tags', exact: true }).getByRole('listitem')).toHaveText(['Prenatal', 'Toronto', 'Free', 'weekend Plans']);
});

test('a name that cannot be a tag says why, and a record with twenty tags is offered nothing', async ({ page, api }) => {
  const twenty = Array.from({ length: 20 }, (_, i) => ({ id: `tag_01${String(i).padStart(2, '0')}`, name: `Topic ${i + 1}`, colour: 'slate' as const }));
  new FakeTagCatalog(api, [{ ...RECORDS[5], tags: RECORDS[5].tags }, { ...RECORDS[9], id: 'run_0009', tags: twenty }]);
  const [screen, editor] = [new TagsPage(page), new TagEditor(page)];
  await screen.open('/tags');

  // L2-080 (4)
  await editor.trigger(screen.record('src_0001')).click();
  await editor.box.fill('a'.repeat(61));
  await expect(editor.dialog).toContainText('Keep it to 60 characters or fewer.');
  await expect(editor.options).toHaveCount(0);
  await editor.box.fill('a'.repeat(60));
  await expect(editor.options).toHaveText([`Create tag “${'a'.repeat(60)}”`]);
  await editor.box.fill('Birth & beyond');
  await expect(editor.dialog).toContainText('Use letters, digits, spaces or hyphens.');
  await expect(editor.options).toHaveCount(0);
  await editor.box.fill('toronto');
  await expect(editor.dialog).toContainText('“Toronto” is already on this record.');
  await editor.box.press('Enter');
  expect(api.sent('POST', path(SOURCE))).toHaveLength(0);
  await editor.box.press('Escape');

  await editor.trigger(screen.record('run_0009')).click();
  await expect(editor.held).toHaveCount(20);
  await expect(editor.dialog).toContainText('A record can have at most 20 tags. Remove one to add another.');
  await expect(editor.options).toHaveCount(0);
  await editor.remove('Topic 20').click();
  await expect(editor.held).toHaveCount(19);
  await expect(editor.options).not.toHaveCount(0);
});

test('arrows move between options, Enter or a comma chooses, Backspace removes the last tag, and Escape or a click outside closes', async ({ page, api }) => {
  const catalog = new FakeTagCatalog(api);
  const [screen, editor] = [new TagsPage(page), new TagEditor(page)];
  await screen.open(BOTH);
  const trigger = editor.trigger(screen.record('cmp_0003'));

  // L2-080 (5), (11)
  await trigger.focus();
  await page.keyboard.press('Enter');
  await expect(editor.box).toBeFocused();
  await expect(editor.options.nth(0)).toHaveAttribute('aria-selected', 'true');
  await page.keyboard.press('ArrowDown');
  await page.keyboard.press('ArrowDown');
  await page.keyboard.press('ArrowUp');
  await expect(editor.options.nth(1)).toHaveAttribute('aria-selected', 'true');
  await expect(editor.box).toHaveAttribute('aria-activedescendant', (await editor.options.nth(1).getAttribute('id'))!);
  await page.keyboard.press('Enter');
  await expect(editor.held).toHaveText(['Prenatal', 'Toronto', 'Free', 'Peel']);

  await page.keyboard.type('twi,');
  await expect(editor.held).toHaveText(['Prenatal', 'Toronto', 'Free', 'Peel', 'Twins']);
  await expect(editor.box).toHaveValue('');
  await expect(editor.box).toBeFocused();

  await page.keyboard.press('Backspace');
  await expect(editor.held).toHaveText(['Prenatal', 'Toronto', 'Free', 'Peel']);
  expect(catalog.held('cmp_0003')).toEqual(['Prenatal', 'Toronto', 'Free', 'Peel']);
  // Removing the last record that held it leaves the tag, which is offered again.
  await editor.box.fill('twins');
  await expect(editor.options).toHaveText([/^Twins/]);
  await editor.box.fill('');

  await page.keyboard.press('Escape');
  await expect(editor.dialog).toHaveCount(0);
  await expect(trigger).toBeFocused();

  await trigger.click();
  await expect(editor.dialog).toBeVisible();
  await screen.heading.click();
  await expect(editor.dialog).toHaveCount(0);
});

test('a record that no longer matches stays while its editor is open, then leaves with the search kept and a line that says so', async ({ page, api }) => {
  const catalog = new FakeTagCatalog(api);
  const [screen, editor] = [new TagsPage(page), new TagEditor(page)];
  await screen.open(BOTH);
  await expect(screen.kinds).toHaveText(['Sources 2', 'Jobs 2', 'Campaigns 1']);
  await editor.trigger(screen.record('src_0001')).click();

  // L2-080 (7)
  await editor.remove('Toronto').click();
  await expect(editor.held).toHaveText(['Prenatal', 'Free']);
  await expect(screen.kinds).toHaveText(['Sources 1', 'Jobs 2', 'Campaigns 1']);
  await expect(screen.summary).toHaveText('4 records tagged with all of ‘Prenatal’ and ‘Toronto’');
  await expect(editor.dialog).toContainText('No longer matches this search. It leaves the list when you close this.');
  await expect(screen.titles).toHaveCount(5);
  expect(api.sent('DELETE', `${path(SOURCE)}/${tagId('Toronto')}`)).toHaveLength(1);
  // Only that record changed.
  expect(catalog.held('run_0001')).toEqual(['Prenatal', 'Toronto']);

  await editor.box.press('Escape');
  await expect(screen.titles).toHaveCount(4);
  await expect(screen.record('src_0001')).toHaveCount(0);
  await expect(editor.notice).toHaveText(`“${HEALTH}” no longer matches this search, so it left the list. Your search is unchanged.`);
  await expect(editor.trigger(screen.record('run_0002'))).toBeFocused();
  await expect(page).toHaveURL(new RegExp(`/tags\\?has=${tagId('Prenatal')},${tagId('Toronto')}$`));
  await expect(page.getByRole('button', { name: 'Remove Toronto', exact: true })).toBeVisible();

  // The line goes when the search changes; the change is there after the page is loaded again.
  await page.getByRole('radio', { name: 'Any of them · OR' }).check();
  await expect(editor.notice).toHaveCount(0);
  await expect(screen.record('src_0001').getByRole('list', { name: 'Tags', exact: true }).getByRole('listitem')).toHaveText(['Prenatal', 'Free']);
  await page.reload();
  await expect(screen.record('src_0001').getByRole('list', { name: 'Tags', exact: true }).getByRole('listitem')).toHaveText(['Prenatal', 'Free']);
});

test('Popular and the numbers on offer follow a change, and a source tagged elsewhere shows without loading the page again', async ({ page, api }) => {
  const catalog = new FakeTagCatalog(api);
  const [screen, editor] = [new TagsPage(page), new TagEditor(page)];
  await screen.open('/tags');
  await expect(screen.popular('Free')).toHaveAccessibleName('Add Free, used on 5 records');

  // L2-080 (6)
  await editor.trigger(screen.record('run_0001')).click();
  await editor.option(/^Free/).click();
  await expect(screen.popular('Free')).toHaveAccessibleName('Add Free, used on 6 records');
  await editor.box.press('Escape');
  await editor.trigger(screen.record('run_0002')).click();
  await expect(editor.option(/^Free/)).toHaveAccessibleName(/^Free\s*, on 6 records$/);
  await editor.box.press('Escape');

  // L2-080 (8): the drawer, a bulk action or the CLI tagged a source; Fonti says that a source changed.
  catalog.record('src_0001').tags = [...catalog.record('src_0001').tags, { id: tagId('Twins'), name: 'Twins', colour: 'amber' }];
  await api.push('source', { id: 'src_0001' });
  await expect(screen.record('src_0001').getByRole('list', { name: 'Tags', exact: true }).getByRole('listitem')).toHaveText(['Prenatal', 'Toronto', 'Free', 'Twins']);
  await editor.trigger(screen.record('src_0001')).click();
  await expect(editor.held).toHaveText(['Prenatal', 'Toronto', 'Free', 'Twins']);
});

test('a change that Fonti refuses or does not answer keeps the confirmed tags and can be tried again without a second tag', async ({ page, api }) => {
  const catalog = new FakeTagCatalog(api);
  const [screen, editor] = [new TagsPage(page), new TagEditor(page)];
  await screen.open(BOTH);
  await editor.trigger(screen.record('src_0001')).click();

  // L2-080 (9): no answer.
  api.fail('POST', path(SOURCE));
  await editor.box.fill('Evening');
  await editor.box.press('Enter');
  await expect(editor.dialog.getByRole('alert')).toContainText('Couldn’t add “Evening”.');
  await expect(editor.dialog.getByRole('alert')).toContainText('Fonti isn’t answering. Start it again with fonti serve, then try again.');
  await expect(editor.held).toHaveText(['Prenatal', 'Toronto', 'Free']);
  await expect(screen.subtitle).toContainText('14 tags');
  await expect(screen.summary).toHaveText('5 records tagged with all of ‘Prenatal’ and ‘Toronto’');

  // Trying again while Fonti is still away fails the same way; once it answers, the same change is kept once.
  await editor.tryAgain.click();
  await expect(editor.dialog.getByRole('alert')).toContainText('Couldn’t add “Evening”.');
  catalog.serve();
  await editor.tryAgain.click();
  await expect(editor.held).toHaveText(['Prenatal', 'Toronto', 'Free', 'Evening']);
  await expect(editor.dialog.getByRole('alert')).toHaveCount(0);
  await expect(screen.subtitle).toContainText('15 tags');
  expect(api.sent('POST', path(SOURCE)).map((sent) => sent.body)).toEqual([{ name: 'Evening' }, { name: 'Evening' }, { name: 'Evening' }]);
  expect(catalog.tags.filter((t) => t.name.toLowerCase() === 'evening')).toHaveLength(1);

  // Refused, with Fonti's reason.
  api.json('DELETE', `${path(SOURCE)}/${tagId('Free')}`, { title: 'No source with that ID.' }, 404);
  await editor.remove('Free').click();
  await expect(editor.dialog.getByRole('alert')).toContainText('Couldn’t remove “Free”.');
  await expect(editor.dialog.getByRole('alert')).toContainText('No source with that ID.');
  await expect(editor.held).toHaveText(['Prenatal', 'Toronto', 'Free', 'Evening']);
  await expect(screen.record('src_0001').getByRole('list', { name: 'Tags', exact: true }).getByRole('listitem')).toHaveText(['Prenatal', 'Toronto', 'Free', 'Evening']);
  catalog.serve();
  await editor.tryAgain.click();
  await expect(editor.held).toHaveText(['Prenatal', 'Toronto', 'Evening']);
});

test('one change is sent at a time, and the editor says that it is saving', async ({ page, api }) => {
  const catalog = new FakeTagCatalog(api);
  const [screen, editor] = [new TagsPage(page), new TagEditor(page)];
  await screen.open(BOTH);
  await editor.trigger(screen.record('cmp_0003')).click();

  // L2-080 (10)
  const after = [...catalog.record('cmp_0003').tags, { id: tagId('Online'), name: 'Online', colour: 'sky' as const }];
  const release = api.hold('POST', path(CAMPAIGN), after);
  await editor.option(/^Online/).click();
  await expect(editor.dialog.getByRole('status')).toHaveText('Saving…');
  await editor.box.press('Enter');
  await editor.remove('Free').click();
  await expect(editor.held).toHaveText(['Prenatal', 'Toronto', 'Free']);
  catalog.record('cmp_0003').tags = after;
  release();
  await expect(editor.held).toHaveText(['Prenatal', 'Toronto', 'Free', 'Online']);
  await expect(editor.dialog.getByRole('status')).toHaveCount(0);
  expect(api.sent('POST', path(CAMPAIGN))).toHaveLength(1);
  expect(api.sent('DELETE', `${path(CAMPAIGN)}/${tagId('Free')}`)).toHaveLength(0);
});

test('the editor stays within the screen on a phone and a desktop', async ({ page, api }) => {
  new FakeTagCatalog(api);
  const [screen, editor] = [new TagsPage(page), new TagEditor(page)];
  await page.emulateMedia({ colorScheme: 'light', reducedMotion: 'reduce' });

  // L2-080 (1), (11): the last row, where there is the least room.
  for (const width of [320, 1280]) {
    await page.setViewportSize({ width, height: 640 });
    await screen.open('/tags');
    await editor.trigger(screen.record('cmp_0001')).click();
    await expect(editor.dialog).toBeInViewport({ ratio: 0.99 });
    const box = (await editor.dialog.boundingBox())!;
    expect(box.x).toBeGreaterThanOrEqual(0);
    expect(box.x + box.width).toBeLessThanOrEqual(width);
    // All of it shows, clear of the bottom bar on a phone.
    const foot = width < 768 ? (await new ShellPage(page).bottomBar.boundingBox())!.y : 640;
    expect(box.y).toBeGreaterThanOrEqual(0);
    expect(Math.floor(box.y + box.height)).toBeLessThanOrEqual(foot);
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(width);
  }

});

test('the open editor passes the accessibility check in both themes', async ({ page, api }) => {
  new FakeTagCatalog(api);
  const [screen, editor] = [new TagsPage(page), new TagEditor(page)];
  await page.emulateMedia({ colorScheme: 'light', reducedMotion: 'reduce' });
  await screen.open(BOTH);
  await editor.trigger(screen.record('cmp_0003')).click();

  // L2-080 (11): with a tag and Create tag on offer.
  await editor.box.fill('New');
  await expect(editor.options).toHaveCount(2);
  for (const colorScheme of ['light', 'dark'] as const) {
    await page.emulateMedia({ colorScheme, reducedMotion: 'reduce' });
    await expect.poll(() => page.evaluate(() => getComputedStyle(document.documentElement).colorScheme)).toContain(colorScheme);
    // The rest of the screen, with Edit tags in each row, is checked with every other screen.
    const { violations } = await new AxeBuilder({ page }).include('[role="dialog"]').withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa']).analyze();
    expect(violations.map((v) => `${colorScheme} ${v.id}: ${v.help} (${v.nodes.map((n) => n.target.join(' ')).join(', ')})`)).toEqual([]);
  }
});
