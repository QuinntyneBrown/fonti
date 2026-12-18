import { Component, booleanAttribute, input, model } from '@angular/core';
import { FormField } from '../form-field/form-field';
import { TextFieldDirective } from '../text-field/text-field.directive';

export type IntervalUnit = 'minutes' | 'hours' | 'days';

const UNITS: readonly IntervalUnit[] = ['days', 'hours', 'minutes'];

/** A number and its unit under one label, such as "Run every 6 hours". */
@Component({
  selector: 'fn-interval-field',
  imports: [FormField, TextFieldDirective],
  templateUrl: './interval-field.html',
  styleUrl: './interval-field.scss',
})
export class IntervalField {
  readonly label = input.required<string>();
  readonly controlId = input.required<string>();
  readonly help = input('');
  readonly error = input('');
  readonly count = model('1');
  readonly unit = model<IntervalUnit>('days');
  readonly disabled = input(false, { transform: booleanAttribute });
  protected readonly units = UNITS;
}
