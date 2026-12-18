import { Directive, booleanAttribute, input } from '@angular/core';

/** A link that looks like a button, for an action that goes to another page, such as "Go to the dashboard". */
@Directive({
  selector: 'a[fnButton]',
  host: {
    class: 'btn',
    '[class]': "variant()?'btn--'+variant():''",
    '[class.btn--sm]': "size()==='sm'",
    '[class.btn--lg]': "size()==='lg'",
    '[class.btn--block]': 'block()',
  },
})
export class ButtonLinkDirective {
  readonly variant = input<'' | 'primary' | 'accent' | 'ghost' | 'danger' | 'link'>('');
  readonly size = input<'sm' | 'md' | 'lg'>('md');
  readonly block = input(false, { transform: booleanAttribute });
}
