import { Component, input } from '@angular/core';
import { FontiLogo } from '../fonti-logo/fonti-logo';

@Component({
  selector: 'fn-auth-page',
  imports: [FontiLogo],
  templateUrl: './auth-page.html',
  styleUrl: './auth-page.scss',
})
export class AuthPage {
  readonly address = input.required<string>();
  readonly heading = input.required<string>();
}
