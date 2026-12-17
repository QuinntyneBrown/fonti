import { Component, input, model, booleanAttribute } from '@angular/core';

@Component({
  selector: 'fn-checkbox',
  template: `<label class="choice"
    ><input
      #box
      type="checkbox"
      [name]="name()"
      [checked]="checked()"
      [indeterminate]="indeterminate()"
      [disabled]="disabled()"
      (change)="indeterminate.set(false); checked.set(box.checked)" /><span class="choice__text"
      ><ng-content /></span
  ></label>`,
})
export class Checkbox {
  readonly checked = model(false);
  readonly disabled = input(false, { transform: booleanAttribute });
  readonly name = input('');
  readonly indeterminate = model(false);
}
