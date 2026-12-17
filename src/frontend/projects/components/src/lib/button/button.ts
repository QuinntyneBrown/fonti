import { Component, input, output } from '@angular/core';
import { ButtonDirective, ButtonInputs } from './button.directive';

@Component({
  selector: 'fn-button',
  imports: [ButtonDirective],
  templateUrl: './button.html',
  styleUrl: './button.scss',
})
export class Button extends ButtonInputs {
  readonly pressed = output<void>();
  readonly label = input('');
}
