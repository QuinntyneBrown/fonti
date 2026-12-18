import { ChangeDetectionStrategy, Component, ElementRef, computed, effect, inject, input, model, output, signal, untracked, viewChild } from '@angular/core';
import { TAG_MEANING_MAX, TAG_NAME_MAX, TagColour, TagDto, TagRefused, TagsApi, tagName, tagNameProblem } from '@fonti/api';
import { Alert, ButtonDirective, Dialog, Icon, TagPill, TagSwatches, count } from '@fonti/components';

/** A save the owner's dialog asked for, and whether it made a tag or changed one. */
export interface SavedTag {
  tag: TagDto;
  created: boolean;
}

/**
 * New tag, and Rename or edit (L2-078): a tag's name, colour and meaning, checked as they are
 * typed, with a preview of the pill. It saves once however often the button is pressed, and a
 * save that fails keeps everything the owner typed.
 */
@Component({
  selector: 'fn-tag-dialog',
  imports: [Alert, ButtonDirective, Dialog, Icon, TagPill, TagSwatches],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './tag-dialog.html',
})
export class TagDialog {
  private readonly api = inject(TagsApi);

  /** The tag to change, or null to make a new one. */
  readonly tag = input<TagDto | null>(null);
  /** Every tag there is, to say at once that a name is taken. */
  readonly tags = input<readonly TagDto[]>([]);
  readonly open = model(false);
  readonly saved = output<SavedTag>();

  private readonly nameBox = viewChild.required<ElementRef<HTMLInputElement>>('nameBox');

  protected readonly max = TAG_NAME_MAX;
  protected readonly longest = TAG_MEANING_MAX;
  protected readonly name = signal('');
  protected readonly colour = signal<TagColour>('spring');
  protected readonly meaning = signal('');
  /** Whether the owner has typed in Name, so that a new tag does not open with a complaint. */
  protected readonly touched = signal(false);
  protected readonly busy = signal(false);
  /** Why the last save did not happen, when the reason is not about the name. */
  protected readonly failure = signal<string | null>(null);
  /** What Fonti said about the name, such as that a tag made in another window has it. */
  protected readonly refusedName = signal<string | null>(null);

  protected readonly kept = computed(() => tagName(this.name()));
  protected readonly problem = computed(() => tagNameProblem(this.name(), this.tags(), this.tag()?.id) ?? this.refusedName());
  protected readonly error = computed(() => (this.touched() ? this.problem() : null));
  protected readonly heading = computed(() => (this.tag() ? `Edit ‘${this.tag()?.name}’` : 'New tag'));
  protected readonly effectOn = computed(() => {
    const tag = this.tag();
    if (!tag) return '';
    const records = tag.sources + tag.jobs + tag.campaigns;
    return records ? `Changes show on ${count(records)} ${records === 1 ? 'record' : 'records'}.` : 'Nothing is tagged with it yet.';
  });

  constructor() {
    effect(() => {
      if (!this.open()) return;
      untracked(() => {
        const tag = this.tag();
        this.name.set(tag?.name ?? '');
        this.colour.set(tag?.colour ?? 'spring');
        this.meaning.set(tag?.description ?? '');
        this.touched.set(!!tag);
        this.failure.set(null);
        this.refusedName.set(null);
        // After the dialog has opened, which is when the browser would put the focus on Close.
        setTimeout(() => this.nameBox().nativeElement.focus());
      });
    });
  }

  protected typed(event: Event): void {
    this.name.set((event.target as HTMLInputElement).value);
    this.touched.set(true);
    this.refusedName.set(null);
  }

  protected described(event: Event): void {
    this.meaning.set((event.target as HTMLTextAreaElement).value);
  }

  protected cancel(): void {
    if (!this.busy()) this.open.set(false);
  }

  protected async save(): Promise<void> {
    this.touched.set(true);
    if (this.busy() || this.problem()) return;

    const tag = this.tag();
    const draft = { name: this.kept(), colour: this.colour(), description: this.meaning().trim() || null };
    this.busy.set(true);
    this.failure.set(null);
    try {
      const saved = tag ? await this.api.edit(tag.id, draft) : await this.api.create(draft);
      this.open.set(false);
      this.saved.emit({ tag: saved, created: !tag });
    } catch (problem) {
      const reason = problem instanceof TagRefused ? problem.reason : null;
      if (reason?.endsWith('already exists.') || reason?.includes('letters, digits')) this.refusedName.set(reason);
      else this.failure.set(reason ?? 'Fonti didn’t answer. Nothing changed; try again.');
    } finally {
      this.busy.set(false);
    }
  }
}
