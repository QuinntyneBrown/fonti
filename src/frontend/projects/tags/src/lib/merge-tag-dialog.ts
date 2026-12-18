import { ChangeDetectionStrategy, Component, ElementRef, computed, effect, inject, input, model, output, signal, untracked, viewChild } from '@angular/core';
import { TagDto, TagRefused, TagRemovalApi, TagUseDto } from '@fonti/api';
import { Alert, ButtonDirective, Dialog, Icon, TagPill } from '@fonti/components';
import { mergeEffect, mergeInto, nearestTag } from './tag-removal';

/** A merge that was saved: the tag that is gone, and the tag that stays with its use afterwards. */
export interface MergedTags {
  from: TagDto;
  into: TagDto;
}

/**
 * Merge tags (L2-082): the tag, the tag it merges into, and what that will change, counted by
 * Fonti before the owner can confirm. It merges once however often the button is pressed, and a
 * merge that fails keeps the dialog open with nothing changed.
 */
@Component({
  selector: 'fn-merge-tag-dialog',
  imports: [Alert, ButtonDirective, Dialog, Icon, TagPill],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './merge-tag-dialog.html',
})
export class MergeTagDialog {
  private readonly api = inject(TagRemovalApi);

  /** The tag that will be removed. */
  readonly tag = input<TagDto | null>(null);
  /** Every tag there is. */
  readonly tags = input<readonly TagDto[]>([]);
  readonly open = model(false);
  readonly merged = output<MergedTags>();

  private readonly select = viewChild<ElementRef<HTMLSelectElement>>('select');

  /** The ID of the tag chosen in Merge into. */
  protected readonly into = signal('');
  /** What Fonti counted for the tag, or null until it has. */
  protected readonly use = signal<TagUseDto | null>(null);
  protected readonly uncounted = signal(false);
  protected readonly busy = signal(false);
  /** Why the last merge did not happen: what Fonti said, null if it didn't answer, undefined if there was none. */
  protected readonly failure = signal<string | null | undefined>(undefined);
  private request = 0;

  protected readonly others = computed(() => {
    const tag = this.tag();
    return tag ? mergeInto(tag, this.tags()) : [];
  });
  protected readonly destination = computed(() => this.others().find((other) => other.id === this.into()));
  protected readonly effect = computed(() => {
    const [tag, into, use] = [this.tag(), this.destination(), this.use()];
    return tag && into && use ? mergeEffect(tag, into, use) : null;
  });

  constructor() {
    effect(() => {
      if (!this.open()) return;
      untracked(() => {
        const tag = this.tag();
        this.into.set((tag && nearestTag(tag, this.others())?.id) ?? '');
        this.failure.set(undefined);
        void this.count();
        // After the dialog has opened, which is when the browser would put the focus on Close.
        setTimeout(() => this.select()?.nativeElement.focus());
      });
    });
  }

  protected chosen(event: Event): void {
    this.into.set((event.target as HTMLSelectElement).value);
  }

  /** Reads what the tag shares with the others. With no other tag there is nothing to count. */
  protected async count(): Promise<void> {
    const [tag, request] = [this.tag(), ++this.request];
    this.use.set(null);
    this.uncounted.set(false);
    if (!tag || !this.others().length) return;
    try {
      const use = await this.api.use(tag.id);
      if (request === this.request) this.use.set(use);
    } catch {
      if (request === this.request) this.uncounted.set(true);
    }
  }

  protected async merge(): Promise<void> {
    const [from, into] = [this.tag(), this.destination()];
    if (this.busy() || !from || !into || !this.use()) return;

    this.busy.set(true);
    this.failure.set(undefined);
    try {
      const kept = await this.api.merge(from.id, into.id);
      this.open.set(false);
      this.merged.emit({ from, into: kept });
    } catch (problem) {
      this.failure.set(problem instanceof TagRefused ? problem.reason : null);
    } finally {
      this.busy.set(false);
    }
  }
}
