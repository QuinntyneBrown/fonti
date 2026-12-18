import { ChangeDetectionStrategy, Component, computed, effect, inject, model, output, signal, untracked } from '@angular/core';
import { ActionRefused, DueSourcesDto, JobsApi } from '@fonti/api';
import { Alert, ButtonDirective, Dialog, DueList, Skeleton, Toasts, ago, plural } from '@fonti/components';

/** The most due sources the dialog names; it counts the rest. */
const SHOWN = 3;

/** Queues every due source, after showing which, as the scheduler would run them (L2-054, L2-016). */
@Component({
  selector: 'fn-run-due',
  imports: [Alert, ButtonDirective, Dialog, DueList, Skeleton],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @let d = due();
    <fn-dialog [(open)]="open" size="sm" [heading]="heading()">
      @if (failed() !== undefined) {
        <fn-alert tone="danger">
          <p><b>Couldn’t queue them.</b> {{ failed() ?? 'Fonti didn’t answer. Nothing was queued.' }}</p>
        </fn-alert>
      }
      @if (unread()) {
        <fn-alert tone="danger">
          <p><b>Couldn’t see what is due.</b> Fonti didn’t answer. Close this and try again.</p>
        </fn-alert>
      } @else if (!d) {
        <p class="sr-only" role="status">Finding what is due…</p>
        <fn-skeleton shape="row" />
      } @else if (!d.due.length) {
        <p class="dialog__desc">Every scheduled source has run within its interval.</p>
        @if (note()) {
          <p class="text-muted">{{ note() }}</p>
        }
      } @else {
        <p>They join the queue. Up to 4 run at once, one per site.</p>
        <fn-due-list [items]="items()" />
        @if (note()) {
          <p class="text-muted">{{ note() }}</p>
        }
      }
      <ng-container ngProjectAs="[footer]">
        @if (d?.due?.length) {
          <button fnButton [disabled]="busy()" (click)="open.set(false)">Cancel</button>
          <button fnButton variant="primary" [busy]="busy()" (click)="queue()">
            {{ busy() ? 'Queuing…' : failed() !== undefined ? 'Try again' : 'Run ' + d!.due.length + ' now' }}
          </button>
        } @else {
          <button fnButton (click)="open.set(false)">Close</button>
        }
      </ng-container>
    </fn-dialog>
  `,
})
export class RunDue {
  private readonly api = inject(JobsApi);
  private readonly toasts = inject(Toasts);

  readonly open = model(false);
  /** The sources were queued. */
  readonly done = output<void>();

  protected readonly due = signal<DueSourcesDto | null>(null);
  protected readonly unread = signal(false);
  protected readonly busy = signal(false);
  protected readonly failed = signal<string | null | undefined>(undefined);

  protected readonly heading = computed(() => {
    const count = this.due()?.due.length;
    if (count === undefined) return 'Run all due sources now?';
    return count ? `Run ${plural(count, 'due source', 'due sources')} now?` : 'Nothing is due';
  });

  protected readonly items = computed(() =>
    (this.due()?.due ?? []).slice(0, SHOWN).map((source) => ({
      name: source.name,
      host: source.host,
      when: source.dueAt && ago(source.dueAt) !== 'Just now' ? `due ${ago(source.dueAt).toLowerCase()}` : 'due now',
    })),
  );

  /** "3 more are due. 7 sources that need attention are skipped." */
  protected readonly note = computed(() => {
    const due = this.due();
    if (!due) return '';
    const more = due.due.length - SHOWN;
    return [
      more > 0 ? `${more} more ${more === 1 ? 'is' : 'are'} due.` : '',
      due.skipped ? `${plural(due.skipped, 'source that needs attention is', 'sources that need attention are')} skipped.` : '',
    ]
      .filter(Boolean)
      .join(' ');
  });

  constructor() {
    effect(() => {
      if (this.open()) untracked(() => void this.load());
    });
  }

  private async load(): Promise<void> {
    this.due.set(null);
    this.unread.set(false);
    this.failed.set(undefined);
    try {
      this.due.set(await this.api.due());
    } catch {
      this.unread.set(true);
    }
  }

  protected async queue(): Promise<void> {
    this.busy.set(true);
    this.failed.set(undefined);
    try {
      const queued = await this.api.runDue();
      this.open.set(false);
      this.toasts.show(
        queued ? `Queued ${plural(queued, 'source', 'sources')}. They start when a slot is free.` : 'Nothing was due any more.',
        'info',
      );
      this.done.emit();
    } catch (problem) {
      this.failed.set(problem instanceof ActionRefused ? problem.reason : null);
    } finally {
      this.busy.set(false);
    }
  }
}
