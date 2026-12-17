import { Component, input } from '@angular/core';

@Component({
  selector: 'fn-description-list',
  template: `<dl [class]="columns() === 1 ? 'dl' : 'facts'" [class.facts--3]="columns() === 3">
    @for (item of items(); track $index) {
      @if (columns() === 1) {
        <dt>{{ item.label }}</dt>
        <dd>{{ item.value }}</dd>
      } @else {
        <div>
          <dt>{{ item.label }}</dt>
          <dd>{{ item.value }}</dd>
        </div>
      }
    }
  </dl>`,
})
export class DescriptionList {
  readonly columns = input<1 | 2 | 3>(1);
  readonly items = input.required<readonly { label: string; value: string | number }[]>();
}
