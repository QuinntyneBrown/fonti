import { Component, input } from '@angular/core';

@Component({
  selector: 'fn-skeleton',
  host: { class: 'skeleton', 'aria-hidden': 'true', '[class]': "'skeleton--'+shape()" },
  template: ``,
})
export class Skeleton {
  readonly shape = input<'art' | 'circle' | 'rect' | 'row' | 'text' | 'title'>('text');
}
