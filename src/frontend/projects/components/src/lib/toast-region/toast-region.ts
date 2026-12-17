import { Component, input, booleanAttribute } from '@angular/core';

@Component({
  selector: 'fn-toast-region',
  host: {
    class: 'toast-region',
    role: 'status',
    'aria-live': 'polite',
    '[class.toast-region--top]': 'top()',
  },
  templateUrl: './toast-region.html',
  styleUrl: './toast-region.scss',
})
export class ToastRegion {
  readonly top = input(false, { transform: booleanAttribute });
}
