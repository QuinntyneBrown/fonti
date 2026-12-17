import { Component, input } from '@angular/core';
import { StatusFlag } from '../status-flag/status-flag';

@Component({
  selector: 'fn-fonti-logo',
  imports: [StatusFlag],
  templateUrl: './fonti-logo.html',
  styleUrl: './fonti-logo.scss',
})
export class FontiLogo {
  readonly large = input(true);
  readonly flag = input('Local');
}
