import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { Router } from '@angular/router';
import { LiveUpdates, SourceDetailsDto, SourceRunDto, SourcesApi } from '@fonti/api';
import {
  Alert,
  ButtonDirective,
  DescriptionList,
  Dialog,
  Icon,
  Quote,
  RecentRun,
  RecentRuns,
  SampleList,
  Skeleton,
  SourceStatus,
  dateTime,
  dayTime,
  duration,
  every,
  plural,
  until,
} from '@fonti/components';
import { TERMS, TYPE_NAMES, inARow, needsAdapter, status } from './words';

/** One source in a drawer from the right, over the list, in each of its states (L2-055, L2-008, L2-035). */
@Component({
  selector: 'fn-source-drawer',
  imports: [Alert, ButtonDirective, DescriptionList, Dialog, Icon, Quote, RecentRuns, SampleList, Skeleton, SourceStatus],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './source-drawer.html',
})
export class SourceDrawer {
  private readonly api = inject(SourcesApi);
  private readonly live = inject(LiveUpdates);
  private readonly router = inject(Router);

  /** From /sources/:id. */
  readonly id = input.required<string>();

  protected readonly open = signal(true);
  protected readonly source = signal<SourceDetailsDto | null>(null);
  protected readonly problem = signal<'missing' | 'failed' | null>(null);
  private request = 0;

  protected readonly status = computed(() => {
    const s = this.source();
    return s ? status(s.line) : null;
  });

  protected readonly noAdapter = computed(() => {
    const s = this.source();
    return !!s && needsAdapter(s.line);
  });

  protected readonly facts = computed(() => {
    const s = this.source();
    return s ? facts(s) : [];
  });

  protected readonly runs = computed<RecentRun[]>(() => (this.source()?.recentRuns ?? []).map(recentRun));

  protected readonly sample = computed(() =>
    (this.source()?.sample ?? []).map((item) => ({
      title: item.title,
      detail: [item.start ? dateTime(item.start) : null, item.venue].filter(Boolean).join(' · ') || undefined,
    })),
  );

  protected readonly attention = computed(() => {
    const line = this.source()?.line;
    if (!line?.attention) return '';
    const runs = inARow(line);
    return runs ? `${line.attention}, ${runs} runs in a row.` : `${line.attention}.`;
  });

  constructor() {
    effect(() => {
      const id = this.id();
      this.live.sources();
      this.live.jobs();
      untracked(() => void this.load(id));
    });
    // Closing goes back to the list, with its tab, search and page.
    effect(() => {
      if (!this.open()) untracked(() => void this.router.navigate(['/sources'], { queryParamsHandling: 'preserve' }));
    });
  }

  private async load(id: string): Promise<void> {
    const request = ++this.request;
    if (this.source()?.line.id !== id) this.source.set(null);
    try {
      const source = await this.api.get(id);
      if (request !== this.request) return;
      this.source.set(source);
      this.problem.set(source ? null : 'missing');
    } catch {
      if (request === this.request) this.problem.set('failed');
    }
  }

  protected readonly dateTime = dateTime;

  protected close(): void {
    this.open.set(false);
  }
}

function approved(s: SourceDetailsDto): string {
  if (!s.approvedAt) return '—';
  return `${s.approvedBy === 'rule' ? 'By rule' : 'By you'} · ${dateTime(s.approvedAt)}`;
}

function facts(s: SourceDetailsDto): { label: string; value: string }[] {
  const line = s.line;
  const type = TYPE_NAMES[line.type];
  const items: [string, string | null | undefined][] =
    line.state === 'proposed'
      ? [
          ['Type', type],
          ['Access', s.access === 'apiKey' ? `API key${s.apiKeyEnv ? ` in ${s.apiKeyEnv}` : ''}` : s.access === 'signIn' ? 'Needs a sign-in' : 'Open'],
          ['robots.txt', s.robots],
          ['Sampled', s.sampledAt ? dayTime(s.sampledAt) : s.sampleNote],
          ['Why it waits', s.waitsBecause],
          ['Why it was included', s.reason],
          ['Topics', line.topics.join(', ')],
        ]
      : line.state === 'rejected'
        ? [
            ['Rejected', s.rejectedAt ? dateTime(s.rejectedAt) : null],
            ['Reason', s.rejectedReason],
            ['Terms say', s.termsQuote ? `“${s.termsQuote}”` : null],
            ['Type', type],
          ]
        : line.state === 'retired'
          ? [
              ['Type', type],
              ['Approved', approved(s)],
              ['Retired', s.retiredAt ? dateTime(s.retiredAt) : null],
              ['Last run', s.recentRuns[0] ? `${runWords(s.recentRuns[0])} · ${dateTime(s.recentRuns[0].startedAt)}` : 'Never'],
              ['Events written', `${s.eventsWritten.toLocaleString('en-CA')} in all`],
            ]
          : [
              ['Type', type],
              ['Adapter', line.adapter ? line.adapter : needsAdapter(line) ? 'None yet' : `${type} · built-in`],
              ['Adapter test', needsAdapter(line) || line.adapter ? (s.adapterTestedAt ? `Passed ${dateTime(s.adapterTestedAt)}` : 'Not run') : null],
              ['Approved', approved(s)],
              ['Terms', s.terms ? TERMS[s.terms] : null],
              ['robots.txt', s.robots],
              [
                'Schedule',
                line.everyMinutes
                  ? `${every(line.everyMinutes)}${line.attention ? ' · skipped' : line.nextRunAt ? (new Date(line.nextRunAt) <= new Date() ? ' · due now' : ` · next ${until(line.nextRunAt)}`) : ''}`
                  : 'Not scheduled',
              ],
              ['Health, 30 days', line.health === null ? 'No runs yet' : `${line.health}% of runs worked`],
              ['Last good run', line.attention && s.lastGood ? `${dateTime(s.lastGood.startedAt)} · ${plural(s.lastGood.count, 'event', 'events')}` : null],
              ['Topics', line.topics.join(', ')],
            ];
  return items.filter((item): item is [string, string] => !!item[1]).map(([label, value]) => ({ label, value }));
}

function runWords(run: SourceRunDto): string {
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

function recentRun(run: SourceRunDto): RecentRun {
  return {
    id: run.id,
    when: dayTime(run.startedAt),
    href: `/jobs/${run.id}`,
    detail: runWords(run),
    took: run.endedAt ? duration(new Date(run.endedAt).getTime() - new Date(run.startedAt).getTime()) : undefined,
    result: run.result === 'failed' ? 'bad' : run.result === 'succeeded' || run.result === 'nothingNew' ? 'good' : 'check',
  };
}
