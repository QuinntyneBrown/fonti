import { Component, input, model, booleanAttribute } from '@angular/core';
import { FormField } from '../form-field/form-field';
import { TextFieldDirective } from './text-field.directive';

@Component({
  selector: 'fn-text-field',
  imports: [FormField, TextFieldDirective],
  templateUrl: './text-field.html',
  styleUrl: './text-field.scss',
})
export class TextField {
  readonly label = input.required<string>();
  readonly controlId = input.required<string>();
  readonly help = input('');
  readonly error = input('');
  readonly value = model('');
  readonly disabled = input(false, { transform: booleanAttribute });
  readonly required = input(false, { transform: booleanAttribute });
  readonly placeholder = input('');
  readonly type = input<
    'text' | 'url' | 'email' | 'search' | 'tel' | 'password' | 'number' | 'date' | 'time'
  >('text');
  readonly scale = input<'sm' | 'md' | 'lg'>('md');
  readonly readOnly = input(false, { transform: booleanAttribute });
}
