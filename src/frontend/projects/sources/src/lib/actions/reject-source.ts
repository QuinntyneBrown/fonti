import { ChangeDetectionStrategy, Component, effect, inject, input, model, output, signal, untracked } from '@angular/core';
import { ActionRefused, SourceDetailsDto, SourcesApi } from '@fonti/api';
import { Alert, ButtonDirective, Dialog, Textarea, Toasts } from '@fonti/components';

/** Rejects a source for a reason, so that later campaigns don't propose it again (L2-009). */
@Component({
  selector: 'fn-reject-source',
  imports: [Alert, ButtonDirective, Dialog, Textarea],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './reject-source.html',
})
export class RejectSource {
  private readonly api = inject(SourcesApi);
  private readonly toasts = inject(Toasts);

  readonly source = input.required<SourceDetailsDto>();
  readonly open = model(false);
  /** The source, rejected. */
  readonly done = output<SourceDetailsDto>();

  protected readonly reason = signal('');
  protected readonly invalid = signal('');
  protected readonly busy = signal(false);
  /** Why it didn't reject: what Fonti said, or null if it didn't answer. */
  protected readonly failed = signal<string | null | undefined>(undefined);

  constructor() {
    effect(() => {
      if (this.open())
        untracked(() => {
          this.reason.set('');
          this.invalid.set('');
          this.failed.set(undefined);
        });
    });
  }

  protected async reject(): Promise<void> {
    if (!this.reason().trim()) {
      this.invalid.set('Write a reason. It stops later campaigns from proposing this source again.');
      return;
    }
    this.invalid.set('');
    this.busy.set(true);
    this.failed.set(undefined);
    try {
      const rejected = await this.api.reject(this.source().line.id, this.reason().trim());
      this.open.set(false);
      this.toasts.show(`Rejected ${rejected.line.name}. Later campaigns won’t propose it.`, 'info');
      this.done.emit(rejected);
    } catch (problem) {
      this.failed.set(problem instanceof ActionRefused ? problem.reason : null);
    } finally {
      this.busy.set(false);
    }
  }
}
