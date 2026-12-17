import { Component, input, model, booleanAttribute } from '@angular/core';

export interface RadioOption {
  label: string;
  value: string;
  detail?: string;
  disabled?: boolean;
}
@Component({
  selector: 'fn-radio-group',
  template: `<fieldset class="form-group" [disabled]="disabled()">
    <legend class="form-group__legend">{{ legend() }}</legend>
    <div class="form-group__body">
      @for (option of options(); track option.value) {
        <label class="choice"
          ><input
            type="radio"
            [name]="name()"
            [value]="option.value"
            [checked]="value() === option.value"
            [disabled]="!!option.disabled"
            (change)="value.set(option.value)"
          /><span class="choice__text"
            >{{ option.label }}
            @if (option.detail) {
              <small>{{ option.detail }}</small>
            }
          </span></label
        >
      }
    </div>
  </fieldset>`,
})
export class RadioGroup {
  readonly name = input.required<string>();
  readonly legend = input.required<string>();
  readonly options = input.required<readonly RadioOption[]>();
  readonly value = model('');
  readonly disabled = input(false, { transform: booleanAttribute });
}
