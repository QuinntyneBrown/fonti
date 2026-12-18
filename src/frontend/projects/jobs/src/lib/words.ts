import type { JobTab, QueuedLineDto, JobRunDto, RunResult } from '@fonti/api';
import type { SourceRow } from '@fonti/components';
import { ago, clockTime, duration, whichDay } from '@fonti/components';

/** Rows to a page, as GET /api/jobs sends them. */
export const PAGE_SIZE = 50;

/** The result tabs of the Jobs screen, in the mocks' order. */
export const TABS: readonly { tab: JobTab; label: string }[] = [
  { tab: 'all', label: 'All' },
  { tab: 'running', label: 'Running' },
  { tab: 'queued', label: 'Queued' },
  { tab: 'succeeded', label: 'Succeeded' },
  { tab: 'failed', label: 'Failed' },
  { tab: 'cancelled', label: 'Cancelled' },
];

export const RESULTS: Record<RunResult, { word: string; tone: SourceRow['tone'] }> = {
  queued: { word: 'Queued', tone: 'quiet' },
  running: { word: 'Running', tone: 'quiet' },
  succeeded: { word: 'Succeeded', tone: 'good' },
  nothingNew: { word: 'Nothing new', tone: 'good' },
  failed: { word: 'Failed', tone: 'bad' },
  cancelled: { word: 'Cancelled', tone: 'quiet' },
};

/** How long a run took, or has taken so far. */
export function took(line: JobRunDto, now = new Date()): string {
  return duration((line.endedAt ? new Date(line.endedAt) : now).getTime() - new Date(line.startedAt).getTime());
}

/** What the toast says once a source is queued. */
export function queuedMessage(name: string): string {
  return `Queued ${name}. It starts when a slot is free.`;
}

/** One run in the list. A running one can be cancelled, a failed one retried; the rest open. */
export function runRow(line: JobRunDto, now = new Date()): SourceRow {
  const name = line.sourceName ?? line.sourceId ?? line.id;
  const running = line.result === 'running';
  return {
    id: line.id,
    name,
    href: `/jobs/${line.id}`,
    address: line.sourceId ? `${line.id} · ${line.sourceId}` : line.id,
    icon: 'jobs',
    status: RESULTS[line.result].word,
    tone: RESULTS[line.result].tone,
    schedule: clockTime(line.startedAt),
    next: running ? `Started ${ago(line.startedAt, now).toLowerCase()}` : whichDay(line.startedAt, now),
    last: took(line, now),
    result: '',
    events: running ? null : line.count,
    health: running || line.result === 'failed' ? null : String(line.leftOut),
    reason: line.result === 'failed' ? (line.error ?? undefined) : undefined,
    action: running ? 'Cancel' : line.result === 'failed' && line.sourceId ? 'Retry' : 'Open',
    actionHref: running || (line.result === 'failed' && line.sourceId) ? undefined : `/jobs/${line.id}`,
  };
}

/** A source waiting for a slot, which has no run yet. */
export function queuedRow(queued: QueuedLineDto, now = new Date()): SourceRow {
  return {
    id: `queued-${queued.sourceId}`,
    name: queued.name,
    href: `/sources/${queued.sourceId}`,
    address: `${queued.sourceId} · ${queued.host}`,
    icon: 'clock',
    status: 'Queued',
    tone: 'quiet',
    schedule: clockTime(queued.queuedAt),
    next: `Queued ${ago(queued.queuedAt, now).toLowerCase()}`,
    last: '—',
    result: '',
    events: null,
    health: null,
    action: 'Queued',
  };
}
