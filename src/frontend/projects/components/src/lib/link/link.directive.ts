import { Directive, input, booleanAttribute } from '@angular/core';

@Directive({
  selector: 'a[fnLink]',
  host: {
    '[attr.rel]': "external()?'noopener noreferrer':null",
    '[attr.target]': "external()?'_blank':null",
  },
})
export class LinkDirective {
  readonly external = input(false, { transform: booleanAttribute });
}
