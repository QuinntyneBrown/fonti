import { Directive, input, booleanAttribute } from '@angular/core';
import { FieldControl } from '../form-field/form-field';
@Directive({
  selector: 'select[fnSelect]',
  hostDirectives: [FieldControl],
  host: { class: 'select', '[class.select--pill]': 'pill()' },
})
export class SelectDirective {
  readonly pill = input(false, { transform: booleanAttribute });
}
