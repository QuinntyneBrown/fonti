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
  /** A fact can link somewhere, such as its source, and can be code, such as an ID, in a monospace face. */
  readonly items = input.required<readonly { label: string; value: string | number; href?: string; mono?: boolean }[]>();
}
