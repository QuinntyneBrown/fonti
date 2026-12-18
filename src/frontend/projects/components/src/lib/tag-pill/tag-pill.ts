import { Component, booleanAttribute, input } from '@angular/core';

/** The six colours a tag can have, in the order the colour swatches show them. */
export const TAG_COLOURS = [
  { id: 'spring', label: 'Spring' },
  { id: 'sky', label: 'Sky' },
  { id: 'amber', label: 'Amber' },
  { id: 'plum', label: 'Plum' },
  { id: 'clay', label: 'Clay' },
  { id: 'slate', label: 'Slate' },
] as const;
export type TagPillColour = (typeof TAG_COLOURS)[number]['id'];

/** A tag's name in its colour. A long name is cut with an ellipsis; say the whole name nearby if it matters. */
@Component({
  selector: 'fn-tag-pill',
  template: `<span class="tag-pill" [class.tag-pill--sm]="size() === 'sm'" [attr.data-colour]="colour()" [attr.data-match]="asked() ? '' : null" [attr.title]="name()">{{ name() }}</span>`,
  styles: `
    :host {
      display: inline-flex;
      max-inline-size: 100%;
      min-inline-size: 0;
      vertical-align: middle;
    }
  `,
})
export class TagPill {
  readonly name = input.required<string>();
  readonly colour = input<TagPillColour>('slate');
  readonly size = input<'sm' | 'md'>('md');
  /** A search asked for this tag: the pill is outlined. */
  readonly asked = input(false, { transform: booleanAttribute });
}
