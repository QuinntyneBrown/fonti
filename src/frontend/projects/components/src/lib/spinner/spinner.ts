import { Component, input, booleanAttribute } from '@angular/core';

@Component({
  selector: 'fn-spinner',
  templateUrl: './spinner.html',
  styleUrl: './spinner.scss',
})
export class Spinner {
  readonly label = input('Loading');
  readonly large = input(false, { transform: booleanAttribute });
}
