import { Component, input, booleanAttribute } from '@angular/core';

@Component({
  selector: 'fn-section-card',
  templateUrl: './section-card.html',
  styleUrl: './section-card.scss',
})
export class SectionCard {
  readonly heading = input.required<string>();
  readonly description = input('');
  readonly quiet = input(false, { transform: booleanAttribute });
}
