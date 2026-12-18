import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { Router } from '@angular/router';
import { ActionRefused, JobsApi, LiveUpdates, SourceDetailsDto, SourceRunDto, SourcesApi } from '@fonti/api';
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
  Toasts,
  dateTime,
  dayTime,
  duration,
  every,
  plural,
  until,
} from '@fonti/components';
import { ApproveSource } from './actions/approve-source';
import { GenerateAdapter } from './actions/generate-adapter';
import { RejectSource } from './actions/reject-source';
import { RetireSource } from './actions/retire-source';
import { ScheduleSource } from './actions/schedule-source';
import { TERMS, TYPE_NAMES, address, hasBuiltIn, inARow, needsAdapter, status } from './words';

/** One source in a drawer from the right, over the list, in each of its states (L2-055, L2-008, L2-035). */
@Component({
  selector: 'fn-source-drawer',
  imports: [
    Alert,
    ApproveSource,
    ButtonDirective,
    DescriptionList,
    Dialog,
    GenerateAdapter,
    Icon,
    Quote,
    RecentRuns,
    RejectSource,
    RetireSource,
    SampleList,
    ScheduleSource,
    Skeleton,
    SourceStatus,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './source-drawer.html',
})
export class SourceDrawer {
  private readonly api = inject(SourcesApi);
  private readonly jobs = inject(JobsApi);
  private readonly live = inject(LiveUpdates);
  private readonly router = inject(Router);
  private readonly toasts = inject(Toasts);

  /** From /sources/:id. */
  readonly id = input.required<string>();

  protected readonly open = signal(true);
  protected readonly source = signal<SourceDetailsDto | null>(null);
  protected readonly problem = signal<'missing' | 'failed' | null>(null);
  /** The dialog open over the drawer. */
  protected readonly action = signal<'approve' | 'reject' | 'retire' | 'schedule' | 'generate' | null>(null);
  protected readonly recording = signal(false);
  protected readonly testing = signal(false);
  protected readonly queuing = signal(false);

  /** Run now's words: a source already queued or running can't be queued again (L2-054). */
  protected readonly runWord = computed(() => {
    const line = this.source()?.line;
    return line?.queued ? 'Queued' : line?.lastResult === 'running' ? 'Running' : null;
  });
  private request = 0;

  protected readonly status = computed(() => {
    const s = this.source();
    return s ? status(s.line) : null;
  });

  protected readonly noAdapter = computed(() => {
    const s = this.source();
    return !!s && needsAdapter(s.line);
  });

  /** "Retired Dec 17, 8:25 p.m." as a sentence, without a second full stop after "p.m.". */
  protected readonly retired = computed(() => {
    const at = this.source()?.retiredAt;
    const words = at ? `Retired ${dateTime(at)}` : 'Retired';
    return words.endsWith('.') ? words : `${words}.`;
  });

  /** The buttons the drawer's footer shows, as the mocks have them for each state. */
  protected readonly footer = computed(() => {
    const line = this.source()?.line;
    if (!line || line.state === 'rejected' || line.state === 'retired') return 'close';
    if (line.state === 'proposed') return 'review';
    if (line.attention) return 'repair';
    return needsAdapter(line) ? 'adapter' : 'approved';
  });

  /** Whether the source has an adapter to record a fixture with and to test. */
  protected readonly hasAdapter = computed(() => {
    const line = this.source()?.line;
    return !!line && (!!line.adapter || hasBuiltIn(line.type));
  });

  protected readonly canGenerate = computed(() => {
    const line = this.source()?.line;
    return !!line && !hasBuiltIn(line.type);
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

  protected changed(source: SourceDetailsDto): void {
    this.source.set(source);
  }

  protected opened(action: NonNullable<ReturnType<typeof this.action>>, open: boolean): void {
    if (open) this.action.set(action);
    else if (this.action() === action) this.action.set(null);
  }

  protected async record(): Promise<void> {
    const s = this.source();
    if (!s) return;
    this.recording.set(true);
    try {
      const fixture = await this.api.recordFixture(s.line.id);
      this.toasts.show(
        `Recorded ${plural(fixture.items, 'item', 'items')} from ${address(fixture.url)}. Test the adapter against them next.`,
        'info',
      );
      void this.load(s.line.id);
    } catch (problem) {
      this.toasts.show(`Couldn’t record a fixture. ${reason(problem)}`, 'danger', { label: 'Try again', run: () => void this.record() });
    } finally {
      this.recording.set(false);
    }
  }

  /** Run now, or Clear and retry, which first says the source no longer needs attention (L2-054). */
  protected async run(clear: boolean): Promise<void> {
    const s = this.source();
    if (!s) return;
    this.queuing.set(true);
    try {
      await this.jobs.runSource(s.line.id, clear);
      this.toasts.show(`Queued ${s.line.name}. It starts when a slot is free.`, 'info');
      void this.load(s.line.id);
    } catch (problem) {
      this.toasts.show(`Couldn’t queue it. ${reason(problem)}`, 'danger');
    } finally {
      this.queuing.set(false);
    }
  }

  protected async test(): Promise<void> {
    const s = this.source();
    if (!s) return;
    this.testing.set(true);
    try {
      const test = await this.api.testAdapter(s.line.id);
      if (test.passed) this.toasts.show(`The adapter test passed. It found all ${test.expected} expected items.`);
      else this.toasts.show(`The adapter test failed. It found ${test.found} items, and ${test.expected} were expected.`, 'danger');
      void this.load(s.line.id);
    } catch (problem) {
      this.toasts.show(`Couldn’t test the adapter. ${reason(problem)}`, 'danger', { label: 'Try again', run: () => void this.test() });
    } finally {
      this.testing.set(false);
    }
  }

  protected reload(): void {
    const s = this.source();
    if (s) void this.load(s.line.id);
  }
}

/** What Fonti said when it refused, or that it didn't answer. */
function reason(problem: unknown): string {
  return problem instanceof ActionRefused && problem.reason ? problem.reason : 'Fonti didn’t answer. Try again.';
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
