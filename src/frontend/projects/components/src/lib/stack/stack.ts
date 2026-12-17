import { Component, input } from '@angular/core';

@Component({
  selector: 'fn-stack',
  host: {
    class: 'stack',
    '[class.stack--sm]': "gap()==='sm'",
    '[class.stack--lg]': "gap()==='lg'",
  },
  templateUrl: './stack.html',
  styleUrl: './stack.scss',
})
export class Stack {
  readonly gap = input<'sm' | 'md' | 'lg'>('md');
}
