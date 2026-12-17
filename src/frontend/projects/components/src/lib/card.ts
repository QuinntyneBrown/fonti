import { Component, input, booleanAttribute } from '@angular/core';

@Component({
  selector: 'fn-card',
  host: { class: 'card', '[class.card--flush]': 'flush()', '[class.card--selected]': 'selected()' },
  styles: ':host{display:block}.card__footer:empty{display:none}',
  template: `@if (heading()) {
      <header class="card__header">
        <h2 class="card__title">{{ heading() }}</h2>
      </header>
    }
    <ng-content />
    <footer class="card__footer"><ng-content select="[footer]" /></footer>`,
})
export class Card {
  readonly heading = input('');
  readonly selected = input(false, { transform: booleanAttribute });
  readonly flush = input(false, { transform: booleanAttribute });
}
