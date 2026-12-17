import { Component, input } from '@angular/core';
import { Icon } from './icon';

@Component({
  selector: 'fn-error-page',
  imports: [Icon],
  template: `<section class="page-error">
    <span class="page-error__icon"><fn-icon name="alert" /></span>
    <h1 class="page-error__title">{{ heading() }}</h1>
    <ng-content />
  </section>`,
})
export class ErrorPage {
  readonly heading = input.required<string>();
}
