import { Component, input } from '@angular/core';
import { FontiMark } from '../fonti-mark/fonti-mark';
import { StatusFlag } from '../status-flag/status-flag';

@Component({
  selector: 'fn-fonti-logo',
  imports: [FontiMark, StatusFlag],
  templateUrl: './fonti-logo.html',
  styleUrl: './fonti-logo.scss',
})
export class FontiLogo {
  readonly large = input(true);
  /** The short label beside the lockup. Null leaves the lockup alone. */
  readonly flag = input<string | null>('Local');
  readonly layout = input<'horizontal' | 'stacked'>('horizontal');
  readonly mono = input(false);
}
