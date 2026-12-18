import { ChangeDetectionStrategy, Component, effect, inject, input, model, output, signal, untracked } from '@angular/core';
import { ActionRefused, SourceDetailsDto, SourcesApi } from '@fonti/api';
import { Alert, ButtonDirective, Dialog, Toasts, plural } from '@fonti/components';

/** Stops an approved source for good, and keeps its history (L2-009). */
@Component({
  selector: 'fn-retire-source',
  imports: [Alert, ButtonDirective, Dialog],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './retire-source.html',
})
export class RetireSource {
  private readonly api = inject(SourcesApi);
  private readonly toasts = inject(Toasts);

  readonly source = input.required<SourceDetailsDto>();
  readonly open = model(false);
  /** The source, retired. */
  readonly done = output<SourceDetailsDto>();

  protected readonly busy = signal(false);
  /** Why it didn't retire: what Fonti said, or null if it didn't answer. */
  protected readonly failed = signal<string | null | undefined>(undefined);
  protected readonly plural = plural;

  constructor() {
    effect(() => {
      if (this.open()) untracked(() => this.failed.set(undefined));
    });
  }

  protected async retire(): Promise<void> {
    this.busy.set(true);
    this.failed.set(undefined);
    try {
      const retired = await this.api.retire(this.source().line.id);
      this.open.set(false);
      this.toasts.show(`Retired ${retired.line.name}. Its history stays.`, 'info');
      this.done.emit(retired);
    } catch (problem) {
      this.failed.set(problem instanceof ActionRefused ? problem.reason : null);
    } finally {
      this.busy.set(false);
    }
  }
}
