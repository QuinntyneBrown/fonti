import { Component, booleanAttribute, input } from '@angular/core';
import { Icon } from '../icon/icon';

@Component({
  selector: 'fn-page-header',
  imports: [Icon],
  templateUrl: './page-header.html',
  styleUrl: './page-header.scss',
})
export class PageHeader {
  readonly heading = input.required<string>();
  readonly subtitle = input('');
  /** Puts a lock before the subtitle, for a screen only the owner sees. */
  readonly locked = input(false, { transform: booleanAttribute });
}
