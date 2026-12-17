import { Component, input } from '@angular/core';
import { FontiLogo } from './fonti-logo';

@Component({
  selector: 'fn-admin-logo',
  imports: [FontiLogo],
  template: `<fn-fonti-logo flag="Admin" [large]="large()" />`,
})
export class AdminLogo {
  readonly large = input(true);
}
