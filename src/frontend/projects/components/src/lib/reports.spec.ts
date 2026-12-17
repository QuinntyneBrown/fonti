// L2-028, L2-053, L2-054, L2-055, L2-056, L2-059
import { render } from '../testing';
import {
  StatRow,
  CampaignCard,
  CoverageGrid,
  EventTable,
  RunLog,
  LeftOutList,
  GenerationSteps,
  SampleList,
  Quote,
  CategoryList,
  Chips,
} from '../public-api';
it('pairs dashboard counts with labels, context and severity', async () => {
  const { root } = await render(StatRow, {
    items: [{ label: 'Failed', value: 0, detail: 'Today', level: 'bad' }],
  });
  expect(root.querySelector('[data-level=bad] .stat__value')?.textContent).toBe('0');
  expect(root.textContent).toContain('Failed');
  expect(root.textContent).toContain('Today');
});
it('shows linked campaign progress and handles an unplanned run', async () => {
  const { root, update } = await render(CampaignCard, {
    heading: 'Early years',
    href: '/campaigns/1',
    state: 'running',
    window: 'Today',
    completed: 412,
    total: 1184,
    summary: '21 awaiting review',
  });
  expect(root.querySelector('h2 a')?.textContent).toContain('Early years');
  expect(root.querySelector('.src-status--good')?.textContent).toContain('Running');
  expect(root.querySelector('[role=progressbar]')?.getAttribute('aria-valuenow')).toBe('34.8');
  expect(root.textContent).toContain('21 awaiting review');
  await update({ state: 'waiting', completed: 0, total: 0 });
  expect(root.querySelector('[role=progressbar]')?.hasAttribute('aria-valuenow')).toBe(false);
  expect(root.querySelector('.src-status--quiet')?.textContent).toContain('budget');
});
it('distinguishes a zero result, a current search, a hit and an unsearched municipality', async () => {
  const { root } = await render(CoverageGrid, {
    municipalities: ['A', 'B', 'C', 'D'],
    rows: [
      {
        category: 'Classes',
        cells: [
          { state: 'low', sources: 0, events: 0 },
          { state: 'now', sources: 1, events: 1 },
          { state: 'ok', sources: 2, events: 3 },
        ],
      },
    ],
  });
  expect(root.querySelector('th[scope=row]')?.textContent).toContain('Classes');
  expect(root.querySelectorAll('td')).toHaveLength(4);
  for (const [state, value] of Object.entries({
    low: '0 events',
    now: 'Searching now',
    ok: '3 events',
    none: 'Not yet',
  }))
    expect(root.querySelector('[data-cov=' + state + ']')?.textContent).toContain(value);
});
it('shows only the first twenty events, keeping missing fields distinct from free', async () => {
  const event = { title: 'Play', start: '10 am', venue: 'Hall', area: 'GTA', category: 'Class' };
  const { root } = await render(EventTable, {
    events: [event, { ...event, end: '11 am', price: 0 }, ...Array(20).fill(event)],
  });
  expect(root.querySelectorAll('tbody tr')).toHaveLength(20);
  expect(root.querySelectorAll('.missing')).toHaveLength(19);
  expect(root.querySelector('tr:nth-child(2) td[data-label=Price]')?.textContent).toContain('0');
  expect(root.textContent).toContain('No end time stated');
});
it('renders untrusted samples, terms and log messages literally', async () => {
  const text = '<img src=x onerror=alert(1)>';
  const log = await render(RunLog, { lines: [{ time: '10:20', level: 'error', message: text }] });
  const sample = await render(SampleList, { items: [{ title: text, detail: 'Saturday' }] });
  const quote = await render(Quote, { text });
  expect(log.root.querySelector('[data-level=error] time')?.textContent).toBe('10:20');
  expect(sample.root.querySelector('small')?.textContent).toBe('Saturday');
  expect(quote.root.querySelector('blockquote')).toBeTruthy();
  for (const { root } of [log, sample, quote]) {
    expect(root.textContent).toContain(text);
    expect(root.querySelector('img')).toBeNull();
  }
});
it('exposes generation states for assistive technology', async () => {
  const { root } = await render(GenerationSteps, {
    steps: ['done', 'now', 'wait', 'failed'].map((state) => ({ state, label: 'Write' })),
  });
  expect(root.querySelectorAll('[aria-live=polite] li')).toHaveLength(4);
  expect(root.querySelector('[aria-current=step]')?.textContent).toContain('Write');
  expect(root.querySelector('[data-step=failed]')?.textContent).toContain('Failed');
});
it('retains exclusion counts and ordered category descriptions and chips', async () => {
  const left = await render(LeftOutList, { items: [{ reason: 'Duplicate', count: 3 }] });
  expect(left.root.querySelector('.left-out b')?.textContent).toBe('3');
  expect(left.root.textContent).toContain('Duplicate');
  const categories = await render(CategoryList, {
    items: [
      { name: 'Play', description: 'Outdoor' },
      { name: 'Reading', description: 'Indoor' },
    ],
  });
  expect(categories.root.querySelector('ol li:nth-child(2) small')?.textContent).toBe('Indoor');
  const chips = await render(Chips, { items: ['Brampton', 'Toronto'] });
  expect(chips.root.querySelectorAll('.chips-inline li')).toHaveLength(2);
});
