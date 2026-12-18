// Acceptance Test
// Traces to: L2-078, L2-077, L2-058, L2-059
// Description: the Tags screen has one heading and two tabs; Manage tags lists every tag with its
// use, finds and sorts them, tells no tags, no matches and a failed load apart, and creates and
// edits a tag in one dialog that checks the name as it is typed and saves once.

import { expect, test } from '../fixtures/api';
import { BILINGUAL, EARLYON, PRENATAL, TAGS, TORONTO, WEEKEND, tag } from '../fixtures/tags';
import { ShellPage } from '../pages/shell.page';
import { TagsPage } from '../pages/tags.page';

test('Tags opens on Find by tag, and Manage tags lists every tag with its use', async ({ page, api }) => {
  api.json('GET', '/api/tags', TAGS);
  const screen = new TagsPage(page);
  const shell = new ShellPage(page);
  await page.goto('/campaigns');

  await shell.link('Tags').click();

  await expect(page).toHaveURL(/\/tags$/);
  await expect(page).toHaveTitle('Tags · Fonti');
  await expect(shell.link('Tags')).toHaveAttribute('aria-current', 'page');
  await expect(screen.heading).toHaveText('Tags');
  await expect(screen.subtitle).toHaveText('Only you · 5 tags across sources, jobs and campaigns');
  await expect(screen.tab('Find by tag')).toHaveAttribute('aria-selected', 'true');
  await expect(page.getByRole('heading', { name: 'Find by tag isn’t here yet' })).toBeVisible();

  await screen.tab('Manage tags').click();

  await expect(page).toHaveURL(/\/tags\?tab=manage$/);
  await expect(screen.heading).toHaveText('Tags');
  await expect(screen.newTag).toBeVisible();
  await expect(screen.names).toHaveText(['Toronto', 'Prenatal', 'EarlyON', 'bilingual', 'Weekend']);
  await expect(screen.table.getByRole('columnheader')).toHaveText(['Tag', 'Sources', 'Jobs', 'Campaigns', 'Made by', 'Actions']);
  const toronto = screen.row('Toronto').getByRole('cell');
  await expect(toronto.nth(0)).toContainText('Within the City of Toronto.');
  await expect(toronto.nth(1)).toHaveText('Sources 4');
  await expect(toronto.nth(2)).toHaveText('Jobs 3');
  await expect(toronto.nth(3)).toHaveText('Campaigns 1');
  await expect(toronto.nth(4)).toHaveText('You · May 2');
  await expect(screen.row('EarlyON').getByRole('cell').nth(0)).toContainText('No description');
  await expect(screen.row('Weekend').getByRole('cell')).toContainText(['Saturdays and Sundays.', 'Sources 0', 'Jobs 0', 'Campaigns 0', 'You · Jun 3']);
  await expect(screen.row('bilingual').getByRole('cell').nth(4)).toHaveText('You');
  await expect(page.getByText('2 unused')).toBeVisible();
  await expect(screen.table.getByRole('columnheader', { name: 'Sources' })).toBeVisible();
  expect(api.sent('GET', '/api/tags')).toHaveLength(1);
});

test('on a phone Tags is under More, each row stacks and each number has its label', async ({ page, api }) => {
  await page.setViewportSize({ width: 375, height: 760 });
  api.json('GET', '/api/tags', [...TAGS, tag('tag_0006', 'Prenatal classes at hospitals and birth centres in Peel 2027', 'clay', { sources: 12345, jobs: 678, campaigns: 90 })]);
  const screen = new TagsPage(page);
  const shell = new ShellPage(page);
  await page.goto('/');

  await shell.more.click();
  await shell.bottomBar.getByRole('link', { name: 'Tags' }).click();
  await screen.tab('Manage tags').click();

  const row = screen.row('Prenatal classes at hospitals and birth centres in Peel 2027');
  for (const label of ['Sources', 'Jobs', 'Campaigns']) {
    await expect(row.getByText(label, { exact: true })).toBeVisible();
  }
  await expect(row.getByRole('cell').nth(1)).toHaveText('Sources 12,345');
  await expect(screen.table.getByRole('columnheader', { name: 'Sources' })).toBeHidden();
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(375);
  await page.setViewportSize({ width: 320, height: 640 });
  await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(320);
});

test('Find a tag searches names and meanings, Clear puts every row back, and Sort orders the list', async ({ page, api }) => {
  api.json('GET', '/api/tags', TAGS);
  const screen = new TagsPage(page);
  await screen.open();
  await expect(screen.sort).toHaveValue('used');

  await screen.search.fill('BIRTH');
  await expect(screen.names).toHaveText(['Prenatal']);
  await screen.search.fill(' early');
  await expect(screen.names).toHaveText(['EarlyON']);
  await expect(page.getByText('2 unused')).toBeVisible();

  await screen.search.fill('swimming');
  await expect(screen.names).toHaveCount(0);
  await expect(page.getByRole('status').filter({ hasText: 'No tag name' })).toHaveText('No tag name or description contains “swimming”.');
  await expect(page.getByRole('heading', { name: 'No tags yet' })).toBeHidden();

  await page.getByRole('button', { name: 'Clear', exact: true }).click();
  await expect(screen.search).toHaveValue('');
  await expect(screen.search).toBeFocused();
  await expect(screen.names).toHaveCount(5);

  await screen.sort.selectOption({ label: 'A–Z' });
  await expect(screen.names).toHaveText(['bilingual', 'EarlyON', 'Prenatal', 'Toronto', 'Weekend']);
  await screen.sort.selectOption({ label: 'Newest' });
  await expect(screen.names).toHaveText(['Weekend', 'EarlyON', 'Prenatal', 'Toronto', 'bilingual']);
  await screen.sort.selectOption({ label: 'Most used' });
  await expect(screen.names).toHaveText(['Toronto', 'Prenatal', 'EarlyON', 'bilingual', 'Weekend']);
  expect(api.sent('GET', '/api/tags')).toHaveLength(1);
});

test('Manage tags tells loading, no tags yet and a failed load apart', async ({ page, api }) => {
  const release = api.hold('GET', '/api/tags', []);
  const screen = new TagsPage(page);
  await screen.open();

  await expect(page.getByRole('status').filter({ hasText: 'Loading' })).toBeAttached();
  await expect(page.getByRole('heading', { name: 'No tags yet' })).toBeHidden();
  release();
  await expect(page.getByRole('heading', { name: 'No tags yet' })).toBeVisible();
  await expect(screen.subtitle).toHaveText('Only you · No tags yet');
  await expect(page.getByRole('tabpanel').getByRole('button', { name: 'New tag' })).toBeVisible();

  api.fail('GET', '/api/tags');
  await page.reload();
  await expect(page.getByRole('heading', { name: 'Couldn’t load the tags.' })).toBeVisible();
  await expect(page.getByRole('heading', { name: 'No tags yet' })).toBeHidden();

  api.json('GET', '/api/tags', [TORONTO]);
  await page.getByRole('button', { name: 'Try again' }).click();
  await expect(screen.names).toHaveText(['Toronto']);
  await expect(screen.subtitle).toHaveText('Only you · 1 tag across sources, jobs and campaigns');
});

test('New tag checks the name as it is typed, previews the pill and creates the tag once', async ({ page, api }) => {
  api.json('GET', '/api/tags', TAGS);
  const screen = new TagsPage(page);
  await screen.open();
  await expect(screen.names).toHaveCount(5);

  await screen.newTag.click();
  const dialog = screen.dialog('New tag');
  const name = dialog.getByRole('textbox', { name: 'Name' });
  const create = dialog.getByRole('button', { name: 'Create tag' });
  const colours = dialog.getByRole('group', { name: /^Colour/ });
  await expect(name).toBeFocused();
  await expect(dialog.getByText('0/60')).toBeVisible();
  await expect(colours.getByRole('radio')).toHaveCount(6);
  for (const colour of ['Spring', 'Sky', 'Amber', 'Plum', 'Clay', 'Slate']) {
    await expect(colours.getByRole('radio', { name: colour })).toBeAttached();
  }
  await expect(colours.getByRole('radio', { name: 'Spring' })).toBeChecked();
  await expect(dialog.getByRole('textbox', { name: /^What it means/ })).toHaveValue('');
  await expect(dialog.getByRole('alert')).toHaveCount(0);
  await expect(create).toBeDisabled();

  await name.fill(' earlyon ');
  await expect(dialog.getByRole('alert')).toHaveText('“EarlyON” already exists.');
  await expect(name).toHaveAttribute('aria-invalid', 'true');
  await expect(create).toBeDisabled();
  await name.fill('Baby & me');
  await expect(dialog.getByRole('alert')).toHaveText('Use letters, digits, spaces or hyphens.');
  await name.fill('a'.repeat(61));
  await expect(dialog.getByRole('alert')).toHaveText('Keep it to 60 characters or fewer.');
  await expect(dialog.getByText('61/60')).toBeVisible();
  await name.fill('   ');
  await expect(dialog.getByRole('alert')).toHaveText('Give the tag a name.');
  await name.fill('a'.repeat(60));
  await expect(dialog.getByRole('alert')).toHaveCount(0);
  await expect(create).toBeEnabled();

  await name.fill('  Weekday   Mornings ');
  await expect(dialog.getByText('16/60')).toBeVisible();
  await colours.getByRole('radio', { name: 'Sky' }).check({ force: true });
  await dialog.getByRole('textbox', { name: /^What it means/ }).fill('Before noon, Monday to Friday.');
  const preview = screen.preview;
  await expect(preview).toHaveText('Weekday Mornings');
  await expect(preview).toHaveAttribute('data-colour', 'sky');

  const made = tag('tag_0006', 'Weekday Mornings', 'sky', { description: 'Before noon, Monday to Friday.' });
  const release = api.hold('POST', '/api/tags', made, 201);
  api.json('GET', '/api/tags', [...TAGS, made]);
  await create.click();
  await expect(dialog.getByRole('button', { name: 'Saving…' })).toBeDisabled();
  await expect(dialog.getByRole('button', { name: 'Cancel' })).toBeDisabled();
  release();

  await expect(dialog).toBeHidden();
  await expect(screen.toast('Created “Weekday Mornings”.')).toBeVisible();
  await expect(screen.newTag).toBeFocused();
  await expect(screen.subtitle).toHaveText('Only you · 6 tags across sources, jobs and campaigns');
  await expect(screen.row('Weekday Mornings').getByRole('cell')).toContainText(['Before noon, Monday to Friday.', 'Sources 0', 'Jobs 0', 'Campaigns 0']);
  await expect(page.getByText('3 unused')).toBeVisible();
  expect(api.sent('POST', '/api/tags').map((r) => r.body)).toEqual([{ name: 'Weekday Mornings', colour: 'sky', description: 'Before noon, Monday to Friday.' }]);
});

test('Rename or edit says what the change shows on, keeps the form when a save fails, and saves the tag', async ({ page, api }) => {
  api.json('GET', '/api/tags', TAGS);
  const screen = new TagsPage(page);
  await screen.open();

  await screen.edit('Weekend').click();
  await expect(screen.dialog('Edit ‘Weekend’')).toContainText('Nothing is tagged with it yet.');
  await screen.dialog('Edit ‘Weekend’').getByRole('textbox', { name: 'Name' }).fill('Saturdays');
  await page.keyboard.press('Escape');
  await expect(screen.dialog('Edit ‘Weekend’')).toBeHidden();
  await expect(screen.edit('Weekend')).toBeFocused();
  await expect(screen.names).toHaveText(['Toronto', 'Prenatal', 'EarlyON', 'bilingual', 'Weekend']);

  await screen.edit('Prenatal').click();
  const dialog = screen.dialog('Edit ‘Prenatal’');
  const name = dialog.getByRole('textbox', { name: 'Name' });
  const meaning = dialog.getByRole('textbox', { name: /^What it means/ });
  const save = dialog.getByRole('button', { name: 'Save', exact: true });
  await expect(dialog).toContainText('Changes show on 7 records.');
  await expect(name).toBeFocused();
  await expect(name).toHaveValue('Prenatal');
  await expect(dialog.getByText('8/60')).toBeVisible();
  await expect(dialog.getByRole('radio', { name: 'Plum' })).toBeChecked();
  await expect(meaning).toHaveValue('Classes and care before birth.');
  await expect(save).toBeEnabled();
  await name.fill('PRENATAL');
  await expect(save).toBeEnabled();
  await name.fill('toronto');
  await expect(dialog.getByRole('alert')).toHaveText('“Toronto” already exists.');
  await expect(save).toBeDisabled();

  await name.fill('Before birth');
  await dialog.getByRole('radio', { name: 'Clay' }).check({ force: true });
  await meaning.fill('');
  api.fail('PUT', '/api/tags/tag_0002');
  await save.click();
  await expect(dialog.getByRole('alert')).toHaveText('Couldn’t save the tag. Fonti didn’t answer. Nothing changed; try again.');
  await expect(name).toHaveValue('Before birth');
  await expect(dialog.getByRole('radio', { name: 'Clay' })).toBeChecked();

  api.json('PUT', '/api/tags/tag_0002', { title: '“Before birth” already exists.' }, 400);
  await save.click();
  await expect(dialog.getByRole('alert')).toHaveText('“Before birth” already exists.');
  await expect(name).toHaveAttribute('aria-invalid', 'true');

  const saved = { ...PRENATAL, name: 'Before Birth', colour: 'clay' as const, description: null };
  api.json('PUT', '/api/tags/tag_0002', saved);
  api.json('GET', '/api/tags', [BILINGUAL, EARLYON, saved, TORONTO, WEEKEND]);
  await name.fill('Before Birth');
  await save.click();

  await expect(dialog).toBeHidden();
  await expect(screen.toast('Saved “Before Birth”.')).toBeVisible();
  await expect(screen.edit('Before Birth')).toBeFocused();
  await expect(screen.names).toHaveText(['Toronto', 'Before Birth', 'EarlyON', 'bilingual', 'Weekend']);
  await expect(screen.row('Before Birth').getByRole('cell').nth(0)).toContainText('No description');
  expect(api.sent('PUT', '/api/tags/tag_0002').at(-1)?.body).toEqual({ name: 'Before Birth', colour: 'clay', description: null });
  expect(api.sent('POST', '/api/tags')).toHaveLength(0);
});
