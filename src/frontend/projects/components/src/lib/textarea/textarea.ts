import { Component, input, model, booleanAttribute } from '@angular/core';
import { FormField } from '../form-field/form-field';
import { TextareaDirective } from './textarea.directive';

@Component({
  selector: 'fn-textarea',
  imports: [FormField, TextareaDirective],
  templateUrl: './textarea.html',
  styleUrl: './textarea.scss',
})
export class Textarea {
  readonly label = input.required<string>();
  readonly controlId = input.required<string>();
  readonly help = input('');
  readonly error = input('');
  readonly value = model('');
  readonly disabled = input(false, { transform: booleanAttribute });
  readonly required = input(false, { transform: booleanAttribute });
  readonly rows = input(4);
  readonly readOnly = input(false, { transform: booleanAttribute });
}
