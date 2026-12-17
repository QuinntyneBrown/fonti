import { Component, input } from '@angular/core';

@Component({
  selector: 'fn-panel',
  host: { class: 'panel', '[class]': "size()==='md'?'':'panel--'+size()" },

  templateUrl: './panel.html',
  styleUrl: './panel.scss',
})
export class Panel {
  readonly size = input<'sm' | 'md' | 'lg' | 'from-lg'>('md');
}
