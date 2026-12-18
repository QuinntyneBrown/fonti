import { ChangeDetectionStrategy, Component, effect, inject, input, model, output, signal, untracked } from '@angular/core';
import { SourceLineDto, SourcesApi } from '@fonti/api';
import { Alert, ButtonDirective, Dialog, FormField, TextFieldDirective } from '@fonti/components';
import { refusal } from '../words';

/** A local date such as "2026-12-25", some days from now. */
function daysFromNow(days: number): string {
  const date = new Date();
  date.setDate(date.getDate() + days);
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
}

/** Hides a source from the Troubleshoot list until a date the owner chooses (L2-072, L2-035). */
@Component({
  selector: 'fn-snooze-source',
  imports: [Alert, ButtonDirective, Dialog, FormField, TextFieldDirective],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fn-dialog [(open)]="open" size="sm" [heading]="'Snooze ' + source().name">
      @if (failed()) {
        <fn-alert tone="danger">
          <p><b>Couldn’t snooze it.</b> {{ failed() }}</p>
        </fn-alert>
      }
      <p class="dialog__desc">It leaves the Troubleshoot list until that day, then comes back if it still needs you.</p>
      <form id="fn-snooze-form" (submit)="$event.preventDefault(); snooze()">
        <fn-form-field controlId="fn-snooze-until" label="Until" [error]="invalid()">
          <input fnTextField type="date" [min]="tomorrow" [value]="until()" (input)="until.set($any($event.target).value)" />
        </fn-form-field>
      </form>
      <button footer fnButton [disabled]="busy()" (click)="open.set(false)">Cancel</button>
      <button footer fnButton variant="primary" type="submit" form="fn-snooze-form" [busy]="busy()">
        {{ busy() ? 'Snoozing…' : 'Snooze' }}
      </button>
    </fn-dialog>
  `,
})
export class SnoozeSource {
  private readonly api = inject(SourcesApi);

  readonly source = input.required<SourceLineDto>();
  readonly open = model(false);
  /** The day it is snoozed until, such as "2026-12-25". */
  readonly done = output<string>();

  protected readonly tomorrow = daysFromNow(1);
  protected readonly until = signal(daysFromNow(7));
  protected readonly invalid = signal('');
  protected readonly busy = signal(false);
  protected readonly failed = signal('');

  constructor() {
    effect(() => {
      if (this.open())
        untracked(() => {
          this.until.set(daysFromNow(7));
          this.invalid.set('');
          this.failed.set('');
        });
    });
  }

  protected async snooze(): Promise<void> {
    const until = this.until();
    if (!until || until < this.tomorrow) {
      this.invalid.set('Choose a day after today.');
      return;
    }
    this.invalid.set('');
    this.failed.set('');
    this.busy.set(true);
    try {
      const result = await this.api.bulk({ ids: [this.source().id] }, 'snooze', until);
      if (result.failed.length) {
        this.failed.set(result.failed[0].reason);
        return;
      }
      this.open.set(false);
      this.done.emit(until);
    } catch (problem) {
      this.failed.set(refusal(problem));
    } finally {
      this.busy.set(false);
    }
  }
}
