import { Component, input } from '@angular/core';
import { ConnectionIndicator } from '../connection-indicator/connection-indicator';

@Component({
  selector: 'fn-server-line',
  imports: [ConnectionIndicator],
  templateUrl: './server-line.html',
  styleUrl: './server-line.scss',
})
export class ServerLine {
  readonly address = input.required<string>();
  readonly live = input(true);
  readonly version = input('');
}
