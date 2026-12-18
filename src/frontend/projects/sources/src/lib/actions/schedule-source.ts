import { ChangeDetectionStrategy, Component, effect, inject, input, model, output, signal, untracked } from '@angular/core';
import { ActionRefused, SourceDetailsDto, SourcesApi } from '@fonti/api';
import { Alert, ButtonDirective, Dialog, IntervalField, IntervalUnit, Toasts, every } from '@fonti/components';

const MINUTES: Record<IntervalUnit, number> = { minutes: 1, hours: 60, days: 1440 };

/** The shortest schedule, to stay polite to a site (L2-018). */
const SHORTEST_MINUTES = 15;

/** Sets how often an approved source runs (L2-018). */
@Component({
  selector: 'fn-schedule-source',
  imports: [Alert, ButtonDirective, Dialog, IntervalField],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './schedule-source.html',
})
export class ScheduleSource {
  private readonly api = inject(SourcesApi);
  private readonly toasts = inject(Toasts);

  readonly source = input.required<SourceDetailsDto>();
  readonly open = model(false);
  /** The source, with its new schedule. */
  readonly done = output<SourceDetailsDto>();

  protected readonly count = signal('1');
  protected readonly unit = signal<IntervalUnit>('days');
  protected readonly invalid = signal('');
  protected readonly busy = signal(false);
  /** Why it didn't save: what Fonti said, or null if it didn't answer. */
  protected readonly failed = signal<string | null | undefined>(undefined);

  constructor() {
    effect(() => {
      if (this.open()) untracked(() => this.reset());
    });
  }

  protected async save(): Promise<void> {
    const count = Number(this.count());
    if (!Number.isInteger(count) || count < 1) {
      this.invalid.set('Give a whole number, such as 6.');
      return;
    }
    if (count * MINUTES[this.unit()] < SHORTEST_MINUTES) {
      this.invalid.set('Choose 15 minutes or more, to stay polite to the site.');
      return;
    }
    this.invalid.set('');
    this.busy.set(true);
    this.failed.set(undefined);
    try {
      const scheduled = await this.api.schedule(this.source().line.id, `${count}${this.unit()[0]}`);
      this.open.set(false);
      const minutes = scheduled.line.everyMinutes;
      this.toasts.show(`Saved. ${scheduled.line.name} runs ${minutes ? every(minutes).toLowerCase() : 'when you run it'}.`);
      this.done.emit(scheduled);
    } catch (problem) {
      this.failed.set(problem instanceof ActionRefused ? problem.reason : null);
    } finally {
      this.busy.set(false);
    }
  }

  private reset(): void {
    const minutes = this.source().line.everyMinutes ?? MINUTES.days;
    const unit: IntervalUnit = minutes % MINUTES.days === 0 ? 'days' : minutes % MINUTES.hours === 0 ? 'hours' : 'minutes';
    this.unit.set(unit);
    this.count.set(String(minutes / MINUTES[unit]));
    this.invalid.set('');
    this.failed.set(undefined);
  }
}
