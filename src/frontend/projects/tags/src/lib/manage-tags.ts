import { ChangeDetectionStrategy, Component, ElementRef, computed, input, output, signal, viewChild, viewChildren } from '@angular/core';
import { TagDto } from '@fonti/api';
import { ButtonDirective, EmptyState, Icon, Skeleton, TagPill, count, shortDate } from '@fonti/components';

type Order = 'used' | 'az' | 'new';

const byName = (a: TagDto, b: TagDto) => a.name.localeCompare(b.name, undefined, { sensitivity: 'base' });
const used = (tag: TagDto) => tag.sources + tag.jobs + tag.campaigns;
const made = (tag: TagDto) => (tag.createdAt ? new Date(tag.createdAt).getTime() : -Infinity);

const ORDERS: Record<Order, (a: TagDto, b: TagDto) => number> = {
  used: (a, b) => used(b) - used(a) || byName(a, b),
  az: byName,
  new: (a, b) => made(b) - made(a) || byName(a, b),
};

/**
 * The Manage tags tab (L2-078): every tag with its use, found by name or meaning and sorted, in
 * the browser, over the list the page read. A catalog holds tens or hundreds of tags. Each row
 * offers Rename or edit, Merge into another tag and Delete (L2-082), which the page carries out.
 */
@Component({
  selector: 'fn-manage-tags',
  imports: [ButtonDirective, EmptyState, Icon, Skeleton, TagPill],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './manage-tags.html',
})
export class ManageTags {
  /** Every tag, or null while they load. */
  readonly tags = input.required<readonly TagDto[] | null>();
  readonly failed = input(false);
  /** The owner chose New tag. */
  readonly create = output<void>();
  /** The owner chose Rename or edit on a tag. */
  readonly edit = output<TagDto>();
  /** The owner chose Merge into another tag on a tag. */
  readonly merge = output<TagDto>();
  /** The owner chose Delete on a tag. */
  readonly remove = output<TagDto>();
  readonly retry = output<void>();

  protected readonly query = signal('');
  protected readonly order = signal<Order>('used');
  private readonly box = viewChild<ElementRef<HTMLInputElement>>('box');
  private readonly finds = viewChildren<ElementRef<HTMLAnchorElement>>('find');

  protected readonly shown = computed(() => {
    const text = this.query().trim().toLowerCase();
    const tags = this.tags() ?? [];
    const found = text ? tags.filter((t) => t.name.toLowerCase().includes(text) || (t.description ?? '').toLowerCase().includes(text)) : [...tags];
    return found.sort(ORDERS[this.order()]);
  });
  protected readonly unused = computed(() => (this.tags() ?? []).filter((t) => used(t) === 0).length);
  protected readonly placeholders = [1, 2, 3, 4, 5, 6];
  protected readonly uses = [
    { label: 'Sources', of: (t: TagDto) => t.sources },
    { label: 'Jobs', of: (t: TagDto) => t.jobs },
    { label: 'Campaigns', of: (t: TagDto) => t.campaigns },
  ];

  protected typed(event: Event): void {
    this.query.set((event.target as HTMLInputElement).value);
  }

  protected sorted(event: Event): void {
    this.order.set((event.target as HTMLSelectElement).value as Order);
  }

  protected clear(): void {
    this.query.set('');
    this.box()?.nativeElement.focus();
  }

  /** Where the tag's row is in the list as it shows now, from 0, or -1. */
  indexOf(tag: TagDto): number {
    return this.shown().findIndex((shown) => shown.id === tag.id);
  }

  /**
   * Puts the focus on the row at that place, or on the last row: where a row that was merged or
   * deleted used to be (L2-082).
   * @returns False if no row is left.
   */
  focusRow(index: number): boolean {
    const rows = this.finds();
    rows[Math.min(Math.max(index, 0), rows.length - 1)]?.nativeElement.focus();
    return rows.length > 0;
  }

  /** Who made the tag and when, such as "You · May 2". A tag from before Fonti kept the time has no date. */
  protected by(tag: TagDto): string {
    const who = tag.createdBy === 'owner' ? 'You' : tag.createdBy;
    return tag.createdAt ? `${who} · ${shortDate(tag.createdAt)}` : who;
  }

  protected readonly count = count;
}
