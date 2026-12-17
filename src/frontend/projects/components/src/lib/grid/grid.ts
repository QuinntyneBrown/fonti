import { Component, input, booleanAttribute } from '@angular/core';

@Component({
  selector: 'fn-grid',
  host: { class: 'grid', '[class.grid--auto]': 'auto()' },
  templateUrl: './grid.html',
  styleUrl: './grid.scss',
})
export class Grid {
  readonly auto = input(false, { transform: booleanAttribute });
}
