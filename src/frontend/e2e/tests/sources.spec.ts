// Acceptance Test
// Traces to: L2-055, L2-008, L2-035, L2-052
// Description: the Sources screen lists sources by tab, filters them by type, topic and category,
// searches by name or address and pages by 50; a source opens in a drawer over the list with its details, sample and recent runs; a source
// that needs attention shows why, with its failed runs, under Needs you and in its drawer. Text
// from a source is shown as written, never as markup.

import { expect, test } from '../fixtures/api';
import { LIBRARY, PEEL, PEEL_DETAILS, SOURCES, TRILLIUM, TRILLIUM_DETAILS, details, line } from '../fixtures/sources';
import { SourcesPage } from '../pages/sources.page';

test('the list shows every source with its counts, schedule, last run and health', async ({ page, api }) => {
  api.json('GET', '/api/sources', SOURCES);
  const sources = new SourcesPage(page);

  await sources.open();

  await expect(sources.subtitle).toHaveText('148 sources · 89 approved · 21 awaiting review · 7 need attention');
  await expect(sources.tab('All')).toHaveAttribute('aria-pressed', 'true');
  await expect(sources.tab('Awaiting review')).toContainText('21');
  await expect(sources.rows()).toHaveCount(3);
  const library = sources.row('Mississauga Library · events');
  await expect(library).toContainText('mississaugalibrary.example/events.rss');
  await expect(library).toContainText('Healthy');
  await expect(library).toContainText('Daily');
  await expect(library).toContainText('12 written');
  await expect(library).toContainText('100%');
  await expect(sources.row('Peel Public Health · prenatal classes')).toContainText('Returned no items · 3 runs in a row');
  await expect(sources.row('Trillium Health · prenatal classes')).toContainText('Awaiting review');
  await expect(sources.pages).toContainText('Showing 1–3 of 148');
});

test('filtering by Awaiting review shows only those sources', async ({ page, api }) => {
  api.json('GET', '/api/sources', SOURCES);
  const sources = new SourcesPage(page);
  await sources.open();
  await expect(sources.rows()).toHaveCount(3);

  api.json('GET', '/api/sources', { ...SOURCES, matching: 21, pages: 1, rows: [TRILLIUM] });
  await sources.tab('Awaiting review').click();

  await expect(page).toHaveURL('/sources?tab=review');
  await expect(sources.tab('Awaiting review')).toHaveAttribute('aria-pressed', 'true');
  await expect(sources.rows()).toHaveCount(1);
  await expect(sources.rows().first()).toContainText('Awaiting review');
  expect(api.sent('GET', '/api/sources').at(-1)?.query.get('tab')).toBe('review');
});

test('a search with no match says so, and Clear search shows every source again', async ({ page, api }) => {
  api.json('GET', '/api/sources', SOURCES);
  const sources = new SourcesPage(page);
  await sources.open();
  await expect(sources.rows()).toHaveCount(3);

  api.json('GET', '/api/sources', { ...SOURCES, matching: 0, pages: 1, rows: [] });
  await sources.search.fill('prenatal yoga Ajax');

  await expect(page.getByText('No sources match “prenatal yoga Ajax”.')).toBeVisible();
  expect(api.sent('GET', '/api/sources').at(-1)?.query.get('search')).toBe('prenatal yoga Ajax');
  api.json('GET', '/api/sources', SOURCES);
  await page.getByRole('button', { name: 'Clear search' }).click();

  await expect(sources.search).toHaveValue('');
  await expect(sources.rows()).toHaveCount(3);
  await expect(page).toHaveURL('/sources');
});

test('type, topic and category narrow the list and its counts, stay in the address, and Clear filters shows every source again', async ({ page, api }) => {
  api.json('GET', '/api/sources', SOURCES);
  const sources = new SourcesPage(page);
  await sources.open();
  await expect(sources.rows()).toHaveCount(3);
  await expect(sources.menu('Type').getByRole('option')).toHaveText(['All', 'RSS feed', 'JSON API', 'Web page']);
  await expect(sources.menu('Category').getByRole('option')).toHaveText(['All', 'Drop-ins and play', 'Health care', 'Prenatal classes and workshops']);

  const counts = { all: 2, approved: 1, attention: 0, review: 1, rejected: 0, retired: 0 };
  api.json('GET', '/api/sources', { ...SOURCES, counts, matching: 2, pages: 1, rows: [LIBRARY, TRILLIUM], needAttention: [] });
  await sources.menu('Type').selectOption({ label: 'RSS feed' });
  await expect(page).toHaveURL('/sources?type=rss');
  await sources.menu('Topic').selectOption({ label: 'Pregnancy and the early years in the GTA' });
  api.json('GET', '/api/sources', { ...SOURCES, counts, matching: 1, pages: 1, rows: [LIBRARY], needAttention: [] });
  await sources.menu('Category').selectOption({ label: 'Drop-ins and play' });

  await expect(page).toHaveURL('/sources?type=rss&topic=gta-pregnancy-early-years&category=Drop-ins%20and%20play');
  await expect(sources.rows()).toHaveCount(1);
  await expect(sources.tab('All')).toContainText('2');
  await expect(sources.pages).toContainText('Showing 1–1 of 1');
  const sent = api.sent('GET', '/api/sources').at(-1)?.query;
  expect([sent?.get('type'), sent?.get('topic'), sent?.get('category')]).toEqual(['rss', 'gta-pregnancy-early-years', 'Drop-ins and play']);

  await page.reload();
  await expect(sources.menu('Category')).toHaveValue('Drop-ins and play');
  await expect(sources.menu('Type')).toHaveValue('rss');

  api.json('GET', '/api/sources', { ...SOURCES, counts: { all: 0, approved: 0, attention: 0, review: 0, rejected: 0, retired: 0 }, matching: 0, pages: 1, rows: [], needAttention: [] });
  await sources.menu('Type').selectOption({ label: 'Web page' });
  await expect(page.getByText('No sources match these filters.')).toBeVisible();

  api.json('GET', '/api/sources', SOURCES);
  await sources.list.getByRole('button', { name: 'Clear filters' }).first().click();
  await expect(page).toHaveURL('/sources');
  await expect(sources.rows()).toHaveCount(3);
  await expect(sources.menu('Type')).toHaveValue('');
});

test('Next shows the next 50 sources', async ({ page, api }) => {
  api.json('GET', '/api/sources', SOURCES);
  const sources = new SourcesPage(page);
  await sources.open();
  await expect(sources.rows()).toHaveCount(3);

  api.json('GET', '/api/sources', { ...SOURCES, page: 2, rows: Array.from({ length: 50 }, (_, i) => line(`src_${1000 + i}`, `Source ${51 + i}`)) });
  await sources.pages.getByRole('button', { name: 'Next' }).click();

  await expect(page).toHaveURL('/sources?page=2');
  await expect(sources.pages).toContainText('Showing 51–100 of 148');
  expect(api.sent('GET', '/api/sources').at(-1)?.query.get('page')).toBe('2');
});

test('opening a source shows its details and recent runs in a drawer over the list', async ({ page, api }) => {
  api.json('GET', '/api/sources', SOURCES);
  api.json('GET', '/api/sources/src_0001', details(LIBRARY));
  const sources = new SourcesPage(page);
  await sources.open('/sources?tab=approved');

  await sources.list.getByRole('link', { name: 'Mississauga Library · events' }).click();

  await expect(page).toHaveURL('/sources/src_0001?tab=approved');
  await expect(sources.drawer.getByRole('heading', { name: /Mississauga Library · events/ })).toBeVisible();
  await expect(sources.drawer).toContainText('Healthy');
  await expect(sources.drawer.getByRole('link', { name: /mississaugalibrary\.example\/events\.rss/ })).toHaveAttribute('target', '_blank');
  await expect(sources.fact('Type')).toHaveText('RSS feed');
  await expect(sources.fact('Adapter')).toHaveText('RSS feed · built-in');
  await expect(sources.fact('Terms')).toHaveText('Say nothing about automated access');
  await expect(sources.fact('Health, 30 days')).toHaveText('100% of runs worked');
  const runs = sources.drawer.getByRole('region', { name: 'Recent runs' }).getByRole('listitem');
  await expect(runs).toHaveCount(3);
  await expect(runs.first()).toContainText('12 written · 31 left out');
  await expect(runs.first()).toContainText('38 s');
  await expect(runs.nth(2)).toContainText('Nothing new');
  await expect(sources.rows()).toHaveCount(3);

  await sources.drawer.getByRole('button', { name: 'Close' }).last().click();

  await expect(sources.drawer).toBeHidden();
  await expect(page).toHaveURL('/sources?tab=approved');
});

test('a source awaiting review shows why it waits, what the terms say and its sample', async ({ page, api }) => {
  api.json('GET', '/api/sources', SOURCES);
  api.json('GET', '/api/sources/src_0005', TRILLIUM_DETAILS);
  const sources = new SourcesPage(page);

  await sources.open('/sources/src_0005');

  await expect(sources.drawer).toContainText('Awaiting review');
  await expect(sources.fact('Why it waits')).toHaveText('The agent couldn’t tell what the terms say');
  await expect(sources.drawer).toContainText('Content on this site may not be reproduced without permission.');
  await expect(sources.drawer.getByRole('heading', { name: 'Sample, 3 items' })).toBeVisible();
  await expect(sources.drawer).toContainText('Breastfeeding basics');
});

test('a source that needs attention shows why, under Needs you and in its drawer with its failed runs', async ({ page, api }) => {
  api.json('GET', '/api/sources', SOURCES);
  api.json('GET', '/api/sources/src_0004', PEEL_DETAILS);
  const sources = new SourcesPage(page);
  await sources.open();

  await expect(sources.needsYou.getByRole('link', { name: 'Peel Public Health · prenatal classes' })).toBeVisible();
  await expect(sources.needsYou).toContainText('3 runs in a row');
  await expect(sources.needsYou.getByRole('link', { name: '21 sources awaiting review' })).toHaveAttribute('href', '/sources?tab=review');
  await sources.needsYou.getByRole('button', { name: 'Open Peel Public Health · prenatal classes' }).click();

  await expect(page).toHaveURL('/sources/src_0004');
  await expect(sources.drawer.getByRole('alert')).toContainText('Returned no items, 3 runs in a row.');
  await expect(sources.drawer.getByRole('alert')).toContainText('Batch runs skip this source until you clear it');
  const runs = sources.drawer.getByRole('region', { name: 'Recent runs' }).getByRole('listitem');
  await expect(runs).toHaveCount(3);
  for (const run of await runs.all()) {
    await expect(run).toContainText('Failed:');
    await expect(run).toContainText('Returned no items');
  }
  await expect(sources.fact('Last good run')).toContainText('14 events');
});

test('an approved web page with no adapter says one must be generated', async ({ page, api }) => {
  const halton = line('src_0009', 'Halton Region · breastfeeding clinics', { type: 'html', lastRunAt: null, lastResult: null, health: null });
  api.json('GET', '/api/sources', { ...SOURCES, rows: [halton] });
  api.json('GET', '/api/sources/src_0009', details(halton, { recentRuns: [], runCount: 0 }));
  const sources = new SourcesPage(page);

  await sources.open('/sources/src_0009');

  await expect(sources.drawer).toContainText('No adapter yet');
  await expect(sources.drawer.getByRole('status').filter({ hasText: 'Approved, but no adapter fits.' })).toBeVisible();
  await expect(sources.fact('Adapter')).toHaveText('None yet');
  await expect(sources.row('Halton Region · breastfeeding clinics')).toContainText('No adapter yet');
});

test('rejected and retired sources say when and why', async ({ page, api }) => {
  const show = line('src_0012', 'GTA Baby & Kids Show', { state: 'rejected', everyMinutes: null, health: null });
  const york = line('src_0013', 'York Region · childcare open houses', { state: 'retired' });
  api.json('GET', '/api/sources', { ...SOURCES, rows: [show, york] });
  api.json('GET', '/api/sources/src_0012', details(show, { rejectedAt: '2026-12-15T19:31:00Z', rejectedReason: 'Terms forbid automated access', termsQuote: 'You may not use robots.' }));
  api.json('GET', '/api/sources/src_0013', details(york, { retiredAt: '2026-11-30T21:05:00Z' }));
  const sources = new SourcesPage(page);

  await sources.open('/sources/src_0012');
  await expect(sources.fact('Reason')).toHaveText('Terms forbid automated access');
  await expect(sources.fact('Terms say')).toHaveText('“You may not use robots.”');
  await sources.drawer.getByRole('button', { name: 'Close' }).last().click();
  await expect(page).toHaveURL('/sources');

  await sources.list.getByRole('link', { name: 'York Region · childcare open houses' }).click();
  await expect(sources.drawer).toContainText('It can’t run again; its 41 runs stay in the history.');
  await expect(sources.fact('Events written')).toHaveText('212 in all');
});

test('an empty catalog offers to start a campaign', async ({ page }) => {
  const sources = new SourcesPage(page);

  await sources.open();

  await expect(page.getByRole('heading', { name: 'No sources yet' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Start a campaign' }).last()).toHaveAttribute('href', '/campaigns');
});

test('a list that cannot load says so and tries again', async ({ page, api }) => {
  api.json('GET', '/api/sources', { title: 'Fonti hit an error' }, 500);
  const sources = new SourcesPage(page);
  await sources.open();
  await expect(page.getByRole('heading', { name: 'Couldn’t load the sources.' })).toBeVisible();

  api.json('GET', '/api/sources', SOURCES);
  await page.getByRole('button', { name: 'Try again' }).click();

  await expect(sources.rows()).toHaveCount(3);
});

test('a source that changes shows without a reload', async ({ page, api }) => {
  api.json('GET', '/api/sources', SOURCES);
  const sources = new SourcesPage(page);
  await sources.open();
  await expect(sources.row('Mississauga Library · events')).toContainText('Healthy');

  api.json('GET', '/api/sources', { ...SOURCES, rows: [{ ...LIBRARY, lastResult: 'running' }, PEEL, TRILLIUM] });
  await api.push('job', {});

  await expect(sources.row('Mississauga Library · events')).toContainText('Running', { timeout: 2000 });
});

test('a source that does not exist says so in the drawer', async ({ page, api }) => {
  api.json('GET', '/api/sources', SOURCES);
  api.json('GET', '/api/sources/src_9999', { title: 'No source with that ID.', status: 404 }, 404);
  const sources = new SourcesPage(page);

  await sources.open('/sources/src_9999');

  await expect(sources.drawer.getByRole('heading', { name: 'No source with that ID.' })).toBeVisible();
  await expect(sources.rows()).toHaveCount(3);
});

test('text from a source is shown as written, never as markup, and its address opens in a new tab', async ({ page, api }) => {
  const marked = { ...TRILLIUM, id: 'src_0007', name: '<b>Brampton</b> Library <img src="x">', url: 'https://brampton.example/events' };
  api.json('GET', '/api/sources', { ...SOURCES, rows: [marked] });
  api.json(
    'GET',
    '/api/sources/src_0007',
    {
      ...TRILLIUM_DETAILS,
      line: marked,
      termsQuote: '<script>document.title = "changed"</script>Do not copy.',
      sample: [{ title: '<i>Baby</i> time', start: '2027-01-14T15:00:00Z', venue: 'Main <u>branch</u>', url: null }],
    },
  );
  const sources = new SourcesPage(page);

  await sources.open('/sources/src_0007');

  await expect(sources.row('<b>Brampton</b> Library <img src="x">')).toBeVisible();
  await expect(sources.drawer).toContainText('<script>document.title = "changed"</script>Do not copy.');
  await expect(sources.drawer).toContainText('<i>Baby</i> time');
  await expect(sources.drawer).toContainText('Main <u>branch</u>');
  for (const made of ['b:text-is("Brampton")', 'i:text-is("Baby")', 'u:text-is("branch")', 'img[src="x"]', 'script:has-text("changed")']) {
    await expect(page.locator(made)).toHaveCount(0);
  }
  expect(await page.title()).not.toBe('changed');
  const address = sources.drawer.getByRole('link', { name: /brampton\.example\/events/ });
  await expect(address).toHaveAttribute('target', '_blank');
  await expect(address).toHaveAttribute('rel', 'noopener noreferrer');
});
