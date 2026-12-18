import { Component, input } from '@angular/core';

/** A source that is due, with its site and when it fell due. */
export interface DueItem {
  name: string;
  host: string;
  /** Such as "due 1 h ago" or "due now". */
  when: string;
}

/** The sources "Run all due" queues, with their sites, as the run-due dialog lists them. */
@Component({
  selector: 'fn-due-list',
  template: `<ul class="src-due">
    @for (item of items(); track $index) {
      <li>
        <b>{{ item.name }}</b>
        <span><span class="mono">{{ item.host }}</span> · {{ item.when }}</span>
      </li>
    }
  </ul>`,
})
export class DueList {
  readonly items = input.required<readonly DueItem[]>();
}
