import { Component, input, booleanAttribute } from '@angular/core';

@Component({
  selector: 'fn-container',
  host: { class: 'container', '[class.container--narrow]': 'narrow()' },
  styles: ':host{display:block}',
  template: `<ng-content />`,
})
export class Container {
  readonly narrow = input(false, { transform: booleanAttribute });
}
