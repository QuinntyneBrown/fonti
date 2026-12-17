import { Component, input } from '@angular/core';

@Component({
  selector: 'fn-status-flag',
  host: { class: 'adm-flag', '[class]': "'adm-'+tone()" },
  template: `<ng-content />`,
})
export class StatusFlag {
  readonly tone = input<'ink' | 'success' | 'danger' | 'warning' | 'white' | 'muted' | 'accent'>(
    'muted',
  );
}
