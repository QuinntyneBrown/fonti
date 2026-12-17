import { Component, input } from '@angular/core';

/** The address Fonti listens on while the page is connected, or the state in words when it drops. */
@Component({
  selector: 'fn-connection-indicator',
  templateUrl: './connection-indicator.html',
  styleUrl: './connection-indicator.scss',
})
export class ConnectionIndicator {
  readonly address = input.required<string>();
  readonly live = input(true);
}
