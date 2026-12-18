import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { ActionRefused, JobsApi, LiveUpdates, RunDetailsDto } from '@fonti/api';
import {
  Alert,
  BackLinkAdmin,
  ButtonDirective,
  ButtonLinkDirective,
  DescriptionList,
  EmptyState,
  EventPreview,
  EventTable,
  Icon,
  LeftOutList,
  LogLine,
  PageHeader,
  ProgressBar,
  RunLog,
  Skeleton,
  SourceStatus,
  Stat,
  StatRow,
  StatusFlag,
  Toasts,
  clockTime,
  count,
  dayAndTime,
  logTime,
  plural,
} from '@fonti/components';
import { CancelRun } from './cancel-run';
import { RESULTS, queuedMessage, took } from './words';
import { RunAnnouncements } from './run-announcements';

/**
 * One run: its record, stats, the first 20 events of its file, why items were left out, its details
 * and its log, with Download JSON. A running job can be cancelled; a failed one retried (L2-054).
 */
@Component({
  selector: 'fn-run-page',
  imports: [
    Alert,
    BackLinkAdmin,
    ButtonDirective,
    ButtonLinkDirective,
    CancelRun,
    DescriptionList,
    EmptyState,
    EventTable,
    Icon,
    LeftOutList,
    PageHeader,
    ProgressBar,
    RunLog,
    Skeleton,
    SourceStatus,
    StatRow,
    StatusFlag,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './run-page.html',
})
export class RunPage {
  private readonly api = inject(JobsApi);
  private readonly live = inject(LiveUpdates);
  private readonly runs = inject(RunAnnouncements);
  private readonly toasts = inject(Toasts);

  /** From /jobs/:id. */
  readonly id = input.required<string>();

  /** The run, null while it loads, or undefined when there is no such run. */
  protected readonly run = signal<RunDetailsDto | null | undefined>(null);
  protected readonly failed = signal(false);
  protected readonly cancelling = signal(false);
  protected readonly queuing = signal(false);
  private request = 0;

  protected readonly name = computed(() => {
    const line = this.run()?.line;
    return line ? (line.sourceName ?? line.sourceId ?? line.id) : '';
  });

  protected readonly result = computed(() => {
    const line = this.run()?.line;
    return line ? RESULTS[line.result] : null;
  });

  protected readonly subtitle = computed(() => {
    const line = this.run()?.line;
    if (!line) return '\u00a0';
    if (line.result === 'running' || line.result === 'queued') {
      return `${this.name()} · started ${clockTime(line.startedAt)}, ${took(line)} ago`;
    }
    const length = line.result === 'cancelled' ? `stopped after ${took(line)}` : took(line);
    return `${this.name()} · ${dayAndTime(line.startedAt)} · ${length}`;
  });

  protected readonly stats = computed<Stat[]>(() => {
    const run = this.run();
    if (!run) return [];
    const { count: written, leftOut } = run.line;
    return [
      { label: 'Events written', value: count(written), detail: run.truncated ? 'Stopped at the limit' : undefined },
      { label: 'Items read', value: count(written + leftOut), detail: plural(run.requests, 'request', 'requests') },
      { label: 'Left out', value: count(leftOut), detail: leftOut ? 'See why below' : undefined },
    ];
  });

  protected readonly events = computed<EventPreview[]>(() =>
    (this.run()?.events ?? []).map((event) => ({
      title: event.title ?? 'Untitled',
      start: event.start ? dayAndTime(event.start) : 'Not stated',
      end: event.end ? clockTime(event.end) : null,
      venue: event.venue,
      area: event.area,
      category: event.category,
      price: event.price,
    })),
  );

  protected readonly leftOut = computed(() => Object.entries(this.run()?.leftOutBy ?? {}).map(([reason, n]) => ({ reason, count: n })));

  protected readonly details = computed(() => {
    const run = this.run();
    if (!run) return [];
    const line = run.line;
    return [
      ...(line.sourceId ? [{ label: 'Source', value: this.name(), href: `/sources/${line.sourceId}` }] : []),
      ...(line.topic ? [{ label: 'Topic', value: line.topic, mono: true }] : []),
      { label: 'Run ID', value: line.id, mono: true },
      { label: 'Requests', value: String(run.requests) },
      ...(run.notes.length ? [{ label: 'Notes', value: run.notes.join(' ') }] : []),
    ];
  });

  protected readonly log = computed<LogLine[]>(() =>
    (this.run()?.log ?? []).map((line) => ({
      time: logTime(line.at),
      message: line.message,
      level: line.level === 'warning' ? 'warn' : line.level === 'error' || line.level === 'fatal' ? 'error' : 'info',
    })),
  );

  protected readonly elapsed = computed(() => {
    const line = this.run()?.line;
    return line ? took(line) : '';
  });

  protected readonly fileUrl = computed(() => this.api.fileUrl(this.id()));

  constructor() {
    effect(() => {
      const id = this.id();
      this.live.jobs();
      untracked(() => void this.load(id));
    });
  }

  protected tryAgain(): void {
    this.run.set(null);
    this.failed.set(false);
    void this.load(this.id());
  }

  protected reload(): void {
    void this.load(this.id());
  }

  /** Run again, or Retry, which first clears the source's need for attention. */
  protected async queue(clear: boolean): Promise<void> {
    const sourceId = this.run()?.line.sourceId;
    if (!sourceId) return;
    this.queuing.set(true);
    try {
      await this.api.runSource(sourceId, clear);
      this.toasts.show(queuedMessage(this.name()), 'info');
    } catch (problem) {
      const reason = problem instanceof ActionRefused ? problem.reason : null;
      this.toasts.show(`Couldn’t queue it. ${reason ?? 'Fonti didn’t answer.'}`, 'danger');
    } finally {
      this.queuing.set(false);
    }
  }

  private async load(id: string): Promise<void> {
    const request = ++this.request;
    try {
      const run = await this.api.run(id);
      if (request !== this.request) return;
      if (run) this.runs.saw([run.line]);
      this.run.set(run ?? undefined);
      this.failed.set(false);
    } catch {
      if (request === this.request) this.failed.set(true);
    }
  }

  protected readonly plural = plural;
}
