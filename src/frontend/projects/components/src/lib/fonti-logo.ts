import { Component, input } from '@angular/core';
import { StatusFlag } from './status-flag';

@Component({
  selector: 'fn-fonti-logo',
  imports: [StatusFlag],
  template: `<span class="adm-logo"
    ><span class="wordmark" [class.wordmark--lg]="large()" role="img" aria-label="Fonti"
      ><span aria-hidden="true">fonti</span
      ><svg aria-hidden="true" viewBox="0 0 100 100">
        <path
          class="fonti-drop"
          d="M50 10C66 32 80 47 80 64a30 30 0 0 1-60 0c0-17 14-32 30-54z"
        /></svg></span
    ><fn-status-flag tone="ink">{{ flag() }}</fn-status-flag></span
  >`,
})
export class FontiLogo {
  readonly large = input(true);
  readonly flag = input('Local');
}
