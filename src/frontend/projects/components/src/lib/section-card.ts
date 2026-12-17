import { Component, input, booleanAttribute } from '@angular/core';

@Component({
  selector: 'fn-section-card',
  template: `<section class="sec">
    <h2>{{ heading() }}</h2>
    @if (description()) {
      <p>{{ description() }}</p>
    }
    <div class="box" [class.box--quiet]="quiet()"><ng-content /></div>
  </section>`,
})
export class SectionCard {
  readonly heading = input.required<string>();
  readonly description = input('');
  readonly quiet = input(false, { transform: booleanAttribute });
}
