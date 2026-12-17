import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';

@Component({
  selector: 'fn-error-page',
  imports: [Icon],
  templateUrl: './error-page.html',
  styleUrl: './error-page.scss',
})
export class ErrorPage {
  readonly heading = input.required<string>();
}
