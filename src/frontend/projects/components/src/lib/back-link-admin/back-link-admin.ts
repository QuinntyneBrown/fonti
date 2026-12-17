import { Component, input } from '@angular/core';
import { BackLinkAdminDirective } from './back-link-admin.directive';
import { Icon } from '../icon/icon';

@Component({
  selector: 'fn-back-link-admin',
  imports: [BackLinkAdminDirective, Icon],
  templateUrl: './back-link-admin.html',
  styleUrl: './back-link-admin.scss',
})
export class BackLinkAdmin {
  readonly href = input.required<string>();
}
