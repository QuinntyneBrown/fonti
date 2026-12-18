import { Component, input, booleanAttribute } from '@angular/core';

@Component({
  selector: 'fn-spinner',
  templateUrl: './spinner.html',
  styleUrl: './spinner.scss',
})
export class Spinner {
  readonly label = input('Loading');
  readonly large = input(false, { transform: booleanAttribute });
  /** Beside text that already says what is happening, such as "Saving…": hidden from screen readers. */
  readonly decorative = input(false, { transform: booleanAttribute });
}
