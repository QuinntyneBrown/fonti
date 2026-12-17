import { Component, input, signal } from '@angular/core';

@Component({
  selector: 'fn-tooltip',
  host: {
    class: 'has-tooltip',
    '(keydown.escape)': 'dismissed.set(true)',
    '(focusin)': 'dismissed.set(false)',
    '(mouseenter)': 'dismissed.set(false)',
  },
  template: `<ng-content /><span
      role="tooltip"
      class="tooltip"
      [id]="tipId()"
      [hidden]="dismissed()"
      >{{ text() }}</span
    >`,
})
export class Tooltip {
  readonly tipId = input.required<string>();
  readonly text = input.required<string>();
  protected readonly dismissed = signal(false);
}
