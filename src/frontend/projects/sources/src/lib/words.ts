import type { SourceLineDto, SourceRunDto, SourceTab, SourceType, TermsVerdict } from '@fonti/api';
import { ActionRefused } from '@fonti/api';
import type { IconName, RecentRun, SourceRow } from '@fonti/components';
import { ago, dayTime, duration, every, until } from '@fonti/components';

/** Rows to a page, as GET /api/sources sends them (L2-060). */
export const PAGE_SIZE = 50;

/** The tabs of the Sources screen, in the mocks' order. */
export const TABS: readonly { tab: SourceTab; label: string }[] = [
  { tab: 'all', label: 'All' },
  { tab: 'approved', label: 'Approved' },
  { tab: 'attention', label: 'Needs attention' },
  { tab: 'review', label: 'Awaiting review' },
  { tab: 'rejected', label: 'Rejected' },
  { tab: 'retired', label: 'Retired' },
];

export const TYPE_NAMES: Record<SourceType, string> = {
  rss: 'RSS feed',
  atom: 'Atom feed',
  jsonApi: 'JSON API',
  graphql: 'GraphQL API',
  sitemap: 'Sitemap',
  csv: 'CSV file',
  download: 'Download',
  html: 'Web page',
};

const TYPE_ICONS: Record<SourceType, IconName> = {
  rss: 'rss',
  atom: 'rss',
  jsonApi: 'braces',
  graphql: 'braces',
  sitemap: 'globe',
  csv: 'file',
  download: 'download',
  html: 'globe',
};

/** The types a built-in adapter reads. The rest need a generated adapter (L2-012). */
const BUILT_IN: readonly SourceType[] = ['rss', 'atom', 'jsonApi', 'csv', 'sitemap'];

export const TERMS: Record<TermsVerdict, string> = {
  allows: 'Allow automated access',
  silent: 'Say nothing about automated access',
  forbids: 'Forbid automated access',
};

/** Whether a built-in adapter reads this type, so that there is no adapter to generate. */
export function hasBuiltIn(type: SourceType): boolean {
  return BUILT_IN.includes(type);
}

/** Approved, but no built-in adapter reads its type and none has been generated. */
export function needsAdapter(line: SourceLineDto): boolean {
  return line.state === 'approved' && !line.adapter && !BUILT_IN.includes(line.type);
}

/** The status pill a source shows, in the list and in its drawer. */
export function status(line: SourceLineDto): { status: string; tone: SourceRow['tone'] } {
  if (line.attention) return { status: 'Needs attention', tone: 'bad' };
  switch (line.state) {
    case 'proposed':
      return { status: 'Awaiting review', tone: 'quiet' };
    case 'rejected':
      return { status: 'Rejected', tone: 'quiet' };
    case 'retired':
      return { status: 'Retired', tone: 'quiet' };
  }
  if (needsAdapter(line)) return { status: 'No adapter yet', tone: 'quiet' };
  return line.lastResult === 'running' ? { status: 'Running', tone: 'good' } : { status: 'Healthy', tone: 'good' };
}

/** How many runs in a row failed, when that adds to the reason: "Failed 3 runs in a row" says it already. */
export function inARow(line: SourceLineDto): number | undefined {
  return line.failuresInARow > 1 && !line.attention?.includes('in a row') ? line.failuresInARow : undefined;
}

/** Why it needs attention, with how many runs in a row failed. */
export function reason(line: SourceLineDto): string | undefined {
  if (!line.attention) return undefined;
  const runs = inARow(line);
  return runs ? `${line.attention} · ${runs} runs in a row` : line.attention;
}

/** The address without its scheme, as the list shows it. */
export function address(url: string): string {
  return url.replace(/^https?:\/\//, '').replace(/\/$/, '');
}

/** "Daily · next in 21 h", "Not scheduled" or "Not yet". */
export function schedule(line: SourceLineDto, now = new Date()): { often: string; next: string } {
  if (line.state !== 'approved') return { often: 'Not yet', next: '' };
  if (!line.everyMinutes) return { often: 'Not scheduled', next: '' };
  const next = line.attention
    ? 'Skipped'
    : line.lastResult === 'running'
      ? 'Running now'
      : line.nextRunAt
        ? new Date(line.nextRunAt) <= now
          ? 'Due now'
          : `Next ${until(line.nextRunAt, now)}`
        : '';
  return { often: every(line.everyMinutes), next };
}

/** What the last run did, such as "12 written", "Nothing new" or its error. */
export function lastResult(line: SourceLineDto): string {
  switch (line.lastResult) {
    case 'succeeded':
      return line.lastCount === null ? 'Worked' : `${line.lastCount} written`;
    case 'nothingNew':
      return 'Nothing new';
    case 'failed':
      return line.lastError ?? 'Failed';
    case 'running':
      return 'Running';
    case 'queued':
      return 'Queued';
    case 'cancelled':
      return 'Cancelled';
    default:
      return '';
  }
}

/** One row of the list. Every row opens the source's drawer. */
export function row(line: SourceLineDto, now = new Date()): SourceRow {
  const { often, next } = schedule(line, now);
  return {
    id: line.id,
    name: line.name,
    href: `/sources/${line.id}`,
    address: address(line.url),
    icon: TYPE_ICONS[line.type],
    ...status(line),
    schedule: often,
    next,
    last: line.lastRunAt ? ago(line.lastRunAt, now) : 'never',
    result: lastResult(line),
    events: null,
    health: line.health === null ? null : `${line.health}%`,
    healthLevel: line.health === null || line.health >= 95 ? undefined : line.health >= 80 ? 'fair' : 'bad',
    reason: reason(line),
    action: line.state === 'proposed' ? 'Review' : 'Open',
  };
}

/** What a run did, such as "12 written · 31 left out", "Nothing new" or its error. */
export function runWords(run: SourceRunDto): string {
  switch (run.result) {
    case 'succeeded':
      return run.leftOut ? `${run.count} written · ${run.leftOut} left out` : `${run.count} written`;
    case 'nothingNew':
      return 'Nothing new';
    case 'failed':
      return run.error ?? 'Failed';
    case 'running':
      return 'Running';
    case 'queued':
      return 'Queued';
    case 'cancelled':
      return 'Cancelled';
  }
}

/** A run as a source's recent runs list it. */
export function recentRun(run: SourceRunDto): RecentRun {
  return {
    id: run.id,
    when: dayTime(run.startedAt),
    href: `/jobs/${run.id}`,
    detail: runWords(run),
    took: run.endedAt ? duration(new Date(run.endedAt).getTime() - new Date(run.startedAt).getTime()) : undefined,
    result: run.result === 'failed' ? 'bad' : run.result === 'succeeded' || run.result === 'nothingNew' ? 'good' : 'check',
  };
}

/** What Fonti said when it refused an action, or that it didn't answer. */
export function refusal(problem: unknown): string {
  return problem instanceof ActionRefused && problem.reason ? problem.reason : 'Fonti didn’t answer. Try again.';
}

/** "Failing for 9 days" once a source has needed attention for 7 days or more (L2-072). */
export function failingFor(line: SourceLineDto, now = new Date()): string | null {
  if (!line.attention || !line.attentionSince) return null;
  const days = Math.floor((now.getTime() - new Date(line.attentionSince).getTime()) / 86_400_000);
  return days >= 7 ? `Failing for ${days} days` : null;
}
