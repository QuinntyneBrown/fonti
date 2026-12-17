import { Component, input } from '@angular/core';

@Component({ selector: 'fn-chips', templateUrl: './chips.html', styleUrl: './chips.scss' })
export class Chips {
  readonly items = input.required<readonly string[]>();
}
