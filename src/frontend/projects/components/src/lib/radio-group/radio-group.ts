import { Icon } from '../icon/icon';
import { Component, input, model, booleanAttribute } from '@angular/core';

export interface RadioOption {
  label: string;
  value: string;
  detail?: string;
  disabled?: boolean;
}

@Component({
  selector: 'fn-radio-group',
  imports: [Icon],
  templateUrl: './radio-group.html',
  styleUrl: './radio-group.scss',
})
export class RadioGroup {
  readonly name = input.required<string>();
  readonly legend = input.required<string>();
  readonly options = input.required<readonly RadioOption[]>();
  readonly value = model('');
  readonly disabled = input(false, { transform: booleanAttribute });
  /** Says what is wrong, under the options. */
  readonly error = input('');
}
