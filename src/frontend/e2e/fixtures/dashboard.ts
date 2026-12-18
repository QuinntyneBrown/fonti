import type { DashboardDto, RunLineDto, RunResult } from '@fonti/api';
import { EMPTY_DASHBOARD } from './api';

/** A run on the dashboard's list of last runs. */
export const run = (n: number, result: RunResult, extra: Partial<RunLineDto> = {}): RunLineDto => ({
  id: `run_${4822 - n}`,
  kind: 'job',
  sourceId: `src_000${n % 9}`,
  name: `Source ${n}`,
  result,
  startedAt: new Date(Date.now() - (n + 1) * 600_000).toISOString(),
  endedAt: result === 'running' ? null : new Date(Date.now() - (n + 1) * 600_000 + 38_000).toISOString(),
  count: 12,
  leftOut: 3,
  error: null,
  ...extra,
});

export const BUSY: DashboardDto = {
  ...EMPTY_DASHBOARD,
  sources: { total: 148, approved: 89, awaitingReview: 21, rejected: 30, retired: 8, needAttention: 7 },
  jobsRunning: 2,
  jobsQueued: 5,
  eventsToday: 1284,
  campaigns: [
    {
      id: 'cmp_0001',
      profileId: 'gta-pregnancy-early-years',
      name: 'Pregnancy and the early years in the GTA',
      waiting: false,
      startedAt: '2026-12-15T14:00:00Z',
      endsAt: '2026-12-18T14:00:00Z',
      timeLeft: '22:00:00',
      stepsDone: 412,
      steps: 1184,
      now: 'Prenatal classes · Brampton',
      candidatesFound: 233,
      approvedByRule: 96,
      awaitingReview: 21,
      eventsWritten: 9412,
    },
  ],
  lastRuns: [
    run(0, 'running', { name: 'Mississauga Library · events', sourceId: 'src_0006', id: 'run_4822' }),
    run(1, 'failed', { name: 'Peel Public Health · prenatal classes', error: 'The page answered 500 three times.' }),
    ...Array.from({ length: 8 }, (_, i) => run(i + 2, 'succeeded')),
  ],
};
