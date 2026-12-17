import { Component, input } from '@angular/core';
import { StatusFlag } from '../status-flag/status-flag';

@Component({
  selector: 'fn-server-line',
  imports: [StatusFlag],
  templateUrl: './server-line.html',
  styleUrl: './server-line.scss',
})
export class ServerLine {
  readonly address = input.required<string>();
  readonly live = input(true);
  readonly version = input('');
}
