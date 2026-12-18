import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { filter, map } from 'rxjs';
import { LiveUpdates, SourcePageDto, SourceQuery, SourcesApi, SourceTab, SourceType } from '@fonti/api';
import {
  AttentionItem,
  ButtonDirective,
  ButtonLinkDirective,
  EmptyState,
  FilterMenu,
  FilterMenus,
  Icon,
  PageHeader,
  Pagination,
  Skeleton,
  SourceAttention,
  SourceList,
  SourceRow,
  count,
  plural,
} from '@fonti/components';
import { PAGE_SIZE, TABS, TYPE_NAMES, inARow, row } from './words';

/**
 * The sources by tab, searched by name or address, 50 to a page, with what needs the owner; a
 * source opens in a drawer over the list (L2-055, L2-035). The tab, search, page and open source
 * live in the address, so a link or a reload shows the same.
 */
@Component({
  selector: 'fn-sources-page',
  imports: [
    ButtonDirective,
    ButtonLinkDirective,
    EmptyState,
    FilterMenus,
    Icon,
    PageHeader,
    Pagination,
    Skeleton,
    SourceAttention,
    SourceList,
    RouterOutlet,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './sources-page.html',
})
export class SourcesPage {
  private readonly api = inject(SourcesApi);
  private readonly live = inject(LiveUpdates);
  private readonly router = inject(Router);

  private readonly route = inject(ActivatedRoute);

  /** From the address: ?tab=&search=&page=&type=&topic=&category=. */
  readonly tab = input<string>();
  readonly search = input<string>();
  readonly page = input<string>();
  readonly type = input<string>();
  readonly topic = input<string>();
  readonly category = input<string>();

  /** The source open in the drawer, from /sources/:id. */
  protected readonly opened = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map(() => this.openedId()),
    ),
    { initialValue: this.openedId() },
  );

  protected readonly list = signal<SourcePageDto | null>(null);
  protected readonly failed = signal(false);
  private request = 0;

  protected readonly current = computed<SourceTab>(() => TABS.find((t) => t.tab === this.tab())?.tab ?? 'all');
  protected readonly label = computed(() => TABS.find((t) => t.tab === this.current())!.label);
  protected readonly pageNumber = computed(() => Math.max(1, Number(this.page()) || 1));
  protected readonly query = computed(() => this.search() ?? '');
  /** The filter menus' choices, '' for All (L2-055). */
  private readonly chosen = computed(() => ({
    type: (this.type() ?? '') as SourceType | '',
    topic: this.topic() ?? '',
    category: this.category() ?? '',
  }));
  protected readonly filtered = computed(() => Object.values(this.chosen()).some((value) => value !== ''));

  /** Type, Topic and Category, offering only what the catalog holds. */
  protected readonly menus = computed<FilterMenu[]>(() => {
    const choices = this.list()?.choices;
    const chosen = this.chosen();
    return [
      { key: 'type', label: 'Type', value: chosen.type, options: (choices?.types ?? []).map((t) => ({ value: t, label: TYPE_NAMES[t] })) },
      { key: 'topic', label: 'Topic', value: chosen.topic, options: (choices?.topics ?? []).map((t) => ({ value: t.slug, label: t.name })) },
      { key: 'category', label: 'Category', value: chosen.category, options: (choices?.categories ?? []).map((c) => ({ value: c, label: c })) },
    ];
  });

  protected readonly filters = computed(() => {
    const counts = this.list()?.counts;
    return counts ? TABS.map((t) => ({ label: t.label, count: counts[t.tab] })) : [];
  });

  protected readonly subtitle = computed(() => {
    const counts = this.list()?.counts;
    if (!counts) return '\u00a0';
    if (!counts.all) return 'No sources yet';
    return [
      plural(counts.all, 'source', 'sources'),
      `${count(counts.approved)} approved`,
      `${count(counts.review)} awaiting review`,
      `${count(counts.attention)} need attention`,
    ].join(' · ');
  });

  /** The tab, search and page, kept on the links that open a source so that closing it returns here. */
  private readonly kept = computed(() => {
    const params = new URLSearchParams();
    if (this.current() !== 'all') params.set('tab', this.current());
    if (this.query()) params.set('search', this.query());
    if (this.pageNumber() > 1) params.set('page', String(this.pageNumber()));
    for (const [key, value] of Object.entries(this.chosen())) if (value) params.set(key, value);
    const query = params.toString();
    return query ? `?${query}` : '';
  });

  protected readonly rows = computed<SourceRow[]>(() =>
    (this.list()?.rows ?? []).map((line) => ({ ...row(line), href: `/sources/${line.id}${this.kept()}` })),
  );

  protected readonly needsYou = computed<AttentionItem[]>(() => {
    const list = this.list();
    if (!list) return [];
    const items: AttentionItem[] = list.needAttention.map((line) => ({
      id: line.id,
      name: line.name,
      href: `/sources/${line.id}`,
      reason: line.attention ?? '',
      count: inARow(line),
      action: 'Open',
    }));
    if (list.counts.review) {
      items.push({
        id: 'review',
        name: `${plural(list.counts.review, 'source', 'sources')} awaiting review`,
        href: '/sources?tab=review',
        reason: 'They didn’t pass every automatic approval rule',
        action: 'Review',
      });
    }
    return items;
  });

  protected readonly showing = computed(() => {
    const list = this.list();
    if (!list || !list.matching) return '';
    const first = (list.page - 1) * PAGE_SIZE + 1;
    const last = first + list.rows.length - 1;
    return `Showing ${count(first)}–${count(last)} of ${count(list.matching)}`;
  });

  constructor() {
    // Reload when the address changes, and when the live stream says a source or a job changed.
    effect(() => {
      const query = { tab: this.current(), search: this.query(), page: this.pageNumber(), ...this.chosen() };
      this.live.sources();
      this.live.jobs();
      untracked(() => void this.load(query));
    });
  }

  protected chooseTab(label: string): void {
    const tab = TABS.find((t) => t.label === label)?.tab ?? 'all';
    this.go({ tab: tab === 'all' ? null : tab, page: null });
  }

  protected find(search: string): void {
    this.go({ search: search || null, page: null }, true);
  }

  protected choose(menu: { key: string; value: string }): void {
    this.go({ [menu.key]: menu.value || null, page: null });
  }

  protected clearFilters(): void {
    this.go({ type: null, topic: null, category: null, page: null });
  }

  protected toPage(page: number): void {
    this.go({ page: page > 1 ? page : null });
  }

  protected open(item: { href: string }): void {
    void this.router.navigateByUrl(item.href);
  }

  protected openRow(source: SourceRow): void {
    void this.router.navigate(['/sources', source.id], { queryParamsHandling: 'preserve' });
  }

  protected retry(): void {
    this.list.set(null);
    this.failed.set(false);
    void this.load({ tab: this.current(), search: this.query(), page: this.pageNumber(), ...this.chosen() });
  }

  private openedId(): string | null {
    return this.route.snapshot.firstChild?.paramMap.get('id') ?? null;
  }

  private go(queryParams: Record<string, string | number | null>, replaceUrl = false): void {
    void this.router.navigate([], { queryParams, queryParamsHandling: 'merge', replaceUrl });
  }

  private async load(query: SourceQuery): Promise<void> {
    const request = ++this.request;
    try {
      const list = await this.api.list(query);
      if (request !== this.request) return;
      this.list.set(list);
      this.failed.set(false);
    } catch {
      if (request === this.request) this.failed.set(true);
    }
  }
}
