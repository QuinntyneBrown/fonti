import { ChangeDetectionStrategy, Component, ElementRef, computed, effect, inject, input, signal, untracked, viewChild } from '@angular/core';
import { LiveUpdates, SearchFailed, TAGGED_KINDS, type TagDto, TaggedApi, type TaggedKind, type TaggedPageDto, type TaggedSearch } from '@fonti/api';
import { ButtonDirective, ButtonLinkDirective, EmptyState, Icon, type IconName, Pagination, Skeleton, TagPill, count, plural } from '@fonti/components';
import { FinderState } from './finder-state';
import { RecordList } from './record-list';
import { type TagFilter, keep, need, queryLine, summary, tagNames } from './tag-filter';
import { TagPicker, used } from './tag-picker';

const PAGE_SIZE = 50;
/** The most tags Popular offers. */
const POPULAR = 6;

const KINDS: readonly { kind: TaggedKind; label: string; icon: IconName; of: (page: TaggedPageDto) => number }[] = [
  { kind: 'source', label: 'Sources', icon: 'sources', of: (page) => page.sources },
  { kind: 'job', label: 'Jobs', icon: 'jobs', of: (page) => page.jobs },
  { kind: 'campaign', label: 'Campaigns', icon: 'campaigns', of: (page) => page.campaigns },
];

/**
 * The first tab of the Tags screen (L2-079): finds sources, job runs and campaigns by the tags
 * they must have and the tags to leave out. What is searched for is in `FinderState`; this shows
 * it, asks Fonti again whenever it, a tag or the catalog changes, and tells the result's states apart.
 */
@Component({
  selector: 'fn-find-by-tag',
  imports: [ButtonDirective, ButtonLinkDirective, EmptyState, Icon, Pagination, RecordList, Skeleton, TagPicker, TagPill],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './find-by-tag.html',
  styles: `
    :host {
      display: block;
    }
    nav {
      margin-top: var(--space-4);
    }
  `,
})
export class FindByTag {
  private readonly api = inject(TaggedApi);
  private readonly live = inject(LiveUpdates);
  protected readonly state = inject(FinderState);

  /** Every tag, or null while they load. A tag that is no longer among them leaves the search. */
  readonly tags = input.required<readonly TagDto[] | null>();

  /** The last answer, or null before the first. It stays while a newer one is on its way. */
  protected readonly answer = signal<TaggedPageDto | null>(null);
  /** Why there is no result: Fonti did not answer, or the search failed. */
  /** The search that `answer` answers: what the result says of itself follows it, not a search still on its way. */
  private readonly answered = signal<TaggedSearch | null>(null);
  protected readonly failure = signal<'offline' | 'error' | null>(null);
  protected readonly busy = signal(false);
  private readonly textBox = viewChild<ElementRef<HTMLInputElement>>('textBox');
  private request = 0;
  /** What the last request asked, and the tags as they were then. */
  private asked = '';
  private marks: string | null = null;

  private readonly names = computed(() => new Map((this.tags() ?? []).map((tag) => [tag.id, tag.name])));
  private readonly name = (id: string) => this.names().get(id) ?? id;
  /** What a result shows of a tag: a renamed or recoloured tag changes the rows. */
  private readonly tagMarks = computed(() => this.tags()?.map((tag) => `${tag.id} ${tag.name} ${tag.colour}`).join('\n') ?? null);

  protected readonly popular = computed(() => {
    const filter = this.state.filter();
    return (this.tags() ?? [])
      .filter((tag) => used(tag) > 0 && !filter.has.includes(tag.id) && !filter.not.includes(tag.id))
      .sort((a, b) => used(b) - used(a) || a.name.localeCompare(b.name, undefined, { sensitivity: 'base' }))
      .slice(0, POPULAR);
  });
  /** The search as a query, once the tags' names are known. */
  protected readonly query = computed(() => (this.tags() ? queryLine(this.state.filter(), this.name) : ''));
  protected readonly kinds = computed(() => {
    const [answer, on] = [this.answer(), this.state.kinds()];
    return KINDS.map(({ kind, label, icon, of }) => ({ kind, label, icon, on: on.includes(kind), records: answer ? count(of(answer)) : '–' }));
  });
  /** How many records are listed over all the pages: none when every record type is switched off. */
  protected readonly matching = computed(() => (this.answered()?.kinds.length ? (this.answer()?.matching ?? 0) : 0));
  protected readonly summary = computed(() => {
    const search = this.answered();
    if (!search) return '';
    return this.tags() ? summary(this.matching(), search, search.text, search.kinds, this.name) : plural(this.matching(), 'record', 'records');
  });
  /** The tags and the text the listed rows were found by. */
  protected readonly foundBy = computed(() => ({ has: this.answered()?.has ?? [], text: this.answered()?.text ?? '' }));
  /** No record of any kind holds every needed tag, so any of them may still find some. */
  protected readonly noneHasAll = computed(() => {
    const [answer, search] = [this.answer(), this.answered()];
    return !!answer && !!search && answer.sources + answer.jobs + answer.campaigns === 0 && !search.any && search.has.length > 1 && !search.text;
  });
  protected readonly together = computed(() => tagNames(this.answered()?.has ?? [], 'and', this.name));
  protected readonly showing = computed(() => {
    const answer = this.answer();
    if (!answer || answer.pages < 2) return '';
    const first = (answer.page - 1) * PAGE_SIZE + 1;
    return `Showing ${count(first)}–${count(first + answer.rows.length - 1)} of ${count(answer.matching)}`;
  });

  protected readonly placeholders = [1, 2, 3, 4, 5];
  protected readonly plural = plural;
  protected readonly used = used;

  constructor() {
    effect(() => {
      const tags = this.tags();
      if (!tags) return;
      const known = new Set(tags.map((tag) => tag.id));
      untracked(() => this.state.filter.update((filter) => keep(filter, (id) => known.has(id))));
    });
    effect(() => {
      const search = this.state.search();
      // A source, a job run or a campaign that changed may have joined or left the result.
      const asked = JSON.stringify([search, this.live.sources(), this.live.jobs(), this.live.campaigns()]);
      const marks = this.tagMarks();
      untracked(() => {
        const tagChanged = this.marks !== null && marks !== null && marks !== this.marks;
        this.marks = marks ?? this.marks;
        if (asked === this.asked && !tagChanged) return;
        this.asked = asked;
        void this.load(search);
      });
    });
  }

  protected changed(filter: TagFilter): void {
    this.state.setFilter(filter);
  }

  protected add(tag: TagDto): void {
    this.state.setFilter(need(this.state.filter(), tag.id));
  }

  protected match(any: boolean): void {
    this.state.setFilter({ ...this.state.filter(), any });
  }

  protected typed(event: Event): void {
    this.state.setText((event.target as HTMLInputElement).value);
  }

  protected clearText(): void {
    this.state.setText('');
    this.textBox()?.nativeElement.focus();
  }

  protected tryAgain(): void {
    this.failure.set(null);
    this.answer.set(null);
    void this.load(this.state.search());
  }

  private async load(search: TaggedSearch): Promise<void> {
    const request = ++this.request;
    this.busy.set(true);
    try {
      // With every record type off nothing is listed, but the three numbers are still wanted.
      const answer = await this.api.find(search.kinds.length ? search : { ...search, kinds: TAGGED_KINDS, page: 1 });
      // A newer search has overtaken this one.
      if (request !== this.request) return;
      this.answer.set(answer);
      this.answered.set(search);
      this.failure.set(null);
      if (search.kinds.length && answer.page !== search.page) {
        // The page asked for is past the last one: Fonti answered with the last, which is not asked for again.
        this.asked = this.asked.replace(JSON.stringify(search), JSON.stringify({ ...search, page: answer.page }));
        this.state.page.set(answer.page);
      }
    } catch (problem) {
      if (request !== this.request) return;
      this.failure.set(problem instanceof SearchFailed && problem.offline ? 'offline' : 'error');
    } finally {
      if (request === this.request) this.busy.set(false);
    }
  }
}
