import { Directive, input } from '@angular/core';
import { FieldControl } from '../form-field/form-field';
@Directive({
  selector: 'input[fnTextField]',
  hostDirectives: [FieldControl],
  host: {
    class: 'input',
    '[class.input--sm]': "scale()==='sm'",
    '[class.input--lg]': "scale()==='lg'",
  },
})
export class TextFieldDirective {
  readonly scale = input<'sm' | 'md' | 'lg'>('md');
}
