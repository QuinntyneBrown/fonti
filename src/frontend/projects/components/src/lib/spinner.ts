import { Component, input, booleanAttribute } from '@angular/core';

@Component({
  selector: 'fn-spinner',
  template: `<span class="spinner" [class.spinner--lg]="large()" role="status"
    ><span class="sr-only">{{ label() }}</span></span
  >`,
})
export class Spinner {
  readonly label = input('Loading');
  readonly large = input(false, { transform: booleanAttribute });
}
