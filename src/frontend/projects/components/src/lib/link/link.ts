import { Component, input, booleanAttribute } from '@angular/core';
import { LinkDirective } from './link.directive';
import { Icon } from '../icon/icon';

@Component({
  selector: 'fn-link',
  imports: [LinkDirective, Icon],
  templateUrl: './link.html',
  styleUrl: './link.scss',
})
export class Link {
  readonly href = input.required<string>();
  readonly external = input(false, { transform: booleanAttribute });
}
