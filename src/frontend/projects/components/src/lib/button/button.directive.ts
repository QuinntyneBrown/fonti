import { Directive, input, booleanAttribute } from '@angular/core';

@Directive()
export abstract class ButtonInputs {
  readonly type = input<'button' | 'submit' | 'reset'>('button');
  readonly variant = input<
    '' | 'primary' | 'accent' | 'ghost' | 'danger' | 'danger-quiet' | 'link' | 'tile'
  >('');
  readonly size = input<'sm' | 'md' | 'lg'>('md');
  readonly iconOnly = input(false, { transform: booleanAttribute });
  readonly block = input(false, { transform: booleanAttribute });
  readonly disabled = input(false, { transform: booleanAttribute });
  readonly busy = input(false, { transform: booleanAttribute });
}

@Directive({
  selector: 'button[fnButton]',
  host: {
    class: 'btn',
    '[type]': 'type()',
    '[disabled]': 'busy()||disabled()',
    '[attr.aria-busy]': 'busy() || null',
    '[class]': "variant()?'btn--'+variant():''",
    '[class.btn--sm]': "size()==='sm'",
    '[class.btn--lg]': "size()==='lg'",
    '[class.btn--icon]': 'iconOnly()',
    '[class.btn--block]': 'block()',
  },
})
export class ButtonDirective extends ButtonInputs {}
