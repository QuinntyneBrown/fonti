import { Component, input } from '@angular/core';

@Component({
  selector: 'fn-badge',
  host: { class: 'badge', '[class]': "tone() ? 'badge--'+tone() : ''" },
  template: `<ng-content />`,
})
export class Badge {
  readonly tone = input<'count' | 'success' | 'warning' | 'danger' | 'info' | 'solid' | ''>('');
}
