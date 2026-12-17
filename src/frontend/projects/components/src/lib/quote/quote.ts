import { Component, input } from '@angular/core';

@Component({ selector: 'fn-quote', templateUrl: './quote.html', styleUrl: './quote.scss' })
export class Quote {
  readonly text = input.required<string>();
}
