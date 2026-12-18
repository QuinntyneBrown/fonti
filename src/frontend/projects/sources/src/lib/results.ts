import { Injectable, signal } from '@angular/core';

/** The sources the Sources screen shows, in order, so the drawer can move through them (L2-076). */
@Injectable({ providedIn: 'root' })
export class SourceResults {
  readonly ids = signal<readonly string[]>([]);
  /** The screen's address query, kept on the drawer's links so that closing it returns to the same list. */
  readonly query = signal('');
}
