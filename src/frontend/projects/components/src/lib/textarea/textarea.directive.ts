import { Directive } from '@angular/core';
import { FieldControl } from '../form-field/form-field';
@Directive({
  selector: 'textarea[fnTextarea]',
  hostDirectives: [FieldControl],
  host: { class: 'textarea' },
})
export class TextareaDirective {}
