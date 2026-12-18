import type { SourceDetailsDto, SourceLineDto, SourcePageDto } from '@fonti/api';

const hoursAgo = (hours: number) => new Date(Date.now() - hours * 3_600_000).toISOString();

/** A source in a list, healthy and scheduled daily unless the test changes it. */
export function line(id: string, name: string, extra: Partial<SourceLineDto> = {}): SourceLineDto {
  return {
    id,
    name,
    url: `https://${id.replace('_', '')}.example/events.rss`,
    type: 'rss',
    state: 'approved',
    attention: null,
    failuresInARow: 0,
    everyMinutes: 1440,
    nextRunAt: new Date(Date.now() + 21 * 3_600_000).toISOString(),
    lastRunAt: hoursAgo(2),
    lastResult: 'succeeded',
    lastCount: 12,
    lastError: null,
    health: 100,
    topics: ['Pregnancy and the early years in the GTA'],
    adapter: null,
    queued: false,
    score: 82,
    scoreSet: false,
    favourite: false,
    rating: null,
    tags: [],
    visibility: 'unknown',
    troubleshooting: false,
    healthState: 'working',
    domain: `${id.replace('_', '')}.example`,
    foundAt: hoursAgo(24 * 10),
    attentionSince: null,
    eventsWritten: 120,
    access: 'open',
    matchedIn: [],
    ...extra,
  };
}

export const LIBRARY = line('src_0001', 'Mississauga Library · events', { url: 'https://mississaugalibrary.example/events.rss' });

export const PEEL = line('src_0004', 'Peel Public Health · prenatal classes', {
  healthState: 'attention',
  score: 31,
  attentionSince: hoursAgo(1),
  url: 'https://peelhealth.example/prenatal-classes',
  type: 'html',
  adapter: 'src_0004',
  attention: 'Returned no items',
  failuresInARow: 3,
  lastResult: 'failed',
  lastError: 'Returned no items',
  health: 62,
});

export const TRILLIUM = line('src_0005', 'Trillium Health · prenatal classes', {
  url: 'https://trilliumhealth.example/classes',
  type: 'html',
  state: 'proposed',
  everyMinutes: null,
  nextRunAt: null,
  lastRunAt: null,
  lastResult: null,
  lastCount: null,
  health: null,
});

/** The first page of every source: 148 in all, 7 needing attention and 21 awaiting review. */
export const SOURCES: SourcePageDto = {
  counts: { all: 148, approved: 89, attention: 7, review: 21, rejected: 25, retired: 6 },
  matching: 148,
  page: 1,
  pages: 3,
  rows: [LIBRARY, PEEL, TRILLIUM],
  needAttention: [PEEL],
  choices: {
    types: ['rss', 'jsonApi', 'html'],
    topics: [{ slug: 'gta-pregnancy-early-years', name: 'Pregnancy and the early years in the GTA' }],
    categories: ['Drop-ins and play', 'Health care', 'Prenatal classes and workshops'],
    tags: ['library', 'peel'],
    collections: [{ id: 'col_1', name: 'Peel libraries' }],
  },
  plainSearch: false,
  filterCounts: null,
};

const run = (id: string, hours: number, extra: Partial<SourceDetailsDto['recentRuns'][number]> = {}) => ({
  id,
  result: 'succeeded' as const,
  startedAt: hoursAgo(hours),
  endedAt: new Date(Date.now() - hours * 3_600_000 + 38_000).toISOString(),
  count: 12,
  leftOut: 31,
  error: null,
  ...extra,
});

/** Everything the drawer shows, for a healthy approved source unless the test changes it. */
export function details(source: SourceLineDto, extra: Partial<SourceDetailsDto> = {}): SourceDetailsDto {
  return {
    line: source,
    description: 'Story times and baby programs at the Mississauga libraries.',
    reason: 'Lists free baby and toddler programs in Mississauga.',
    access: 'open',
    apiKeyEnv: null,
    approvedAt: '2026-12-15T16:02:00Z',
    approvedBy: 'rule',
    approvalRules: [],
    waitsBecause: null,
    rejectedAt: null,
    rejectedReason: null,
    retiredAt: null,
    attentionSince: null,
    adapterTestedAt: null,
    termsUrl: null,
    terms: 'silent',
    termsQuote: null,
    robots: 'Allows /events.rss',
    rateLimit: null,
    sampledAt: '2026-12-15T15:40:00Z',
    sample: [],
    sampleNote: null,
    recentRuns: [run('run_4822', 2), run('run_4790', 26, { count: 7, leftOut: 29 }), run('run_4701', 50, { result: 'nothingNew', count: 0, leftOut: 0 })],
    runCount: 41,
    eventsWritten: 212,
    lastGood: null,
    score: { total: 82, reliability: 100, yield: 60, freshness: 100, completeness: 40 },
    stats: { finished: 12, worked: 12, read: 360, written: 144, withEvents: 11, lastWroteAt: hoursAgo(2) },
    scoreReason: null,
    note: null,
    noteChangedAt: null,
    troubleshootingLog: [],
    snoozedUntil: null,
    recoveredAt: null,
    collections: [],
    sameDomain: [],
    ...extra,
  };
}

export const PEEL_DETAILS = details(PEEL, {
  attentionSince: hoursAgo(1),
  recentRuns: [1, 25, 49].map((h, i) =>
    run(`run_47${i}0`, h, { result: 'failed', count: 0, leftOut: 0, error: 'Returned no items' }),
  ),
  lastGood: run('run_4600', 80, { count: 14 }),
});

export const TRILLIUM_DETAILS = details(TRILLIUM, {
  approvedAt: null,
  approvedBy: null,
  terms: null,
  termsQuote: 'Content on this site may not be reproduced without permission.',
  waitsBecause: 'The agent couldn’t tell what the terms say',
  robots: 'Allows /classes',
  sample: [
    { title: 'Prenatal class series (4 weeks)', start: '2027-01-14T00:00:00Z', venue: 'Mississauga Hospital', url: null },
    { title: 'Breastfeeding basics', start: '2027-01-17T15:00:00Z', venue: 'Credit Valley Hospital', url: null },
    { title: 'Labour and birth preparation', start: null, venue: 'Online', url: null },
  ],
  recentRuns: [],
  runCount: 0,
  eventsWritten: 0,
});
