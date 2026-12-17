import { Component, input } from '@angular/core';

@Component({
  selector: 'fn-divider',
  template: `@if (label()) {
      <div class="or">{{ label() }}</div>
    } @else {
      <hr class="divider" />
    }`,
})
export class Divider {
  readonly label = input('');
}
