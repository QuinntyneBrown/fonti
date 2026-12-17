import { Component, input, booleanAttribute } from '@angular/core';

@Component({
  selector: 'fn-toast-region',
  host: {
    class: 'toast-region',
    role: 'status',
    'aria-live': 'polite',
    '[class.toast-region--top]': 'top()',
  },
  template: `<ng-content />`,
})
export class ToastRegion {
  readonly top = input(false, { transform: booleanAttribute });
}
