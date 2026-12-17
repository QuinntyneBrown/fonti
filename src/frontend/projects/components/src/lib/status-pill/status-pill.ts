import { Component } from '@angular/core';
import { Icon } from '../icon/icon';

@Component({
  selector: 'fn-status-pill',
  imports: [Icon],
  host: { class: 'status-pill', role: 'status' },
  templateUrl: './status-pill.html',
  styleUrl: './status-pill.scss',
})
export class StatusPill {}
