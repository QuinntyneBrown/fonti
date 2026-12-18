import { Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, ParamMap, Router } from '@angular/router';
import { TAGGED_KINDS, type TaggedKind, type TaggedSearch } from '@fonti/api';
import { NO_TAGS, type TagFilter } from './tag-filter';

const listed = (value: string | null) => (value ? value.split(',').filter(Boolean) : []);
const same = (a: unknown, b: unknown) => JSON.stringify(a) === JSON.stringify(b);

/**
 * What Find by tag is searching for (L2-079): the tags, the text, the record types and the page.
 * It is kept in the address as `has`, `not`, `match=any`, `q`, `kinds`, `page` and `query`, so
 * that it survives opening a record, coming back and loading the page again. The Tags page provides it.
 *
 * The tag picker changes `filter`. A typed query (L2-081) is `query`, and it never changes `filter`:
 * the picker's search waits beside it, and is what the search goes back to when the query is closed.
 */
@Injectable()
export class FinderState {
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly filter = signal<TagFilter>(NO_TAGS, { equal: same });
  /** The search as a typed query, or null while the tag picker says what to search for. */
  readonly query = signal<string | null>(null);
  readonly text = signal('');
  /** The record types that are listed. */
  readonly kinds = signal<readonly TaggedKind[]>(TAGGED_KINDS, { equal: same });
  readonly page = signal(1);

  /** What to ask Fonti. It changes only when the question does: not for a space typed after the text. */
  readonly search = computed<TaggedSearch>(
    () => ({ ...this.filter(), query: this.query()?.trimEnd() ?? null, text: this.text().trim(), kinds: this.kinds(), page: this.page() }),
    { equal: same },
  );

  /** The address's parameters for this search. Null removes one. */
  private readonly params = computed<Record<string, string | null>>(() => {
    const [filter, kinds] = [this.filter(), this.kinds()];
    return {
      has: filter.has.join(',') || null,
      not: filter.not.join(',') || null,
      match: filter.any ? 'any' : null,
      q: this.text() || null,
      kinds: kinds.length === TAGGED_KINDS.length ? null : kinds.join(',') || 'none',
      page: this.page() > 1 ? String(this.page()) : null,
      query: this.query(),
    };
  });
  /** Changes of the address that this made and that have not arrived yet: they are not read back. */
  private writing = 0;

  constructor() {
    this.route.queryParamMap.pipe(takeUntilDestroyed()).subscribe((query) => {
      if (!this.writing) this.read(query);
    });
    effect(() => {
      const params = this.params();
      untracked(() => this.write(params));
    });
  }

  /** A new search starts on its first page. */
  setFilter(filter: TagFilter): void {
    this.filter.set(filter);
    this.page.set(1);
  }

  /** Searches by a typed query, or by the tag picker again when it is null. */
  setQuery(query: string | null): void {
    this.query.set(query);
    this.page.set(1);
  }

  setText(text: string): void {
    this.text.set(text);
    this.page.set(1);
  }

  /** Lists a record type, or stops listing it. */
  toggle(kind: TaggedKind): void {
    const kinds = this.kinds();
    this.kinds.set(TAGGED_KINDS.filter((k) => (k === kind ? !kinds.includes(k) : kinds.includes(k))));
    this.page.set(1);
  }

  private read(query: ParamMap): void {
    this.filter.set({ has: listed(query.get('has')), not: listed(query.get('not')), any: query.get('match') === 'any' });
    this.query.set(query.get('query'));
    this.text.set(query.get('q') ?? '');
    const kinds = query.get('kinds');
    this.kinds.set(kinds === null ? TAGGED_KINDS : TAGGED_KINDS.filter((kind) => listed(kinds).includes(kind)));
    this.page.set(Math.max(1, Math.floor(Number(query.get('page'))) || 1));
  }

  private write(params: Record<string, string | null>): void {
    const now = this.route.snapshot.queryParamMap;
    if (Object.entries(params).every(([name, value]) => now.get(name) === value)) return;
    this.writing++;
    // The search replaces the address rather than adding to the history: Back leaves the screen.
    void this.router
      .navigate([], { relativeTo: this.route, queryParams: params, queryParamsHandling: 'merge', replaceUrl: true })
      .finally(() => this.writing--);
  }
}
