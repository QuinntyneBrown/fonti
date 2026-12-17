import { Component, input } from '@angular/core';

@Component({
  selector: 'fn-status-flag',
  host: { class: 'adm-flag', '[class]': "'adm-'+tone()" },
  templateUrl: './status-flag.html',
  styleUrl: './status-flag.scss',
})
export class StatusFlag {
  readonly tone = input<'ink' | 'success' | 'danger' | 'warning' | 'white' | 'muted' | 'accent'>(
    'muted',
  );
}
