import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, ElementRef, Injector, afterNextRender, computed, effect, inject, input, output, signal, untracked, viewChild, viewChildren } from '@angular/core';
import { LiveUpdates, type QueryRefusal, SearchFailed, TAGGED_KINDS, type TagDto, TaggedApi, type TaggedKind, type TaggedPageDto, type TaggedRecordDto, type TaggedSearch, type TaggedTagDto } from '@fonti/api';
import { ButtonDirective, ButtonLinkDirective, EmptyState, Icon, type IconName, Pagination, Skeleton, TagPill, count, plural } from '@fonti/components';
import { FinderState } from './finder-state';
import { QueryEditor } from './query-editor';
import { RecordList } from './record-list';
import { RecordTagsEditor } from './record-tags-editor';
import { type TagFilter, expression, keep, need, queryLine, querySummary, summary, tagNames } from './tag-filter';
import { TagPicker, used } from './tag-picker';

const PAGE_SIZE = 50;
/** The most tags Popular offers. */
const POPULAR = 6;

const KINDS: readonly { kind: TaggedKind; label: string; icon: IconName; of: (page: TaggedPageDto) => number }[] = [
  { kind: 'source', label: 'Sources', icon: 'sources', of: (page) => page.sources },
  { kind: 'job', label: 'Jobs', icon: 'jobs', of: (page) => page.jobs },
  { kind: 'campaign', label: 'Campaigns', icon: 'campaigns', of: (page) => page.campaigns },
];

/** What tells one record from every other: its kind and its ID. */
const key = (record: Pick<TaggedRecordDto, 'kind' | 'id'>) => `${record.kind} ${record.id}`;

/**
 * The first tab of the Tags screen (L2-079): finds sources, job runs and campaigns by the tags
 * they must have and the tags to leave out. What is searched for is in `FinderState`; this shows
 * it, asks Fonti again whenever it, a tag or the catalog changes, and tells the result's states apart.
 *
 * Edit as query puts the query editor in place of the tag picker (L2-081). Fonti reads the query:
 * one it refuses hides the last result until the next one is read.
 *
 * Each row has Edit tags (L2-080). The row whose editor is open is held: it stays in the list even
 * when a newer result no longer has it, and leaves when the editor closes.
 */
@Component({
  selector: 'fn-find-by-tag',
  imports: [ButtonDirective, ButtonLinkDirective, EmptyState, Icon, NgTemplateOutlet, Pagination, QueryEditor, RecordList, RecordTagsEditor, Skeleton, TagPicker, TagPill],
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
  private readonly injector = inject(Injector);
  protected readonly state = inject(FinderState);

  /** Every tag, or null while they load. A tag that is no longer among them leaves the search. */
  readonly tags = input.required<readonly TagDto[] | null>();
  /** A record's tags were changed here, so every tag's use may have changed. */
  readonly tagsChanged = output<void>();

  /** The last answer, or null before the first. It stays while a newer one is on its way. */
  protected readonly answer = signal<TaggedPageDto | null>(null);
  /** Why there is no result: Fonti did not answer, or the search failed. */
  /** The search that `answer` answers: what the result says of itself follows it, not a search still on its way. */
  private readonly answered = signal<TaggedSearch | null>(null);
  protected readonly failure = signal<'offline' | 'error' | null>(null);
  /** Why Fonti could not read the query that was last sent. */
  private readonly refused = signal<QueryRefusal | null>(null);
  protected readonly busy = signal(false);
  private readonly queryEditor = viewChild(QueryEditor);
  private readonly editAsQuery = viewChild<ElementRef<HTMLButtonElement>>('editAsQuery');
  private readonly textBox = viewChild<ElementRef<HTMLInputElement>>('textBox');
  private readonly editors = viewChildren(RecordTagsEditor);
  /** The record whose editor is open. */
  protected readonly editing = signal<string | null>(null);
  /** That record as it was last confirmed, and its place in the list. */
  private readonly held = signal<{ record: TaggedRecordDto; index: number } | null>(null);
  /** The title of the record that left the result when its editor closed. */
  protected readonly left = signal<string | null>(null);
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
  /** The picker's search read as a query, once the tags' names are known. */
  protected readonly line = computed(() => (this.tags() ? queryLine(this.state.filter(), this.name) : ''));
  /** What is wrong with the query in the editor. A refusal says nothing of the picker's search. */
  protected readonly wrong = computed(() => (this.state.query() === null ? null : this.refused()));
  protected readonly kinds = computed(() => {
    const [answer, on, wrong] = [this.answer(), this.state.kinds(), this.wrong()];
    // A query that cannot be read finds nothing.
    const records = (of: (page: TaggedPageDto) => number) => (wrong ? '0' : answer ? count(of(answer)) : '–');
    return KINDS.map(({ kind, label, icon, of }) => ({ kind, label, icon, on: on.includes(kind), records: records(of) }));
  });
  /** How many records are listed over all the pages: none when every record type is switched off. */
  protected readonly matching = computed(() => (this.answered()?.kinds.length ? (this.answer()?.matching ?? 0) : 0));
  protected readonly summary = computed(() => {
    const search = this.answered();
    if (!search) return '';
    if (search.query !== null) return querySummary(this.matching(), search.text, search.kinds);
    return this.tags() ? summary(this.matching(), search, search.text, search.kinds, this.name) : plural(this.matching(), 'record', 'records');
  });
  /** The tags and the text the listed rows were found by. A query asks for no tag by its pill. */
  protected readonly foundBy = computed(() => {
    const search = this.answered();
    return { has: search && search.query === null ? search.has : [], text: search?.text ?? '', typed: !!search && search.query !== null };
  });
  /** No record of any kind holds every needed tag, so any of them may still find some. */
  protected readonly noneHasAll = computed(() => {
    const [answer, search] = [this.answer(), this.answered()];
    return !!answer && !!search && answer.sources + answer.jobs + answer.campaigns === 0 && search.query === null && !search.any && search.has.length > 1 && !search.text;
  });
  protected readonly together = computed(() => tagNames(this.answered()?.has ?? [], 'and', this.name));
  protected readonly showing = computed(() => {
    const answer = this.answer();
    if (!answer || answer.pages < 2) return '';
    const first = (answer.page - 1) * PAGE_SIZE + 1;
    return `Showing ${count(first)}–${count(first + answer.rows.length - 1)} of ${count(answer.matching)}`;
  });

  /** The rows of the result, with the held row kept in its place when the result no longer has it. */
  protected readonly rows = computed(() => {
    const [answer, held] = [this.answer(), this.held()];
    if (!answer) return [];
    if (!held || answer.rows.some((row) => key(row) === key(held.record))) return answer.rows;
    return [...answer.rows.slice(0, held.index), held.record, ...answer.rows.slice(held.index)];
  });
  /** The held record no longer matches the search. */
  protected readonly leaving = computed(() => {
    const [answer, held] = [this.answer(), this.held()];
    return !!answer && !!held && !answer.rows.some((row) => key(row) === key(held.record));
  });

  protected readonly placeholders = [1, 2, 3, 4, 5];
  protected readonly key = key;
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
      // What is said of the last search is not said of the next.
      this.state.search();
      untracked(() => this.left.set(null));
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

  /** Puts the query editor in place of the picker, holding the picker's search as a query. */
  protected openQuery(): void {
    this.state.setQuery(expression(this.state.filter(), this.name));
    afterNextRender(() => this.queryEditor()?.focus(), { injector: this.injector });
  }

  /** Brings the picker back. Its search was never changed by what was typed. */
  protected closeQuery(): void {
    this.state.setQuery(null);
    afterNextRender(() => this.editAsQuery()?.nativeElement.focus(), { injector: this.injector });
  }

  protected typed(event: Event): void {
    this.state.setText((event.target as HTMLInputElement).value);
  }

  protected clearText(): void {
    this.state.setText('');
    this.textBox()?.nativeElement.focus();
  }

  /** Opens the record's editor, which closes any other, or closes it. */
  protected edit(record: TaggedRecordDto, open: boolean): void {
    if (!open) {
      if (this.editing() === key(record)) this.editing.set(null);
      return;
    }
    this.release();
    this.held.set({ record, index: this.rows().findIndex((row) => key(row) === key(record)) });
    this.editing.set(key(record));
  }

  /** Fonti kept a change to the record's tags: the row shows them, and the search and the tags are read again. */
  protected retagged(record: TaggedRecordDto, tags: TaggedTagDto[]): void {
    const same = (row: TaggedRecordDto) => key(row) === key(record);
    this.answer.update((answer) => answer && { ...answer, rows: answer.rows.map((row) => (same(row) ? { ...row, tags } : row)) });
    this.held.update((held) => (held && same(held.record) ? { ...held, record: { ...held.record, tags } } : held));
    this.tagsChanged.emit();
    void this.load(this.state.search());
  }

  /** The record's editor is shut and has nothing left to save. */
  protected closed(record: TaggedRecordDto): void {
    if (this.editing() === key(record)) this.editing.set(null);
    const held = this.held();
    if (held && key(held.record) === key(record)) this.release();
  }

  /** Lets the held row go. If the result no longer has it, it leaves the list, and a line says so. */
  private release(): void {
    const held = this.held();
    if (!held) return;
    const [rows, gone] = [this.rows(), this.leaving()];
    this.held.set(null);
    if (!gone) return;
    this.left.set(held.record.title);
    // The focus was on the row that left: it goes to the next row, or the one before, or the search.
    const editor = (record?: TaggedRecordDto) => record && this.editors().find((each) => key(each.record()) === key(record));
    if (!editor(held.record)?.hasFocus()) return;
    const at = rows.findIndex((row) => key(row) === key(held.record));
    const next = editor(rows[at + 1]) ?? editor(rows[at - 1]);
    if (next) next.focusTrigger();
    else this.textBox()?.nativeElement.focus();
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
      this.refused.set(null);
      if (search.kinds.length && answer.page !== search.page) {
        // The page asked for is past the last one: Fonti answered with the last, which is not asked for again.
        this.asked = this.asked.replace(JSON.stringify(search), JSON.stringify({ ...search, page: answer.page }));
        this.state.page.set(answer.page);
      }
    } catch (problem) {
      if (request !== this.request) return;
      const refused = problem instanceof SearchFailed && search.query !== null ? problem.refused : null;
      this.refused.set(refused);
      this.failure.set(refused ? null : problem instanceof SearchFailed && problem.offline ? 'offline' : 'error');
    } finally {
      if (request === this.request) this.busy.set(false);
    }
  }
}
