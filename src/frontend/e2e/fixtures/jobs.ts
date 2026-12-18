import type { JobPageDto, RunDetailsDto, JobRunDto } from '@fonti/api';

const minutesAgo = (minutes: number) => new Date(Date.now() - minutes * 60_000).toISOString();

/** A job run in a list, succeeded unless the test changes it. */
export function run(id: string, sourceId: string, sourceName: string, extra: Partial<JobRunDto> = {}): JobRunDto {
  return {
    id,
    sourceId,
    sourceName,
    kind: 'job',
    topic: 'gta-pregnancy-early-years',
    startedAt: minutesAgo(30),
    endedAt: new Date(Date.now() - 30 * 60_000 + 38_000).toISOString(),
    result: 'succeeded',
    count: 12,
    leftOut: 31,
    error: null,
    ...extra,
  };
}

export const RUNNING = run('run_4822', 'src_0006', 'City of Mississauga · drop-in programs', {
  startedAt: minutesAgo(2),
  endedAt: null,
  result: 'running',
  count: 0,
  leftOut: 0,
});
export const SUCCEEDED = run('run_4821', 'src_0001', 'Mississauga Library · events');
export const FAILED = run('run_4818', 'src_0004', 'Peel Public Health · prenatal classes', {
  result: 'failed',
  count: 0,
  leftOut: 0,
  error: 'Returned no items',
});

export function jobs(rows: JobRunDto[], extra: Partial<JobPageDto> = {}): JobPageDto {
  return {
    counts: { all: rows.length, running: 1, queued: 0, succeeded: 1, failed: 1, cancelled: 0 },
    eventsToday: 1284,
    matching: rows.length,
    page: 1,
    pages: 1,
    rows,
    queued: [],
    topics: [
      { slug: 'gta-pregnancy-early-years', name: 'Pregnancy and the early years in the GTA' },
      { slug: 'peel-seniors', name: 'Seniors programs in Peel' },
    ],
    ...extra,
  };
}

export function runDetails(line: JobRunDto, extra: Partial<RunDetailsDto> = {}): RunDetailsDto {
  return {
    line,
    sourceUrl: 'https://mississaugalibrary.example/events.rss',
    requests: 1,
    outputPath: line.result === 'succeeded' ? `/home/me/.fonti/output/gta-pregnancy-early-years/${line.sourceId}/20261217T154112Z.json` : null,
    hasFile: line.result === 'succeeded',
    truncated: false,
    leftOutBy: line.result === 'succeeded' ? { 'Ended already': 8, Undated: 4, 'Out of scope': 19 } : {},
    notes: [],
    eventCount: line.result === 'succeeded' ? 12 : 0,
    events:
      line.result === 'succeeded'
        ? [
            { title: 'Baby and me storytime', start: '2026-12-18T10:30:00-05:00', end: '2026-12-18T11:00:00-05:00', venue: 'Courtneypark Library', area: 'Mississauga', category: 'Drop-ins and play', price: 0 },
            { title: 'Toddler time', start: '2026-12-20T10:30:00-05:00', end: null, venue: 'Meadowvale Library', area: 'Mississauga', category: 'Drop-ins and play', price: null },
          ]
        : [],
    log: [
      { at: line.startedAt, level: 'information', message: `Job started for ${line.sourceId}` },
      line.result === 'failed'
        ? { at: line.startedAt, level: 'error', message: 'Returned no items' }
        : { at: line.startedAt, level: 'warning', message: '4 items have no start date and were left out' },
    ],
    canCancel: line.result === 'running',
    ...extra,
  };
}
