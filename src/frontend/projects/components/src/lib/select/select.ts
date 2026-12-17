import { Component, input, model, booleanAttribute } from '@angular/core';
import { FormField } from '../form-field/form-field';
import { SelectDirective } from './select.directive';

@Component({
  selector: 'fn-select',
  imports: [FormField, SelectDirective],
  templateUrl: './select.html',
  styleUrl: './select.scss',
})
export class Select {
  readonly label = input.required<string>();
  readonly controlId = input.required<string>();
  readonly help = input('');
  readonly error = input('');
  readonly value = model('');
  readonly disabled = input(false, { transform: booleanAttribute });
  readonly required = input(false, { transform: booleanAttribute });
  readonly pill = input(false, { transform: booleanAttribute });
  readonly options =
    input.required<readonly { value: string; label: string; disabled?: boolean }[]>();
}
