import { ChangeDetectionStrategy, Component, effect, inject, input, model, output, signal, untracked } from '@angular/core';
import { ActionRefused, JobsApi } from '@fonti/api';
import { Alert, ButtonDirective, Dialog } from '@fonti/components';

/** Stops a running job after its current request, once the owner confirms (L2-054, L2-034). */
@Component({
  selector: 'fn-cancel-run',
  imports: [Alert, ButtonDirective, Dialog],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fn-dialog [(open)]="open" size="sm" heading="Cancel this run?">
      @if (failed() !== undefined) {
        <fn-alert tone="danger">
          <p><b>Couldn’t cancel it.</b> {{ failed() ?? 'Fonti didn’t answer. Try again.' }}</p>
        </fn-alert>
      }
      <p class="dialog__desc">
        {{ name() }} stops after its current request. No file is written and its cursor stays where the last good run
        left it.
      </p>
      @if (busy()) {
        <p class="inline-status" role="status">Finishing the current request…</p>
      }
      <button footer fnButton [disabled]="busy()" (click)="open.set(false)">Keep running</button>
      <button footer fnButton variant="danger" [busy]="busy()" (click)="cancel()">
        {{ busy() ? 'Cancelling…' : failed() !== undefined ? 'Try again' : 'Cancel run' }}
      </button>
    </fn-dialog>
  `,
})
export class CancelRun {
  private readonly api = inject(JobsApi);

  readonly runId = input.required<string>();
  /** The source's name. */
  readonly name = input.required<string>();
  readonly open = model(false);
  /** The run was asked to stop. */
  readonly done = output<void>();

  protected readonly busy = signal(false);
  /** Why it didn't cancel: what Fonti said, or null if it didn't answer. */
  protected readonly failed = signal<string | null | undefined>(undefined);

  constructor() {
    effect(() => {
      if (this.open()) untracked(() => this.failed.set(undefined));
    });
  }

  protected async cancel(): Promise<void> {
    this.busy.set(true);
    this.failed.set(undefined);
    try {
      await this.api.cancel(this.runId());
      this.open.set(false);
      this.done.emit();
    } catch (problem) {
      this.failed.set(problem instanceof ActionRefused ? problem.reason : null);
    } finally {
      this.busy.set(false);
    }
  }
}
