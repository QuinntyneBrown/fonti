import { Component, input } from '@angular/core';

@Component({
  selector: 'fn-source-status',
  host: { class: 'src-status', '[class]': "'src-status--'+tone()" },
  templateUrl: './source-status.html',
  styleUrl: './source-status.scss',
})
export class SourceStatus {
  readonly tone = input<'good' | 'quiet' | 'bad'>('quiet');
}
