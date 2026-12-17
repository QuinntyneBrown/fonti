import { Component, input, model, booleanAttribute } from '@angular/core';

@Component({
  selector: 'fn-switch',
  template: `<label class="switch"
    ><input
      #box
      type="checkbox"
      role="switch"
      [name]="name()"
      [checked]="checked()"
      [disabled]="disabled()"
      (change)="checked.set(box.checked)" /><ng-content
  /></label>`,
})
export class Switch {
  readonly checked = model(false);
  readonly disabled = input(false, { transform: booleanAttribute });
  readonly name = input('');
}
