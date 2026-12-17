import { Component, input } from '@angular/core';

@Component({
  selector: 'fn-page-header',
  styles: '.src-actions:empty{display:none}',
  template: `<header class="page-head adm-heading src-heading">
    <div>
      <h1>{{ heading() }}</h1>
      @if (subtitle()) {
        <p class="text-muted">{{ subtitle() }}</p>
      }
    </div>
    <div class="src-actions"><ng-content /></div>
  </header>`,
})
export class PageHeader {
  readonly heading = input.required<string>();
  readonly subtitle = input('');
}
