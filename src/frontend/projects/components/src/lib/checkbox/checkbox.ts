import { Component, input, model, booleanAttribute } from '@angular/core';

@Component({
  selector: 'fn-checkbox',
  templateUrl: './checkbox.html',
  styleUrl: './checkbox.scss',
})
export class Checkbox {
  readonly checked = model(false);
  readonly disabled = input(false, { transform: booleanAttribute });
  readonly name = input('');
  readonly indeterminate = model(false);
}
