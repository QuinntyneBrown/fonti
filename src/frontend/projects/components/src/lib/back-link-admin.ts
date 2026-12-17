import { Component } from '@angular/core';
import { Icon } from './icon';
@Component({
  selector: 'a[fnBackLinkAdmin]',
  imports: [Icon],
  host: { class: 'adm-back' },
  template: '<fn-icon name="chevron-left" size="sm"/><ng-content/>',
})
export class BackLinkAdmin {}
