import { Component, input } from '@angular/core';

export interface ListItem {
  title: string;
  detail?: string;
  meta?: string;
  href?: string;
}
@Component({
  selector: 'fn-list',
  template: `<ul class="list">
    @for (item of items(); track $index) {
      <li class="list__item">
        <div class="list__body">
          @if (item.href) {
            <a class="list__title" [href]="item.href">{{ item.title }}</a>
          } @else {
            <span class="list__title">{{ item.title }}</span>
          }
          @if (item.detail) {
            <p>{{ item.detail }}</p>
          }
        </div>
        @if (item.meta) {
          <span class="list__meta">{{ item.meta }}</span>
        }
      </li>
    }
    <ng-content />
  </ul>`,
})
export class List {
  readonly items = input<readonly ListItem[]>([]);
}
