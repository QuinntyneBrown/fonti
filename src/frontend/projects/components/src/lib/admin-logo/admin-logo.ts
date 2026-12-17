import { Component, input } from '@angular/core';
import { FontiLogo } from '../fonti-logo/fonti-logo';

@Component({
  selector: 'fn-admin-logo',
  imports: [FontiLogo],
  templateUrl: './admin-logo.html',
  styleUrl: './admin-logo.scss',
})
export class AdminLogo {
  readonly large = input(true);
}
