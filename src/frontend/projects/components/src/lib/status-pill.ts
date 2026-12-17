import { Component } from '@angular/core';
import { Icon } from './icon';

@Component({
  selector: 'fn-status-pill',
  imports: [Icon],
  host: { class: 'status-pill', role: 'status' },
  template: `<fn-icon name="check-circle" /><ng-content />`,
})
export class StatusPill {}
