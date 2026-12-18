import { ChangeDetectionStrategy, Component, Injectable, inject, signal } from '@angular/core';

/** How long the region stays empty before a new message, so that a message said twice is read twice. */
const PAUSE_MS = 100;

/**
 * Says a change that happened by itself, such as a job ending, to screen reader users without
 * moving focus or showing anything (L2-059). The shell holds the one `fn-announcer` that reads it.
 */
@Injectable({ providedIn: 'root' })
export class Announcer {
  readonly message = signal('');

  say(message: string): void {
    this.message.set('');
    setTimeout(() => this.message.set(message), PAUSE_MS);
  }
}

/** The polite live region, hidden from sight, that reads out what `Announcer` says. */
@Component({
  selector: 'fn-announcer',
  host: { class: 'sr-only', role: 'status', 'aria-live': 'polite', 'aria-atomic': 'true' },
  template: '{{ announcer.message() }}',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AnnouncerRegion {
  protected readonly announcer = inject(Announcer);
}
