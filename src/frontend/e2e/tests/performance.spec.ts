// Acceptance Test
// Traces to: L2-060, L2-079
// Description: with 10,000 sources and 100,000 runs, the Sources, Jobs and Find by tag screens show
// their first 50 rows within 1 second, and a search shows its result within 300 milliseconds.

import { expect, test } from '../fixtures/api';
import { jobs, run } from '../fixtures/jobs';
import { line } from '../fixtures/sources';
import { DESIGN_TAGS, RECORDS } from '../fixtures/tagged';

const SOURCES = 10_000;
const RUNS = 100_000;
const PAGE = 50;

const sourceRows = (prefix: string, n: number) => Array.from({ length: n }, (_, i) => line(`src_${String(i + 1).padStart(5, '0')}`, `${prefix} ${i + 1}`));

const catalog = {
  counts: { all: SOURCES, approved: 6_000, attention: 120, review: 2_000, rejected: 1_500, retired: 500 },
  matching: SOURCES,
  page: 1,
  pages: SOURCES / PAGE,
  rows: sourceRows('Source', PAGE),
  needAttention: [],
  choices: { types: [], topics: [], categories: [] },
};

/** Notes, from the moment the page starts, when it first shows this many rows of the list. */
function timeRows(rows: number): () => number | undefined {
  const w = window as unknown as { shownAt?: number };
  const shown = () => [...document.querySelectorAll('a')].filter((a) => /^Source \d+$/.test(a.textContent?.trim() ?? '')).length;
  new MutationObserver((_, observer) => {
    if (shown() >= rows) {
      w.shownAt = performance.now();
      observer.disconnect();
    }
  }).observe(document, { childList: true, subtree: true });
  return () => w.shownAt;
}

test('10,000 sources show their first 50 within 1 second, and a search answers within 300 milliseconds', async ({ page, api }) => {
  api.json('GET', '/api/sources', catalog);
  await page.addInitScript(timeRows, PAGE);

  await page.goto('/sources');

  await expect(page.getByRole('link', { name: /^Source \d+$/ })).toHaveCount(PAGE);
  await expect(page.getByText(`Showing 1–50 of 10,000`)).toBeVisible();
  expect(await page.evaluate(() => (window as unknown as { shownAt: number }).shownAt)).toBeLessThan(1000);

  api.json('GET', '/api/sources', { ...catalog, matching: 11, pages: 1, rows: sourceRows('Library', 11) });
  const took = await page.getByRole('searchbox').evaluate(async (search: HTMLInputElement) => {
    const libraries = () => [...document.querySelectorAll('a')].filter((a) => /^Library \d+$/.test(a.textContent?.trim() ?? '')).length;
    const start = performance.now();
    search.value = 'Library';
    search.dispatchEvent(new Event('input', { bubbles: true }));
    return new Promise<number>((resolve) => {
      const check = () => (libraries() === 11 ? resolve(performance.now() - start) : requestAnimationFrame(check));
      check();
    });
  });

  expect(took).toBeLessThan(300);
  await expect(page.getByText('Showing 1–11 of 11')).toBeVisible();
});

test('100,000 runs show their first 50 within 1 second', async ({ page, api }) => {
  const rows = Array.from({ length: PAGE }, (_, i) => run(`run_${RUNS - i}`, `src_${String((i % 9) + 1).padStart(4, '0')}`, `Source ${i + 1}`));
  api.json('GET', '/api/jobs', jobs(rows, { counts: { all: RUNS, running: 0, queued: 0, succeeded: 95_000, failed: 4_000, cancelled: 1_000 }, matching: RUNS, pages: RUNS / PAGE }));
  await page.addInitScript(timeRows, PAGE);

  await page.goto('/jobs');

  await expect(page.getByRole('link', { name: /^Source \d+$/ })).toHaveCount(PAGE);
  await expect(page.getByText('Showing 1–50 of 100,000')).toBeVisible();
  expect(await page.evaluate(() => (window as unknown as { shownAt: number }).shownAt)).toBeLessThan(1000);
});

test('Find by tag shows the first 50 of 110,014 records within 1 second, and a search answers within 300 milliseconds', async ({ page, api }) => {
  const rows = (prefix: string, n: number) => Array.from({ length: n }, (_, i) => ({ ...RECORDS[0], id: `src_${10_001 + i}`, title: `${prefix} ${i + 1}` }));
  const everything = { sources: SOURCES, jobs: RUNS, campaigns: 14, matching: SOURCES + RUNS + 14, empty: false, page: 1, pages: 2201, rows: rows('Source', PAGE) };
  api.json('GET', '/api/tags', DESIGN_TAGS);
  api.json('GET', '/api/tagged', everything);
  await page.addInitScript(timeRows, PAGE);

  await page.goto('/tags');

  await expect(page.getByRole('link', { name: /^Source \d+$/ })).toHaveCount(PAGE);
  await expect(page.getByText('Showing 1–50 of 110,014')).toBeVisible();
  expect(await page.evaluate(() => (window as unknown as { shownAt: number }).shownAt)).toBeLessThan(1000);

  api.json('GET', '/api/tagged', { ...everything, sources: 11, jobs: 0, campaigns: 0, matching: 11, pages: 1, rows: rows('Library', 11) });
  const took = await page.getByRole('searchbox', { name: 'Search titles and tags' }).evaluate(async (search: HTMLInputElement) => {
    const libraries = () => [...document.querySelectorAll('a')].filter((a) => /^Library \d+$/.test(a.textContent?.trim() ?? '')).length;
    const start = performance.now();
    search.value = 'Library';
    search.dispatchEvent(new Event('input', { bubbles: true }));
    return new Promise<number>((resolve) => {
      const check = () => (libraries() === 11 ? resolve(performance.now() - start) : requestAnimationFrame(check));
      check();
    });
  });

  expect(took).toBeLessThan(300);
  await expect(page.getByText('11 records, no tags chosen, matching “Library”')).toBeVisible();
});
