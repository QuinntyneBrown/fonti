import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** The title at the top of every screen. */
@Component({
  selector: 'fn-page-header',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <header class="page-header">
      <h1>{{ heading() }}</h1>
      <ng-content />
    </header>
  `,
})
export class PageHeader {
  readonly heading = input.required<string>();
}
