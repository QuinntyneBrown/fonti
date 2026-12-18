import { ChangeDetectionStrategy, Component, ElementRef, Injector, afterNextRender, computed, effect, inject, input, output, signal, untracked, viewChild } from '@angular/core';
import { RecordTagsApi, TagChangeFailed, type TagDto, type TaggedRecordDto, type TaggedTagDto } from '@fonti/api';
import { Announcer, Icon, TagPill } from '@fonti/components';
import { offer } from './tag-offer';
import { used } from './tag-picker';

/** One change to a record's tags: a tag added by its name, or a tag taken off. */
type Change = { add: string } | { remove: TaggedTagDto };

/** What the list offers: a tag the record does not hold, or with no tag, a new one with that name. */
interface Option {
  tag: TagDto | null;
  name: string;
}

/**
 * Edit tags beside a result of Find by tag, and the editor it opens under its row (L2-080).
 * Each change is sent by itself and shows once Fonti has kept it: the record's tags are always
 * the ones it is given, which are the ones Fonti last confirmed.
 *
 * It asks to be opened and closed with `openChange`, says each kept change with `changed`, and
 * says `closed` once it is shut and no change is still being saved.
 */
@Component({
  selector: 'fn-record-tags',
  imports: [Icon, TagPill],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './record-tags-editor.html',
  host: { class: 'rec-edit', '(document:mousedown)': 'pressed($event)' },
})
export class RecordTagsEditor {
  private readonly api = inject(RecordTagsApi);
  private readonly announcer = inject(Announcer);
  private readonly host: ElementRef<HTMLElement> = inject(ElementRef);
  private readonly injector = inject(Injector);

  readonly record = input.required<TaggedRecordDto>();
  /** Every tag there is, with its use. */
  readonly tags = input.required<readonly TagDto[]>();
  readonly open = input(false);
  /** The record no longer matches the search, and leaves the list when this closes. */
  readonly leaving = input(false);
  readonly openChange = output<boolean>();
  /** The record's tags as Fonti kept them. */
  readonly changed = output<TaggedTagDto[]>();
  readonly closed = output<void>();

  protected readonly text = signal('');
  private readonly highlighted = signal(0);
  /** The change that is being saved. */
  protected readonly saving = signal<Change | null>(null);
  /** The change that was not kept, and why. */
  protected readonly failed = signal<{ change: Change; what: string; reason: string | null; offline: boolean } | null>(null);
  private readonly trigger = viewChild.required<ElementRef<HTMLButtonElement>>('trigger');
  private readonly box = viewChild<ElementRef<HTMLInputElement>>('box');
  private readonly dialog = viewChild<ElementRef<HTMLElement>>('dialog');
  private wasOpen = false;

  /** The names of this record's elements, which no other row shares. */
  protected readonly id = computed(() => `tag-edit-${this.record().kind}-${this.record().id}`);
  protected readonly offer = computed(() => offer(this.tags(), this.record().tags, this.text()));
  protected readonly options = computed<Option[]>(() => {
    const { tags, create } = this.offer();
    return [...tags.map((tag) => ({ tag, name: tag.name })), ...(create ? [{ tag: null, name: create }] : [])];
  });
  protected readonly active = computed(() => Math.min(this.highlighted(), this.options().length - 1));

  protected readonly used = used;

  constructor() {
    effect(() => {
      const open = this.open();
      untracked(() => {
        if (open === this.wasOpen) return;
        this.wasOpen = open;
        if (open) {
          this.text.set('');
          this.highlighted.set(0);
          this.failed.set(null);
          // Once all of the editor is drawn: the page shows the whole of it, and the focus goes to the box.
          afterNextRender(
            () => {
              this.dialog()?.nativeElement.scrollIntoView({ block: 'nearest' });
              this.box()?.nativeElement.focus({ preventScroll: true });
            },
            { injector: this.injector },
          );
        } else if (!this.saving()) {
          this.closed.emit();
        }
      });
    });
  }

  /** Whether the focus is on Edit tags or in the editor. */
  hasFocus(): boolean {
    return this.host.nativeElement.contains(document.activeElement);
  }

  focusTrigger(): void {
    this.trigger().nativeElement.focus();
  }

  protected typed(event: Event): void {
    this.text.set((event.target as HTMLInputElement).value);
    this.highlighted.set(0);
  }

  protected key(event: KeyboardEvent): void {
    switch (event.key) {
      case 'ArrowDown':
      case 'ArrowUp':
        event.preventDefault();
        this.highlighted.set(Math.max(0, Math.min(this.active() + (event.key === 'ArrowDown' ? 1 : -1), this.options().length - 1)));
        break;
      case 'Enter':
      case ',': {
        // A comma is never part of a name: like Enter, it adds the highlighted option.
        event.preventDefault();
        const option = this.options()[this.active()];
        if (option) this.choose(option);
        break;
      }
      case 'Backspace': {
        const last = this.record().tags.at(-1);
        if (!this.text() && last) this.remove(last);
        break;
      }
    }
  }

  protected escape(event: Event): void {
    event.preventDefault();
    event.stopPropagation();
    this.openChange.emit(false);
    this.focusTrigger();
  }

  /** A press anywhere else closes the editor. */
  protected pressed(event: Event): void {
    if (this.open() && !this.host.nativeElement.contains(event.target as Node)) this.openChange.emit(false);
  }

  protected choose(option: Option): void {
    void this.send({ add: option.name });
  }

  protected remove(tag: TaggedTagDto): void {
    void this.send({ remove: tag });
  }

  protected tryAgain(): void {
    const failed = this.failed();
    if (failed) void this.send(failed.change);
  }

  /** Sends one change. Another chosen before it is answered is not sent. */
  private async send(change: Change): Promise<void> {
    if (this.saving()) return;
    const { kind, id, title } = this.record();
    this.saving.set(change);
    this.failed.set(null);
    try {
      const tags = 'add' in change ? await this.api.add(kind, id, change.add) : await this.api.remove(kind, id, change.remove.id);
      this.text.set('');
      this.highlighted.set(0);
      this.changed.emit(tags);
      this.announcer.say('add' in change ? `Added ${change.add} to ${title}.` : `Removed ${change.remove.name} from ${title}.`);
    } catch (problem) {
      const why = problem instanceof TagChangeFailed ? problem : new TagChangeFailed(null, false);
      const what = 'add' in change ? `Couldn’t add “${change.add}”.` : `Couldn’t remove “${change.remove.name}”.`;
      this.failed.set({ change, what, reason: why.reason, offline: why.offline });
    } finally {
      this.saving.set(null);
      if (this.open()) this.box()?.nativeElement.focus({ preventScroll: true });
      else this.closed.emit();
    }
  }
}
