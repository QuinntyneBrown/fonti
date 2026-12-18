import { ChangeDetectionStrategy, Component, computed, effect, inject, signal, untracked } from '@angular/core';
import { SourceDetailsDto, SourceLineDto, SourceRunDto, SourcesApi } from '@fonti/api';
import {
  Alert,
  ButtonDirective,
  ButtonLinkDirective,
  EmptyState,
  FormField,
  Icon,
  PageHeader,
  RecentRun,
  RecentRuns,
  Skeleton,
  TextFieldDirective,
  Toasts,
  count,
  dateTime,
  longDate,
  plural,
} from '@fonti/components';
import { GenerateAdapter } from './actions/generate-adapter';
import { RetireSource } from './actions/retire-source';
import { SnoozeSource } from './actions/snooze-source';
import { address, failingFor, hasBuiltIn, reason, recentRun, refusal } from './words';

/** One row of "What changed": the last good run beside the latest. */
interface Change {
  label: string;
  before: string;
  after: string;
}

/** The sources to troubleshoot, one at a time, with what changed since each last worked (L2-072). */
@Component({
  selector: 'fn-troubleshoot-page',
  imports: [
    Alert,
    ButtonDirective,
    ButtonLinkDirective,
    EmptyState,
    FormField,
    GenerateAdapter,
    Icon,
    PageHeader,
    RecentRuns,
    RetireSource,
    Skeleton,
    SnoozeSource,
    TextFieldDirective,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './troubleshoot-page.html',
  styleUrl: './troubleshoot-page.scss',
})
export class TroubleshootPage {
  private readonly api = inject(SourcesApi);
  private readonly toasts = inject(Toasts);

  /** The queue, null while it loads. */
  protected readonly queue = signal<SourceLineDto[] | null>(null);
  protected readonly failed = signal(false);
  protected readonly currentId = signal<string | null>(null);
  /** The source shown, once it has loaded. */
  protected readonly details = signal<SourceDetailsDto | null>(null);
  protected readonly detailsFailed = signal(false);
  protected readonly action = signal<'snooze' | 'retire' | 'generate' | null>(null);
  protected readonly running = signal(false);
  protected readonly fixing = signal(false);
  protected readonly note = signal('');
  protected readonly noteError = signal('');
  protected readonly logging = signal(false);
  private request = 0;

  protected readonly index = computed(() => (this.queue() ?? []).findIndex((line) => line.id === this.currentId()));
  protected readonly current = computed(() => this.queue()?.[this.index()] ?? null);

  protected readonly subtitle = computed(() => {
    const queue = this.queue();
    if (!queue?.length) return 'Sources that need attention, and those you flagged';
    return `${plural(queue.length, 'source', 'sources')} · failing longest first, then flagged`;
  });

  protected readonly runs = computed<RecentRun[]>(() => (this.details()?.recentRuns ?? []).slice(0, 10).map(recentRun));

  /** The last good run: the one Fonti kept, or the latest if it worked. */
  protected readonly lastGood = computed<SourceRunDto | null>(() => {
    const d = this.details();
    if (!d) return null;
    const latest = d.recentRuns[0];
    return d.lastGood ?? (latest && worked(latest) ? latest : null);
  });

  /** What changed between the last good run and the latest, or why there is nothing to compare. */
  protected readonly changes = computed<Change[] | string>(() => {
    const latest = this.details()?.recentRuns[0];
    const good = this.lastGood();
    if (!latest) return 'It has not run yet.';
    if (!good) return 'None of its runs worked, so there is nothing to compare with.';
    if (good.id === latest.id) return 'Its latest run worked, so nothing has changed since.';
    return [
      { label: 'Events written', before: count(good.count), after: count(latest.count) },
      { label: 'Result', before: resultWord(good), after: resultWord(latest) },
      { label: 'Error', before: good.error ?? 'None', after: latest.error ?? 'None' },
    ];
  });

  protected readonly log = computed(() =>
    [...(this.details()?.troubleshootingLog ?? [])].sort((a, b) => b.at.localeCompare(a.at)),
  );

  protected readonly canGenerate = computed(() => {
    const line = this.current();
    return !!line && !hasBuiltIn(line.type);
  });

  protected readonly address = address;
  protected readonly dateTime = dateTime;
  protected readonly failingFor = failingFor;
  protected readonly plural = plural;

  constructor() {
    void this.load();
    effect(() => {
      const id = this.currentId();
      untracked(() => {
        this.note.set('');
        this.noteError.set('');
        if (id) void this.open(id);
      });
    });
  }

  /** Why it is here: its reason for needing attention, or the owner's flag. */
  protected why(line: SourceLineDto): string {
    return reason(line) ?? 'Flagged for troubleshooting';
  }

  protected async load(): Promise<void> {
    this.failed.set(false);
    this.queue.set(null);
    try {
      const queue = await this.api.troubleshoot();
      this.queue.set(queue);
      this.currentId.set(queue[0]?.id ?? null);
    } catch {
      this.failed.set(true);
    }
  }

  private async open(id: string): Promise<void> {
    const request = ++this.request;
    this.details.set(null);
    this.detailsFailed.set(false);
    try {
      const details = await this.api.get(id);
      if (request !== this.request) return;
      this.details.set(details);
      this.detailsFailed.set(!details);
    } catch {
      if (request === this.request) this.detailsFailed.set(true);
    }
  }

  protected reopen(): void {
    const id = this.currentId();
    if (id) void this.open(id);
  }

  protected move(by: number): void {
    const next = this.queue()?.[this.index() + by];
    if (next) this.currentId.set(next.id);
  }

  /** Takes the source off the list and shows the one after it, or the one before if it was last. */
  private leave(id: string): void {
    const queue = this.queue() ?? [];
    const at = queue.findIndex((line) => line.id === id);
    const rest = queue.filter((line) => line.id !== id);
    this.queue.set(rest);
    this.currentId.set(rest[Math.min(at, rest.length - 1)]?.id ?? null);
  }

  private next(): string {
    return (this.queue()?.length ?? 0) > 1 ? 'Showing the next one.' : 'Nothing is left to troubleshoot.';
  }

  protected async run(): Promise<void> {
    const line = this.current();
    if (!line) return;
    this.running.set(true);
    try {
      const result = await this.api.bulk({ ids: [line.id] }, 'run');
      if (result.failed.length) this.toasts.show(`Couldn’t queue it. ${result.failed[0].reason}`, 'danger');
      else this.toasts.show(`Queued ${line.name}. It starts when a slot is free.`, 'info');
    } catch (problem) {
      this.toasts.show(`Couldn’t queue it. ${refusal(problem)}`, 'danger');
    } finally {
      this.running.set(false);
    }
  }

  protected async fix(): Promise<void> {
    const line = this.current();
    if (!line) return;
    this.fixing.set(true);
    try {
      await this.api.markFixed(line.id);
      this.toasts.show(`Marked ${line.name} fixed. ${this.next()}`);
      this.leave(line.id);
    } catch (problem) {
      this.toasts.show(`Couldn’t mark it fixed. ${refusal(problem)}`, 'danger');
    } finally {
      this.fixing.set(false);
    }
  }

  protected snoozed(line: SourceLineDto, until: string): void {
    this.toasts.show(`Snoozed ${line.name} until ${longDate(until)}. ${this.next()}`, 'info');
    this.leave(line.id);
  }

  protected retired(line: SourceLineDto): void {
    this.leave(line.id);
  }

  protected opened(action: 'snooze' | 'retire' | 'generate', open: boolean): void {
    if (open) this.action.set(action);
    else if (this.action() === action) this.action.set(null);
  }

  /** Adds what the owner tried to the source's troubleshooting log. */
  protected async addNote(): Promise<void> {
    const line = this.current();
    const text = this.note().trim();
    if (!line) return;
    if (!text) {
      this.noteError.set('Write what you tried.');
      return;
    }
    this.noteError.set('');
    this.logging.set(true);
    try {
      const result = await this.api.bulk({ ids: [line.id] }, 'log', text);
      if (result.failed.length) {
        this.noteError.set(result.failed[0].reason);
        return;
      }
      this.note.set('');
      void this.open(line.id);
    } catch (problem) {
      this.noteError.set(`Couldn’t add it. ${refusal(problem)}`);
    } finally {
      this.logging.set(false);
    }
  }
}

function worked(run: SourceRunDto): boolean {
  return run.result === 'succeeded' || run.result === 'nothingNew';
}

function resultWord(run: SourceRunDto): string {
  switch (run.result) {
    case 'succeeded':
      return 'Worked';
    case 'nothingNew':
      return 'Worked, nothing new';
    case 'failed':
      return 'Failed';
    case 'cancelled':
      return 'Cancelled';
    case 'queued':
      return 'Queued';
    default:
      return 'Running';
  }
}
