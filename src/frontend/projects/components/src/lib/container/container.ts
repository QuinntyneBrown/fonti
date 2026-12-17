import { Component, input, booleanAttribute } from '@angular/core';

@Component({
  selector: 'fn-container',
  host: { class: 'container', '[class.container--narrow]': 'narrow()' },

  templateUrl: './container.html',
  styleUrl: './container.scss',
})
export class Container {
  readonly narrow = input(false, { transform: booleanAttribute });
}
