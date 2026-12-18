import type { DuplicateSetDto, SourceDetailsDto, SourceLineDto, SourceRunDto } from '@fonti/api';
import { details, line } from './sources';

const daysAgo = (days: number) => new Date(Date.now() - days * 86_400_000).toISOString();

function run(id: string, days: number, extra: Partial<SourceRunDto> = {}): SourceRunDto {
  return {
    id,
    result: 'failed',
    startedAt: daysAgo(days),
    endedAt: new Date(Date.now() - days * 86_400_000 + 12_000).toISOString(),
    count: 0,
    leftOut: 0,
    error: 'The page has no events list',
    ...extra,
  };
}

/** Failing for 9 days: the page it reads changed. */
export const BRAMPTON = line('src_0021', 'Brampton Library · baby time', {
  type: 'html',
  adapter: 'src_0021',
  healthState: 'attention',
  attention: 'Failed 12 runs in a row',
  attentionSince: daysAgo(9),
  failuresInARow: 12,
  lastResult: 'failed',
  lastError: 'The page has no events list',
  health: 20,
  score: 24,
});

/** Needing attention since yesterday. */
export const OAKVILLE = line('src_0022', 'Oakville Parent Centre · drop-ins', {
  healthState: 'attention',
  attention: 'Returned no items',
  attentionSince: daysAgo(1),
  failuresInARow: 3,
  lastResult: 'failed',
  lastError: 'Returned no items',
  health: 70,
  score: 55,
});

/** Flagged by the owner, though it works. */
export const MILTON = line('src_0023', 'Milton EarlyON · programs', { troubleshooting: true, score: 64 });

/** The queue as GET /api/sources/troubleshoot answers it: longest failing first, then flagged. */
export const QUEUE: SourceLineDto[] = [BRAMPTON, OAKVILLE, MILTON];

/** Twelve failed runs, newest first, after a good run ten days ago. */
export const BRAMPTON_DETAILS: SourceDetailsDto = details(BRAMPTON, {
  attentionSince: BRAMPTON.attentionSince,
  recentRuns: Array.from({ length: 12 }, (_, i) => run(`run_51${String(i).padStart(2, '0')}`, i * 0.75 + 0.1)),
  runCount: 40,
  lastGood: run('run_5001', 10, { result: 'succeeded', count: 38, leftOut: 2, error: null }),
  troubleshootingLog: [
    { at: daysAgo(2), text: 'Recorded a new fixture: the page now loads its events with a script.' },
    { at: daysAgo(5), text: 'Checked robots.txt: still allowed.' },
  ],
});

export const OAKVILLE_DETAILS: SourceDetailsDto = details(OAKVILLE, {
  attentionSince: OAKVILLE.attentionSince,
  recentRuns: [run('run_5201', 0.2, { error: 'Returned no items' }), run('run_5202', 1, { result: 'succeeded', count: 9, error: null })],
  lastGood: run('run_5202', 1, { result: 'succeeded', count: 9, error: null }),
});

export const MILTON_DETAILS: SourceDetailsDto = details(MILTON);

/** Two sets of sources that share a domain. */
export const DUPLICATES: DuplicateSetDto[] = [
  {
    domain: 'torontopubliclibrary.example',
    sources: [
      { id: 'src_0031', name: 'Toronto Public Library · events feed', state: 'approved', score: 88 },
      { id: 'src_0032', name: 'Toronto Public Library · baby time page', state: 'approved', score: 41 },
      { id: 'src_0033', name: 'Toronto Public Library · calendar', state: 'proposed', score: null },
    ],
  },
  {
    domain: 'peelregion.example',
    sources: [
      { id: 'src_0041', name: 'Peel Public Health · prenatal classes', state: 'approved', score: 31 },
      { id: 'src_0042', name: 'Peel prenatal registration page', state: 'proposed', score: null },
    ],
  },
];
