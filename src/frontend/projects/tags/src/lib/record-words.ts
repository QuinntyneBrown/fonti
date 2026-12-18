import type { TaggedKind, TaggedRecordDto } from '@fonti/api';
import { type IconName, ago, plural, shortDate } from '@fonti/components';

interface Word {
  word: string;
  tone?: 'bad' | 'warn';
}

const KINDS: Record<TaggedKind, { label: string; icon: IconName; path: string }> = {
  source: { label: 'Source', icon: 'sources', path: 'sources' },
  job: { label: 'Job', icon: 'jobs', path: 'jobs' },
  campaign: { label: 'Campaign', icon: 'campaigns', path: 'campaigns' },
};

/** A record's status in the words the Sources, Jobs and Campaigns screens use. */
const STATUS: Record<TaggedKind, Record<string, Word>> = {
  source: {
    'needs-attention': { word: 'Needs attention', tone: 'bad' },
    proposed: { word: 'Awaiting review' },
    approved: { word: 'Healthy' },
    rejected: { word: 'Rejected' },
    retired: { word: 'Retired' },
  },
  job: {
    queued: { word: 'Queued' },
    running: { word: 'Running' },
    succeeded: { word: 'Succeeded' },
    'nothing-new': { word: 'Nothing new' },
    failed: { word: 'Failed', tone: 'bad' },
    cancelled: { word: 'Cancelled' },
  },
  campaign: {
    running: { word: 'Running' },
    waiting: { word: 'Waiting' },
    stopping: { word: 'Stopping' },
    stopped: { word: 'Stopped', tone: 'warn' },
    finished: { word: 'Finished' },
  },
};

/** A found record as its row shows it. */
export interface RecordWords {
  /** "Source", "Job" or "Campaign". */
  kind: string;
  icon: IconName;
  status: string;
  tone: 'bad' | 'warn' | null;
  /** A source's address; when a job started and what it wrote or why it failed; which campaign it is, what it found and when it started. */
  context: string;
  /** Where the record opens: the source's drawer, the run's page or the campaign's page. */
  href: string;
}

export function recordWords(record: TaggedRecordDto, now = new Date()): RecordWords {
  const kind = KINDS[record.kind];
  const status = STATUS[record.kind][record.status] ?? { word: record.status };
  return {
    kind: kind.label,
    icon: kind.icon,
    status: status.word,
    tone: status.tone ?? null,
    context: context(record, now),
    href: `/${kind.path}/${encodeURIComponent(record.id)}`,
  };
}

function context(record: TaggedRecordDto, now: Date): string {
  switch (record.kind) {
    case 'source':
      return (record.context ?? '').replace(/^https?:\/\//, '').replace(/\/$/, '');
    case 'job': {
      const when = record.at ? ago(record.at, now) : '';
      // "Started 2 h ago", "Started yesterday", "Started Dec 15".
      const started = when ? `Started ${/^(Just|Today|Yesterday)/.test(when) ? when.toLowerCase() : when}` : '';
      const wrote = record.status === 'failed' && record.context ? record.context : plural(record.count ?? 0, 'event', 'events');
      return [started, wrote].filter(Boolean).join(' · ');
    }
    case 'campaign':
      return [record.context, plural(record.count ?? 0, 'source found', 'sources found'), record.at ? `started ${shortDate(record.at, now)}` : null]
        .filter(Boolean)
        .join(' · ');
  }
}
