import { Component, input } from '@angular/core';

@Component({
  selector: 'fn-panel',
  host: { class: 'panel', '[class]': "size()==='md'?'':'panel--'+size()" },
  styles: ':host{display:block}',
  template: `<ng-content />`,
})
export class Panel {
  readonly size = input<'sm' | 'md' | 'lg' | 'from-lg'>('md');
}
