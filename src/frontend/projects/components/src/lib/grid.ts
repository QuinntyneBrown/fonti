import { Component, input, booleanAttribute } from '@angular/core';

@Component({
  selector: 'fn-grid',
  host: { class: 'grid', '[class.grid--auto]': 'auto()' },
  template: `<ng-content />`,
})
export class Grid {
  readonly auto = input(false, { transform: booleanAttribute });
}
