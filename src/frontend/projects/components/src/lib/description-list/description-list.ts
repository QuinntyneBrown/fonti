import { Component, input } from '@angular/core';

@Component({
  selector: 'fn-description-list',
  templateUrl: './description-list.html',
  styleUrl: './description-list.scss',
})
export class DescriptionList {
  readonly columns = input<1 | 2 | 3>(1);
  /** "source" lays the facts out as a source's drawer does, in two compact columns. */
  readonly variant = input<'default' | 'source'>('default');
  readonly items = input.required<readonly { label: string; value: string | number }[]>();
}
