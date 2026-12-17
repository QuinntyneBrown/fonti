import { Component, input, computed, inject } from '@angular/core';
import { Icon } from './icon';
import { Directive, HostAttributeToken } from '@angular/core';
@Directive({
  host: {
    '[attr.id]': 'field?.controlId() ?? id',
    '[attr.aria-describedby]': 'field ? field.descriptions() : description',
    '[attr.aria-invalid]': 'field ? (field.error() ? true : null) : invalid',
  },
})
export class FieldControl {
  protected readonly field = inject(FormField, { optional: true });
  protected readonly id = inject(new HostAttributeToken('id'), { optional: true });
  protected readonly description = inject(new HostAttributeToken('aria-describedby'), {
    optional: true,
  });
  protected readonly invalid = inject(new HostAttributeToken('aria-invalid'), { optional: true });
}
@Component({
  selector: 'fn-form-field',
  imports: [Icon],
  host: { class: 'field' },
  template: `<label class="field__label" [for]="controlId()">{{ label() }}</label
    ><ng-content />
    @if (help()) {
      <p class="field__help" [id]="controlId() + '-help'">{{ help() }}</p>
    }
    @if (error()) {
      <p class="field__error" [id]="controlId() + '-error'" role="alert">
        <fn-icon name="alert" />{{ error() }}
      </p>
    }`,
})
export class FormField {
  readonly controlId = input.required<string>();
  readonly label = input.required<string>();
  readonly help = input('');
  readonly error = input('');
  readonly descriptions = computed(
    () =>
      [this.help() && this.controlId() + '-help', this.error() && this.controlId() + '-error']
        .filter(Boolean)
        .join(' ') || null,
  );
}
