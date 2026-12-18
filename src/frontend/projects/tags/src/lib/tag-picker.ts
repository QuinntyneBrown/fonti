import { ChangeDetectionStrategy, Component, ElementRef, computed, input, output, signal, viewChild } from '@angular/core';
import type { TagDto } from '@fonti/api';
import { Icon, TagPill, plural } from '@fonti/components';
import { type TagFilter, drop, dropLast, leaveOut, need } from './tag-filter';

/** How many sources, job runs and campaigns hold the tag. */
export const used = (tag: TagDto) => tag.sources + tag.jobs + tag.campaigns;
const mostUsed = (a: TagDto, b: TagDto) => used(b) - used(a) || a.name.localeCompare(b.name, undefined, { sensitivity: 'base' });

/** The most tags the list offers at once. */
const OFFERED = 8;

/**
 * The box of Find by tag (L2-079): the chosen tags, and a list of the tags that are not chosen,
 * each with Must have and Leave out. It takes a filter and emits the changed one; the typed text,
 * whether the list is open and which row is highlighted are its own.
 *
 * The list is a grid, since each row has two actions. The keyboard stays in the box: the arrows
 * move the highlight, Enter needs the tag, Shift+Enter leaves it out.
 */
@Component({
  selector: 'fn-tag-picker',
  imports: [Icon, TagPill],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './tag-picker.html',
  styles: `
    :host {
      display: block;
    }
  `,
})
export class TagPicker {
  /** Every tag there is. */
  readonly tags = input.required<readonly TagDto[]>();
  readonly filter = input.required<TagFilter>();
  readonly filterChange = output<TagFilter>();

  protected readonly text = signal('');
  protected readonly open = signal(false);
  private readonly highlighted = signal(0);
  private readonly box = viewChild.required<ElementRef<HTMLInputElement>>('box');

  private readonly byId = computed(() => new Map(this.tags().map((tag) => [tag.id, tag])));
  protected readonly needed = computed(() => this.known(this.filter().has));
  protected readonly leftOut = computed(() => this.known(this.filter().not));
  /** Up to eight tags that are not chosen and whose name contains the text: names that start with it first, then the most used. */
  protected readonly offered = computed(() => {
    const text = this.text().trim().toLowerCase();
    const filter = this.filter();
    const starts = (tag: TagDto) => (text && tag.name.toLowerCase().startsWith(text) ? 0 : 1);
    return this.tags()
      .filter((tag) => !filter.has.includes(tag.id) && !filter.not.includes(tag.id) && tag.name.toLowerCase().includes(text))
      .sort((a, b) => starts(a) - starts(b) || mostUsed(a, b))
      .slice(0, OFFERED);
  });
  protected readonly active = computed(() => Math.min(this.highlighted(), this.offered().length - 1));
  protected readonly placeholder = computed(() => (this.needed().length || this.leftOut().length ? 'Add a tag' : 'Type a tag, e.g. Prenatal'));

  protected readonly used = used;
  protected readonly plural = plural;

  protected typed(event: Event): void {
    this.text.set((event.target as HTMLInputElement).value);
    this.highlighted.set(0);
    this.open.set(true);
  }

  protected key(event: KeyboardEvent): void {
    switch (event.key) {
      case 'ArrowDown':
      case 'ArrowUp':
        event.preventDefault();
        if (this.open()) this.highlighted.set(Math.max(0, Math.min(this.active() + (event.key === 'ArrowDown' ? 1 : -1), this.offered().length - 1)));
        else this.open.set(true);
        break;
      case 'Enter': {
        const tag = this.open() ? this.offered()[this.active()] : undefined;
        if (!tag) return;
        event.preventDefault();
        this.choose(tag, event.shiftKey);
        break;
      }
      case 'Backspace':
        if (!this.text() && (this.needed().length || this.leftOut().length)) this.filterChange.emit(dropLast(this.filter()));
        break;
      case 'Escape':
        if (!this.open()) return;
        // The list closes; a dialog or drawer around the box stays.
        event.stopPropagation();
        this.open.set(false);
        break;
    }
  }

  /** Adds the tag: as one a record must have, or as one to leave out. The box keeps the focus for the next tag. */
  protected choose(tag: TagDto, out: boolean): void {
    this.filterChange.emit(out ? leaveOut(this.filter(), tag.id) : need(this.filter(), tag.id));
    this.text.set('');
    this.highlighted.set(0);
    this.open.set(false);
    this.box().nativeElement.focus();
  }

  protected remove(tag: TagDto): void {
    this.filterChange.emit(drop(this.filter(), tag.id));
    this.box().nativeElement.focus({ preventScroll: true });
    this.open.set(false);
  }

  /** The chosen tags that exist, in the order they were chosen. */
  private known(ids: readonly string[]): TagDto[] {
    return ids.map((id) => this.byId().get(id)).filter((tag) => tag !== undefined);
  }
}
