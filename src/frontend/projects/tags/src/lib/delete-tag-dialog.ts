import { ChangeDetectionStrategy, Component, ElementRef, computed, effect, inject, input, model, output, signal, untracked, viewChild } from '@angular/core';
import { TagDto, TagRefused, TagRemovalApi, ViewReferenceDto } from '@fonti/api';
import { Alert, ButtonDirective, Dialog, TagPill, plural } from '@fonti/components';
import { deleteEffect } from './tag-removal';

/**
 * Delete a tag (L2-082): what loses it, and what becomes of each saved view that filters by it,
 * said before the owner can confirm. Keep it has the focus first. It deletes once however often
 * the button is pressed, and a delete that fails keeps the dialog open with nothing changed.
 */
@Component({
  selector: 'fn-delete-tag-dialog',
  imports: [Alert, ButtonDirective, Dialog, TagPill],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './delete-tag-dialog.html',
})
export class DeleteTagDialog {
  private readonly api = inject(TagRemovalApi);

  readonly tag = input<TagDto | null>(null);
  readonly open = model(false);
  /** The tag, deleted. */
  readonly removed = output<TagDto>();

  private readonly keep = viewChild<ElementRef<HTMLButtonElement>>('keep');

  /** The saved views that filter by the tag, or null until Fonti has said. */
  protected readonly views = signal<readonly ViewReferenceDto[] | null>(null);
  protected readonly unchecked = signal(false);
  protected readonly busy = signal(false);
  /** Why the last delete did not happen: what Fonti said, null if it didn't answer, undefined if there was none. */
  protected readonly failure = signal<string | null | undefined>(undefined);
  private request = 0;

  protected readonly heading = computed(() => `Delete ‘${this.tag()?.name ?? ''}’?`);
  protected readonly effect = computed(() => {
    const tag = this.tag();
    return tag ? deleteEffect(tag) : '';
  });
  protected readonly filtering = computed(() => {
    const views = this.views()?.length ?? 0;
    return `${plural(views, 'saved view filters', 'saved views filter')} by this tag. ${views === 1 ? 'It keeps' : 'Each keeps'} its filter:`;
  });

  constructor() {
    effect(() => {
      if (!this.open()) return;
      untracked(() => {
        this.failure.set(undefined);
        void this.check();
        // After the dialog has opened, which is when the browser would put the focus on Close.
        setTimeout(() => this.keep()?.nativeElement.focus());
      });
    });
  }

  /** Reads the saved views that filter by the tag: the owner is told about them before confirming. */
  protected async check(): Promise<void> {
    const [tag, request] = [this.tag(), ++this.request];
    this.views.set(null);
    this.unchecked.set(false);
    if (!tag) return;
    try {
      const use = await this.api.use(tag.id);
      if (request === this.request) this.views.set(use.views);
    } catch {
      if (request === this.request) this.unchecked.set(true);
    }
  }

  protected async remove(): Promise<void> {
    const tag = this.tag();
    if (this.busy() || !tag || !this.views()) return;

    this.busy.set(true);
    this.failure.set(undefined);
    try {
      await this.api.remove(tag.id);
      this.open.set(false);
      this.removed.emit(tag);
    } catch (problem) {
      this.failure.set(problem instanceof TagRefused ? problem.reason : null);
    } finally {
      this.busy.set(false);
    }
  }
}
