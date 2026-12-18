import { ChangeDetectionStrategy, Component, ElementRef, computed, effect, inject, signal, untracked, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { LiveUpdates, TagDto, TagsApi } from '@fonti/api';
import { ButtonDirective, Icon, PageHeader, Tab, Tabs, Toasts, count } from '@fonti/components';
import { map } from 'rxjs';
import { FindByTag } from './find-by-tag';
import { FinderState } from './finder-state';
import { DeleteTagDialog } from './delete-tag-dialog';
import { ManageTags } from './manage-tags';
import { MergeTagDialog, MergedTags } from './merge-tag-dialog';
import { SavedTag, TagDialog } from './tag-dialog';
import { drop } from './tag-filter';
import { swapped } from './tag-removal';

/**
 * The Tags screen (L2-078): one heading, how many tags there are, New tag, and two tabs. Find by
 * tag (L2-079) opens first; `?tab=manage` opens Manage tags. The page reads the tags once for
 * both, and again after a tag changes, so that neither tab shows a tag as it was. After a tag is
 * merged or deleted (L2-082) the search of Find by tag follows it, and the focus goes to the row
 * that took its place.
 */
@Component({
  selector: 'fn-tags-page',
  imports: [ButtonDirective, DeleteTagDialog, FindByTag, Icon, ManageTags, MergeTagDialog, PageHeader, Tab, TagDialog, Tabs],
  // What Find by tag searches for belongs to the page, so it outlives a change of tab.
  providers: [FinderState],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './tags-page.html',
  styles: `
    fn-tabs {
      display: block;
      margin-top: var(--space-4);
    }
  `,
})
export class TagsPage {
  private readonly api = inject(TagsApi);
  private readonly live = inject(LiveUpdates);
  private readonly toasts = inject(Toasts);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly finder = inject(FinderState);

  /** Every tag, or null while they load. */
  protected readonly tags = signal<readonly TagDto[] | null>(null);
  protected readonly failed = signal(false);
  protected readonly dialogOpen = signal(false);
  /** The tag the dialog changes, or null for a new one. */
  protected readonly editing = signal<TagDto | null>(null);
  protected readonly mergeOpen = signal(false);
  protected readonly deleteOpen = signal(false);
  /** The tag the merge or the delete dialog removes. */
  protected readonly leaving = signal<TagDto | null>(null);
  /** Where that tag's row is in Manage tags. */
  private leavingRow = 0;
  private readonly manage = viewChild(ManageTags);
  private readonly newTag = viewChild<ElementRef<HTMLButtonElement>>('newTag');
  /** What had the focus when the dialog opened, to give it back. */
  private opener: HTMLElement | null = null;
  private request = 0;

  /** 0 for Find by tag, 1 for Manage tags, as the address says. */
  protected readonly tab = toSignal(this.route.queryParamMap.pipe(map((query) => (query.get('tab') === 'manage' ? 1 : 0))), { initialValue: 0 });

  protected readonly subtitle = computed(() => {
    const tags = this.tags();
    if (!tags) return 'Only you';
    return tags.length
      ? `Only you · ${count(tags.length)} ${tags.length === 1 ? 'tag' : 'tags'} across sources, jobs and campaigns`
      : 'Only you · No tags yet';
  });

  constructor() {
    effect(() => {
      // A tagged source, job run or campaign changes the numbers.
      this.live.sources();
      this.live.jobs();
      this.live.campaigns();
      untracked(() => void this.load());
    });
  }

  protected show(tab: number): void {
    void this.router.navigate([], { relativeTo: this.route, queryParams: { tab: tab === 1 ? 'manage' : null }, queryParamsHandling: 'merge' });
  }

  protected openDialog(tag: TagDto | null): void {
    this.opener = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    this.editing.set(tag);
    this.dialogOpen.set(true);
  }

  protected saved(saved: SavedTag): void {
    this.tags.update((tags) => {
      if (!tags) return tags;
      return saved.created ? [...tags, saved.tag] : tags.map((t) => (t.id === saved.tag.id ? saved.tag : t));
    });
    this.toasts.show(`${saved.created ? 'Created' : 'Saved'} “${saved.tag.name}”.`);
    // The control that opened the dialog may be gone: the first tag replaces "No tags yet".
    setTimeout(() => (this.opener?.isConnected ? this.opener : this.newTag()?.nativeElement)?.focus());
    void this.load();
  }

  /** A record's tags changed in Find by tag: the tags are read again for their use and for a tag that was made. */
  protected refresh(): void {
    void this.load();
  }

  protected openMerge(tag: TagDto): void {
    this.leave(tag);
    this.mergeOpen.set(true);
  }

  protected openDelete(tag: TagDto): void {
    this.leave(tag);
    this.deleteOpen.set(true);
  }

  protected merged({ from, into }: MergedTags): void {
    // Before the tags change: a search that names a tag that is gone would drop it.
    this.finder.filter.update((filter) => swapped(filter, from.id, into.id));
    this.tags.update((tags) => tags?.filter((t) => t.id !== from.id).map((t) => (t.id === into.id ? into : t)) ?? tags);
    this.toasts.show(`Merged “${from.name}” into “${into.name}”.`);
    this.left();
  }

  protected removed(tag: TagDto): void {
    const filter = this.finder.filter();
    const searched = filter.has.includes(tag.id) || filter.not.includes(tag.id);
    if (searched) this.finder.setFilter(drop(filter, tag.id));
    this.tags.update((tags) => tags?.filter((t) => t.id !== tag.id) ?? tags);
    this.toasts.show(`Deleted “${tag.name}”. Every record was kept.${searched ? ' It left your search in Find by tag.' : ''}`);
    this.left();
  }

  private leave(tag: TagDto): void {
    this.leavingRow = this.manage()?.indexOf(tag) ?? 0;
    this.leaving.set(tag);
  }

  /** A row is gone: the focus goes to the row now in its place, or to New tag when none is left. */
  private left(): void {
    const row = this.leavingRow;
    setTimeout(() => {
      if (!this.manage()?.focusRow(row)) this.newTag()?.nativeElement.focus();
    });
    void this.load();
  }

  protected tryAgain(): void {
    this.failed.set(false);
    this.tags.set(null);
    void this.load();
  }

  private async load(): Promise<void> {
    const request = ++this.request;
    try {
      const tags = await this.api.list();
      if (request !== this.request) return;
      this.tags.set(tags);
      this.failed.set(false);
    } catch {
      if (request === this.request && !this.tags()) this.failed.set(true);
    }
  }
}
