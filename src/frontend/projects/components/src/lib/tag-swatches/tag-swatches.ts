import { Component, booleanAttribute, computed, input, model } from '@angular/core';
import { Icon } from '../icon/icon';
import { TAG_COLOURS, type TagPillColour } from '../tag-pill/tag-pill';

let nextId = 0;

/** The choice of a tag's colour: six radio buttons, each named, with the chosen one said in words beside the legend. */
@Component({
  selector: 'fn-tag-swatches',
  imports: [Icon],
  template: `
    <fieldset class="tag-swatches">
      <legend>
        {{ legend() }} <span>· {{ chosen() }}</span>
      </legend>
      @for (c of colours; track c.id) {
        <label class="tag-swatch" [attr.data-colour]="c.id" [attr.title]="c.label">
          <input
            type="radio"
            [name]="name"
            [value]="c.id"
            [attr.aria-label]="c.label"
            [checked]="colour() === c.id"
            [disabled]="disabled()"
            (change)="colour.set(c.id)"
          />
          <fn-icon name="check" />
        </label>
      }
    </fieldset>
  `,
  styles: `
    :host {
      display: block;
      min-inline-size: 0;
    }
  `,
})
export class TagSwatches {
  readonly colour = model<TagPillColour>('spring');
  readonly legend = input('Colour');
  readonly disabled = input(false, { transform: booleanAttribute });
  protected readonly colours = TAG_COLOURS;
  protected readonly name = 'fn-tag-colour-' + nextId++;
  protected readonly chosen = computed(() => TAG_COLOURS.find((c) => c.id === this.colour())?.label ?? '');
}
