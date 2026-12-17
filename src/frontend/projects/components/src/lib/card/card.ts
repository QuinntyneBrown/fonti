import { Component, input, booleanAttribute } from '@angular/core';

@Component({
  selector: 'fn-card',
  host: { class: 'card', '[class.card--flush]': 'flush()', '[class.card--selected]': 'selected()' },

  templateUrl: './card.html',
  styleUrl: './card.scss',
})
export class Card {
  readonly heading = input('');
  readonly selected = input(false, { transform: booleanAttribute });
  readonly flush = input(false, { transform: booleanAttribute });
}
