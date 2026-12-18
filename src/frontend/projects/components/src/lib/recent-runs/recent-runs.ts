import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';

/** One run of a source in its drawer. */
export interface RecentRun {
  id: string;
  /** When it started, such as "Today, 10:41 a.m.". */
  when: string;
  href: string;
  /** Such as "12 written · 31 left out", "Nothing new" or the error. */
  detail: string;
  /** How long it took, such as "38 s". */
  took?: string;
  result: 'good' | 'check' | 'bad';
}

let nextId = 0;

/** A source's last runs, newest first, with a link to all of them (L2-055). */
@Component({
  selector: 'fn-recent-runs',
  imports: [Icon],
  templateUrl: './recent-runs.html',
})
export class RecentRuns {
  readonly heading = input('Recent runs');
  readonly runs = input.required<readonly RecentRun[]>();
  /** Where "All its runs" goes, or nothing to leave it out. */
  readonly allHref = input<string | null>(null);
  protected readonly headingId = `fn-recent-runs-${nextId++}`;
}
