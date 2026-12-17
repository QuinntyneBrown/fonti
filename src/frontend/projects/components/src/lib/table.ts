import { Component, input } from '@angular/core';

@Component({
  selector: 'fn-table',
  template: `<div class="table-wrap" role="region" tabindex="0" [attr.aria-label]="caption()">
    <table class="table">
      <caption class="sr-only">
        {{
          caption()
        }}
      </caption>
      <ng-content />
    </table>
  </div>`,
})
export class Table {
  readonly caption = input.required<string>();
}
