import { Component, input } from '@angular/core';
import { StatusFlag } from './status-flag';

@Component({
  selector: 'fn-server-line',
  imports: [StatusFlag],
  template: `<p class="server-line">
    <span>Running on this computer</span><code>{{ address() }}</code
    ><span role="status">
      @if (version()) {
        Fonti {{ version() }} ·
      }
      <fn-status-flag [tone]="live() ? 'success' : 'muted'">
        @if (live()) {
          <span class="dot--live" aria-hidden="true"></span>Live
        } @else {
          Reconnecting
        }
      </fn-status-flag></span
    >
  </p>`,
})
export class ServerLine {
  readonly address = input.required<string>();
  readonly live = input(true);
  readonly version = input('');
}
