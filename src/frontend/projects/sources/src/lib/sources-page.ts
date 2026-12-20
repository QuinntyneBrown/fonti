import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, effect, inject, signal, untracked, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, NavigationEnd, ParamMap, Router, RouterOutlet } from '@angular/router';
import { filter, map } from 'rxjs';
import {
  ActionRefused,
  BulkActionName,
  BulkFailureDto,
  BulkResultDto,
  BulkTarget,
  BulkUndoDto,
  CollectionDto,
  LiveUpdates,
  SourceGroupDto,
  SourceOverviewDto,
  SourcePageDto,
  SourceQuery,
  SourcesApi,
  SourceTab,
  SourceType,
  ViewDto,
  TAG_NAME_RULE,
  AgentActivity,
} from '@fonti/api';
import {
  AttentionItem,
  ButtonDirective,
  ButtonLinkDirective,
  Dialog,
  EmptyState,
  FilterMenu,
  FilterMenus,
  Icon,
  Menu,
  MenuItem,
  PageHeader,
  Pagination,
  Skeleton,
  SourceAttention,
  SourceField,
  SourceList,
  SourceRow,
  TextField,
  Toasts,
  count,
  plural,
  AgentBanner,
} from '@fonti/components';
import { CHIP_KEYS, Choice, FILTER_FIELDS, FILTER_PARAMS, RANGES, VISIBILITY, describe, marks, valueLabel } from './filters';
import { SourceResults } from './results';
import { PAGE_SIZE, TABS, TYPE_NAMES, inARow, row } from './words';

/** The address keys the screen reads itself; every other key is a filter, range or sort sent as it is. */
const OWN_KEYS = ['tab', 'search', 'page', 'type', 'topic', 'category', 'group', 'then'];
const LAST_VISIT = 'fonti.sources.lastVisit';
const FIELDS_KEY = 'fonti.sources.fields';
const DENSITY_KEY = 'fonti.sources.density';
const RECENT_KEY = 'fonti.sources.recentSearches';
/** More than this many sources, and an action asks first (L2-070). */
const ASK_ABOVE = 50;
const UNDO_MS = 30_000;

export const GROUPS: Choice[] = [
  { value: '', label: 'No grouping' },
  { value: 'state', label: 'Review state' },
  { value: 'type', label: 'Type' },
  { value: 'health', label: 'Health' },
  { value: 'visibility', label: 'Visibility' },
  { value: 'topic', label: 'Topic' },
  { value: 'domain', label: 'Domain' },
  { value: 'tag', label: 'Tag' },
  { value: 'collection', label: 'Collection' },
  { value: 'rating', label: 'Rating' },
];

export const SORTS: Choice[] = [
  { value: '', label: 'Order found' },
  { value: '-found', label: 'Found, newest first' },
  { value: 'name', label: 'Name, A–Z' },
  { value: '-name', label: 'Name, Z–A' },
  { value: '-score', label: 'Score, high first' },
  { value: 'score', label: 'Score, low first' },
  { value: '-rating', label: 'Rating, high first' },
  { value: '-ran', label: 'Last run, newest first' },
  { value: 'ran', label: 'Last run, oldest first' },
  { value: '-failures', label: 'Failures in a row, most first' },
  { value: '-events', label: 'Events written, most first' },
];

export const FIELDS: { value: SourceField; label: string }[] = [
  { value: 'score', label: 'Score' },
  { value: 'visibility', label: 'Visibility' },
  { value: 'tags', label: 'Tags' },
];

/** The actions that name a tag or a collection, which is said as the owner wrote it (L2-063). */
const NAMED: readonly BulkActionName[] = ['tag', 'untag', 'collect', 'uncollect'];

/** What an action is said to set: a name as it was written, anything else in lower case. */
function said(pending: { action: BulkActionName; label: string }): string {
  return NAMED.includes(pending.action) ? pending.label : pending.label.toLowerCase();
}

/** What an action does, asked before and told after (L2-070). */
const PHRASES: Record<BulkActionName, { ask: (n: string, v: string) => string; done: (n: string, v: string) => string }> = {
  favourite: { ask: (n) => `Mark ${n} as favourite`, done: (n) => `Marked ${n} as favourite.` },
  unfavourite: { ask: (n) => `Remove ${n} from favourites`, done: (n) => `Removed ${n} from favourites.` },
  rate: { ask: (n, v) => `Rate ${n} ${v}`, done: (n, v) => `Rated ${n} ${v}.` },
  tag: { ask: (n, v) => `Tag ${n} #${v}`, done: (n, v) => `Tagged ${n} #${v}.` },
  untag: { ask: (n, v) => `Remove #${v} from ${n}`, done: (n, v) => `Removed #${v} from ${n}.` },
  note: { ask: (n) => `Write a note on ${n}`, done: (n) => `Wrote a note on ${n}.` },
  visibility: { ask: (n, v) => `Set ${n} to ${v}`, done: (n, v) => `Set ${n} to ${v}.` },
  collect: { ask: (n, v) => `Add ${n} to “${v}”`, done: (n, v) => `Added ${n} to “${v}”.` },
  uncollect: { ask: (n, v) => `Remove ${n} from “${v}”`, done: (n, v) => `Removed ${n} from “${v}”.` },
  flag: { ask: (n) => `Flag ${n} for troubleshooting`, done: (n) => `Flagged ${n} for troubleshooting.` },
  unflag: { ask: (n) => `Clear troubleshooting on ${n}`, done: (n) => `Cleared troubleshooting on ${n}.` },
  log: { ask: (n) => `Log a try on ${n}`, done: (n) => `Logged a try on ${n}.` },
  snooze: { ask: (n) => `Snooze ${n}`, done: (n) => `Snoozed ${n}.` },
  approve: { ask: (n) => `Approve ${n}`, done: (n) => `Approved ${n}.` },
  reject: { ask: (n) => `Reject ${n}`, done: (n) => `Rejected ${n}.` },
  retire: { ask: (n) => `Retire ${n}`, done: (n) => `Retired ${n}.` },
  run: { ask: (n) => `Run ${n} now`, done: (n) => `Queued ${n} to run.` },
};

/** The past tense of a partly failed action: "Rejected 1 of 2 sources." */
const PARTLY: Partial<Record<BulkActionName, string>> = { approve: 'Approved', reject: 'Rejected', retire: 'Retired', run: 'Queued' };

interface Pending {
  action: BulkActionName;
  value: string | null;
  /** How the value reads, such as a collection's name. */
  label: string;
  target: BulkTarget;
  count: number;
}

interface Failure {
  heading: string;
  failed: readonly BulkFailureDto[];
}

/** A group on screen, and the sources of an open one. */
interface OpenGroup {
  path: Record<string, string>;
  list: SourcePageDto | null;
}

/** Whether a key press belongs to a field, so no shortcut fires while typing (L2-076). */
function typing(target: EventTarget | null): boolean {
  return target instanceof HTMLElement && (target.isContentEditable || !!target.closest('input, textarea, select, [role=menu]'));
}

function stored<T>(key: string, fallback: T): T {
  try {
    const text = localStorage.getItem(key);
    return text === null ? fallback : (JSON.parse(text) as T);
  } catch {
    return fallback;
  }
}

/**
 * The catalog: searched, filtered, sorted and grouped by what the address holds, with the owner's
 * views and collections beside it, actions on many sources at once with Undo, drag and drop, and
 * shortcuts (L2-055, L2-063 to L2-076). A source opens in a drawer over the list.
 */
@Component({
  selector: 'fn-sources-page',
  imports: [
    AgentBanner,
    ButtonDirective,
    ButtonLinkDirective,
    Dialog,
    EmptyState,
    FilterMenus,
    Icon,
    Menu,
    NgTemplateOutlet,
    PageHeader,
    Pagination,
    Skeleton,
    SourceAttention,
    SourceList,
    RouterOutlet,
    TextField,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './sources-page.html',
  host: { '(document:keydown)': 'key($event)' },
})
export class SourcesPage {
  private readonly api = inject(SourcesApi);
  private readonly live = inject(LiveUpdates);
  /** The Claude Code agent's jobs, for the live job banner (L2-097). */
  protected readonly agent = inject(AgentActivity);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly toasts = inject(Toasts);
  private readonly listView = viewChild(SourceList);
  private readonly results = inject(SourceResults);

  protected readonly params = toSignal(this.route.queryParamMap, { initialValue: this.route.snapshot.queryParamMap });
  private readonly param = (key: string) => this.params().get(key) ?? '';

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
  protected readonly overview = signal<SourceOverviewDto | null>(null);
  protected readonly views = signal<ViewDto[]>([]);
  protected readonly collections = signal<CollectionDto[]>([]);
  protected readonly groups = signal<SourceGroupDto[] | null>(null);
  /** The open groups, by their path such as "visibility=private". */
  protected readonly openGroups = signal<Record<string, OpenGroup>>({});
  private request = 0;

  protected readonly selection = signal<readonly string[]>([]);
  /** Every source that matches is chosen, including those on other pages (L2-070). */
  protected readonly allMatching = signal(false);
  protected readonly focused = signal<string | null>(null);
  protected readonly moving = signal<readonly string[] | null>(null);
  protected readonly pending = signal<Pending | null>(null);
  protected readonly reason = signal('');
  protected readonly failure = signal<Failure | null>(null);
  protected readonly busy = signal(false);
  private undoToken = 0;

  protected readonly fields = signal<readonly SourceField[]>(stored(FIELDS_KEY, FIELDS.map((f) => f.value)));
  protected readonly dense = signal<boolean>(stored<string>(DENSITY_KEY, 'comfortable') === 'dense');
  protected readonly showFields = signal(false);
  protected readonly recent = signal<string[]>(stored(RECENT_KEY, []));
  private readonly lastVisit = localStorage.getItem(LAST_VISIT);

  // Dialogs.
  protected readonly addingFilter = signal(false);
  protected readonly newField = signal(FILTER_FIELDS[0].key);
  protected readonly newValue = signal('');
  protected readonly tagRule = TAG_NAME_RULE;
  protected readonly naming = signal<{ kind: 'view' | 'collection' | 'rename-view' | 'rename-collection' | 'tag'; id?: string } | null>(null);
  protected readonly name = signal('');
  protected readonly nameError = signal('');
  protected readonly deleting = signal<{ kind: 'view' | 'collection'; id: string; name: string } | null>(null);
  protected readonly exporting = signal(false);
  protected readonly includePrivate = signal(false);
  protected readonly helping = signal(false);
  /** The saved view the owner opened last, to say when the screen no longer shows it (L2-069). */
  protected readonly lastView = signal<ViewDto | null>(null);

  protected readonly current = computed<SourceTab>(() => TABS.find((t) => t.tab === this.param('tab'))?.tab ?? 'all');
  protected readonly label = computed(() => TABS.find((t) => t.tab === this.current())!.label);
  protected readonly pageNumber = computed(() => Math.max(1, Number(this.param('page')) || 1));
  protected readonly query = computed(() => this.param('search'));
  protected readonly group = computed(() => this.param('group'));
  protected readonly then = computed(() => this.param('then'));
  protected readonly sort = computed(() => this.param('sort'));
  protected readonly groupChoices = GROUPS;
  protected readonly sortChoices = SORTS;
  protected readonly fieldChoices = FIELDS;
  protected readonly filterFields = FILTER_FIELDS;

  /** The filter menus' choices, '' for All (L2-055). */
  private readonly chosen = computed(() => ({
    type: this.param('type') as SourceType | '',
    topic: this.param('topic'),
    category: this.param('category'),
  }));

  /** Filters, ranges and the sort, as the address holds them. */
  private readonly more = computed(() => {
    const params = this.params();
    const more: Record<string, string> = {};
    for (const key of params.keys) if (!OWN_KEYS.includes(key) && params.get(key)) more[key] = params.get(key)!;
    return more;
  });

  private readonly sourceQuery = computed<SourceQuery>(() => ({
    tab: this.current(),
    search: this.query(),
    page: this.pageNumber(),
    ...this.chosen(),
    more: this.more(),
  }));

  /** What the screen shows, as an address query: for views, bulk actions and exports. */
  protected readonly address = computed(() => this.addressOf(this.params(), ['page']));
  private readonly matchQuery = computed(() => this.addressOf(this.params(), ['page', 'group', 'then']));

  protected readonly filtered = computed(
    () => Object.values(this.chosen()).some((value) => value !== '') || Object.keys(this.more()).some((key) => key !== 'sort'),
  );

  protected readonly chips = computed(() => {
    const choices = this.list()?.choices;
    return Object.entries(this.more())
      .filter(([key]) => CHIP_KEYS.includes(key) || RANGES[key])
      .map(([key, value]) => ({
        key,
        text: describe(key, value, choices),
        negatable: !RANGES[key] && key !== 'changed' && value.split(',').every((v) => !v.startsWith('!')),
        value,
      }));
  });

  /** When nothing matches: each filter in use, how many it alone would match, and a way to remove it (L2-066). */
  protected readonly remedies = computed(() => {
    const counts = this.list()?.filterCounts;
    if (!counts) return [];
    const choices = this.list()?.choices;
    const params = this.params();
    return Object.entries(counts).map(([key, matches]) => ({
      key,
      text: (FILTER_PARAMS[key] ?? [key])
        .filter((param) => params.get(param) && (RANGES[param] || CHIP_KEYS.includes(param)))
        .map((param) => describe(param, params.get(param) ?? '', choices))
        .join(' and '),
      matches,
    }));
  });

  protected readonly addValues = computed(() => FILTER_FIELDS.find((f) => f.key === this.newField())?.values(this.list()?.choices) ?? []);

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

  /** The address, kept on the links that open a source so that closing it returns here. */
  private readonly kept = computed(() => {
    const query = this.addressOf(this.params(), []);
    return query ? `?${query}` : '';
  });

  protected readonly rows = computed<SourceRow[]>(() => this.rowsOf(this.list()));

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

  /** How many sources an action now would change. */
  protected readonly chosenCount = computed(() => (this.allMatching() ? (this.list()?.matching ?? 0) : this.selection().length));
  protected readonly canSelectAll = computed(() => {
    const list = this.list();
    return !!list && !this.allMatching() && list.matching > this.selection().length && list.rows.every((r) => this.selection().includes(r.id));
  });

  protected readonly compareHref = computed(() => {
    const ids = this.selection();
    return !this.allMatching() && ids.length >= 2 && ids.length <= 4 ? `/sources/compare?ids=${ids.join(',')}` : null;
  });

  protected readonly moveItems = computed<MenuItem[]>(() => [
    ...this.collections().map((c) => ({ id: `collect:${c.id}`, label: c.name })),
    ...VISIBILITY.map((v) => ({ id: `visibility:${v.value}`, label: `Make ${v.label.toLowerCase()}` })),
    { id: 'approve:', label: 'Approve' },
    { id: 'reject:', label: 'Reject' },
    { id: 'retire:', label: 'Retire' },
  ]);

  protected readonly visibilityItems: MenuItem[] = [
    { id: 'public', label: 'Public' },
    { id: 'private', label: 'Private · local use only, left out of exports' },
    { id: 'unknown', label: 'Not decided' },
  ];

  /** The tags a drag can drop on: the catalog's first 12 (L2-071). */
  protected readonly dropTags = computed(() => (this.list()?.choices.tags ?? []).slice(0, 12));

  protected readonly moreItems = computed<MenuItem[]>(() => [
    { id: 'export', label: 'Export…' },
    { id: 'unfavourite', label: 'Remove from favourites' },
    { id: 'unflag', label: 'Clear troubleshooting' },
    { id: 'untag', label: 'Remove a tag…' },
    ...this.collections().map((c) => ({ id: `uncollect:${c.id}`, label: `Remove from “${c.name}”` })),
  ]);

  protected readonly customViews = computed(() => this.views().filter((v) => !v.builtIn));

  /** The collection on screen, when it shows in the owner's order: one collection and no sort (L2-068). */
  protected readonly handOrdered = computed(() => {
    const id = this.param('collection');
    return id && !id.includes(',') && !id.startsWith('!') && !this.sort() && !this.group() ? id : null;
  });

  /** The saved view on screen has been changed (L2-069). */
  protected readonly viewChanged = computed(() => {
    const view = this.lastView();
    return !!view && !view.builtIn && view.query !== this.address();
  });

  constructor() {
    inject(DestroyRef).onDestroy(this.agent.watch());
    // Reload when the address changes, and when the live stream says a source or a job changed.
    effect(() => {
      const query = this.sourceQuery();
      const group = this.group();
      const then = this.then();
      this.live.sources();
      this.live.jobs();
      untracked(() => {
        void this.load(query);
        void this.loadGroups(query, group, then);
      });
    });
    effect(() => {
      this.live.sources();
      untracked(() => void this.loadSide());
    });
    // A new address is a new set of results: the selection of every match no longer holds.
    effect(() => {
      this.sourceQuery();
      untracked(() => this.allMatching.set(false));
    });
    // The drawer moves through what the list shows (L2-076).
    effect(() => {
      this.results.ids.set(this.rows().map((r) => r.id));
      this.results.query.set(this.addressOf(this.params(), []));
    });
    void this.loadOverview();
    localStorage.setItem(LAST_VISIT, new Date().toISOString());
  }

  // --- The list -------------------------------------------------------------------------------

  protected chooseTab(label: string): void {
    const tab = TABS.find((t) => t.label === label)?.tab ?? 'all';
    this.go({ tab: tab === 'all' ? null : tab, page: null });
  }

  protected find(search: string): void {
    this.go({ search: search || null, page: null }, true);
  }

  /** Keeps a search the owner ran among the last 10 (L2-065). */
  protected remember(): void {
    const search = this.query().trim();
    if (!search) return;
    this.recent.update((recent) => [search, ...recent.filter((s) => s !== search)].slice(0, 10));
    localStorage.setItem(RECENT_KEY, JSON.stringify(this.recent()));
  }

  protected forgetSearches(): void {
    this.recent.set([]);
    localStorage.removeItem(RECENT_KEY);
  }

  protected choose(menu: { key: string; value: string }): void {
    this.go({ [menu.key]: menu.value || null, page: null });
  }

  protected clearFilters(): void {
    const cleared: Record<string, null> = { type: null, topic: null, category: null, page: null };
    for (const key of Object.keys(this.more())) if (key !== 'sort') cleared[key] = null;
    this.go(cleared);
  }

  protected removeFilter(key: string): void {
    const keys = key === 'changed' || !RANGES[key] ? (FILTER_PARAMS[key] ?? [key]) : [key];
    this.go({ ...Object.fromEntries(keys.map((k) => [k, null])), page: null });
  }

  /** The address of the sources that changed one way since the last visit (L2-073). */
  protected changedSince(change: string): string {
    return `/sources?changed=${change}&since=${encodeURIComponent(this.lastVisit ?? '')}`;
  }

  /** Turns "is" into "is not" (L2-066). */
  protected negate(key: string, value: string): void {
    this.go({ [key]: value.split(',').map((v) => `!${v}`).join(','), page: null });
  }

  protected openAddFilter(): void {
    this.newField.set(FILTER_FIELDS[0].key);
    this.newValue.set('');
    this.addingFilter.set(true);
  }

  protected addFilter(): void {
    const value = this.newValue() || this.addValues()[0]?.value;
    if (!value) return;
    const existing = this.params().get(this.newField());
    const values = existing && !existing.includes('!') ? [...new Set([...existing.split(','), value])].join(',') : value;
    this.go({ [this.newField()]: values, page: null });
    this.addingFilter.set(false);
  }

  protected groupBy(group: string): void {
    this.openGroups.set({});
    this.go({ group: group || null, then: null, page: null });
  }

  protected thenBy(then: string): void {
    this.openGroups.set({});
    this.go({ then: then || null });
  }

  protected sortBy(sort: string): void {
    this.go({ sort: sort || null, page: null });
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
    void this.load(this.sourceQuery());
  }

  // --- Fields and density (L2-076) --------------------------------------------------------------

  protected setDense(dense: boolean): void {
    this.dense.set(dense);
    localStorage.setItem(DENSITY_KEY, JSON.stringify(dense ? 'dense' : 'comfortable'));
  }

  protected toggleField(field: SourceField): void {
    this.fields.update((fields) => (fields.includes(field) ? fields.filter((f) => f !== field) : [...fields, field]));
    localStorage.setItem(FIELDS_KEY, JSON.stringify(this.fields()));
  }

  // --- Groups (L2-067) --------------------------------------------------------------------------

  protected groupLabel(group: SourceGroupDto): string {
    const label = valueLabel(group.key, group.value, this.list()?.choices);
    if (group.key === 'collection') return this.list()?.choices.collections.find((c) => c.id === group.value)?.name ?? group.label;
    return label === group.value && group.key !== 'tag' ? group.label : label;
  }

  protected groupSummary(group: SourceGroupDto): string {
    return [
      plural(group.count, 'source', 'sources'),
      group.averageScore === null ? 'not scored' : `average score ${group.averageScore}`,
      group.attention ? `${group.attention} ${group.attention === 1 ? 'needs' : 'need'} attention` : '',
    ]
      .filter(Boolean)
      .join(' · ');
  }

  protected pathOf(parent: SourceGroupDto | null, group: SourceGroupDto): Record<string, string> {
    return parent ? { [parent.key]: parent.value, [group.key]: group.value } : { [group.key]: group.value };
  }

  protected pathKey(path: Record<string, string>): string {
    return new URLSearchParams(path).toString();
  }

  protected isOpen(path: Record<string, string>): boolean {
    return !!this.openGroups()[this.pathKey(path)];
  }

  protected async toggleGroup(path: Record<string, string>, page = 1): Promise<void> {
    const key = this.pathKey(path);
    if (this.openGroups()[key] && page === 1) {
      this.openGroups.update((groups) => Object.fromEntries(Object.entries(groups).filter(([path]) => path !== key)));
      return;
    }
    this.openGroups.update((groups) => ({ ...groups, [key]: { path, list: groups[key]?.list ?? null } }));
    const query = this.sourceQuery();
    const list = await this.api.list({ ...query, page, more: { ...query.more, ...path } }).catch(() => null);
    this.openGroups.update((groups) => (groups[key] ? { ...groups, [key]: { path, list } } : groups));
  }

  protected expandAll(open: boolean): void {
    if (!open) {
      this.openGroups.set({});
      return;
    }
    for (const group of this.groups() ?? []) {
      const path = { [group.key]: group.value };
      if (!this.isOpen(path)) void this.toggleGroup(path);
    }
  }

  protected groupRows(path: Record<string, string>): SourceRow[] {
    return this.rowsOf(this.openGroups()[this.pathKey(path)]?.list ?? null);
  }

  protected groupList(path: Record<string, string>): SourcePageDto | null {
    return this.openGroups()[this.pathKey(path)]?.list ?? null;
  }

  // --- Selection and actions (L2-070) -----------------------------------------------------------

  protected select(ids: readonly string[]): void {
    this.selection.set(ids);
    this.allMatching.set(false);
  }

  protected clearSelection(): void {
    this.selection.set([]);
    this.allMatching.set(false);
  }

  protected toggleFavourite(source: SourceRow): void {
    void this.act(source.marks?.favourite ? 'unfavourite' : 'favourite', null, '', { ids: [source.id] }, 1);
  }

  /** Asks first for a reject, a retire, or more than 50 sources; otherwise does it now. */
  protected act(action: BulkActionName, value: string | null = null, label = '', target?: BulkTarget, total?: number): Promise<void> {
    const chosen = target ?? this.target();
    const count = total ?? this.chosenCount();
    if (!count) return Promise.resolve();
    const pending = { action, value, label: label || value || '', target: chosen, count };
    if (action === 'reject' || action === 'retire' || count > ASK_ABOVE) {
      this.reason.set('');
      this.pending.set(pending);
      return Promise.resolve();
    }
    return this.run(pending);
  }

  protected ask(pending: Pending): string {
    return PHRASES[pending.action].ask(plural(pending.count, 'source', 'sources'), said(pending));
  }

  protected confirm(): void {
    const pending = this.pending();
    if (!pending) return;
    if (pending.action === 'reject' && !this.reason().trim()) return;
    this.pending.set(null);
    void this.run(pending.action === 'reject' ? { ...pending, value: this.reason().trim() } : pending);
  }

  protected chooseMove(id: string): void {
    const [action, value] = id.split(':') as [BulkActionName, string];
    const label = action === 'collect' ? (this.collections().find((c) => c.id === value)?.name ?? value) : valueLabel('visibility', value, undefined);
    void this.act(action, value || null, value ? label : '');
  }

  protected chooseVisibility(value: string): void {
    void this.act('visibility', value, valueLabel('visibility', value, undefined));
  }

  protected chooseMore(id: string): void {
    const [action, value] = id.split(':') as [BulkActionName, string | undefined];
    if (action === 'untag') {
      this.openNaming({ kind: 'tag', id: 'untag' });
      return;
    }
    if (id === 'export') {
      this.includePrivate.set(false);
      this.exporting.set(true);
      return;
    }
    const label = action === 'uncollect' ? (this.collections().find((c) => c.id === value)?.name ?? '') : '';
    void this.act(action, value ?? null, label);
  }

  // --- Drag and drop (L2-071) -------------------------------------------------------------------

  protected dragging(ids: readonly string[] | null): void {
    this.moving.set(ids);
  }

  protected over(event: DragEvent): void {
    if (this.moving()) event.preventDefault();
  }

  /** Drops the sources being dragged on a collection, a visibility, a review state or a group. */
  protected drop(event: DragEvent, action: BulkActionName, value: string | null, label: string): void {
    event.preventDefault();
    const ids = this.moving();
    this.moving.set(null);
    if (ids?.length) void this.act(action, value, label, { ids: [...ids] }, ids.length);
  }

  /** Dropping on a group gives the sources its value (L2-071). */
  protected dropOnGroup(event: DragEvent, group: SourceGroupDto): void {
    const target = this.groupAction(group);
    if (target) this.drop(event, target.action, target.value, this.groupLabel(group));
  }

  protected groupAction(group: SourceGroupDto): { action: BulkActionName; value: string | null } | null {
    switch (group.key) {
      case 'visibility':
        return { action: 'visibility', value: group.value };
      case 'tag':
        return { action: 'tag', value: group.value };
      case 'collection':
        return { action: 'collect', value: group.value };
      case 'state':
        return group.value === 'approved'
          ? { action: 'approve', value: null }
          : group.value === 'rejected'
            ? { action: 'reject', value: null }
            : group.value === 'retired'
              ? { action: 'retire', value: null }
              : null;
      default:
        return null;
    }
  }

  /** Puts the dragged sources before the one they were dropped on (L2-068, L2-071). */
  protected dropBefore(target: SourceRow): void {
    const moving = this.moving();
    this.moving.set(null);
    if (!moving?.length || moving.includes(target.id)) return;
    const ids = this.rows().map((r) => r.id).filter((id) => !moving.includes(id));
    ids.splice(ids.indexOf(target.id), 0, ...moving);
    void this.saveOrder(ids, `Moved ${plural(moving.length, 'source', 'sources')} before ${target.name}.`);
  }

  /** Alt+Arrow moves the row the keyboard is on (L2-071). */
  private nudgeRow(by: number): void {
    const ids = this.rows().map((r) => r.id);
    const from = ids.indexOf(this.focused() ?? '');
    const to = from + by;
    if (from < 0 || to < 0 || to >= ids.length) return;
    ids.splice(to, 0, ...ids.splice(from, 1));
    void this.saveOrder(ids, `Moved ${this.rows()[from].name} to place ${to + 1}.`);
  }

  private async saveOrder(ids: string[], said: string): Promise<void> {
    const collection = this.handOrdered();
    if (!collection) return;
    try {
      await this.api.orderCollection(collection, ids);
      this.toasts.show(said, 'info');
      await this.load(this.sourceQuery());
    } catch {
      this.toasts.show('Couldn’t save the new order. Try again.', 'danger');
    }
  }

  // --- Views and collections (L2-068, L2-069) ---------------------------------------------------

  protected viewHref(view: ViewDto): string {
    return view.query ? `/sources?${view.query}` : '/sources';
  }

  protected collectionHref(collection: CollectionDto): string {
    return `/sources?collection=${encodeURIComponent(collection.id)}`;
  }

  protected openView(view: ViewDto): void {
    this.lastView.set(view);
  }

  protected openNaming(naming: NonNullable<ReturnType<typeof this.naming>>, name = ''): void {
    this.name.set(name);
    this.nameError.set('');
    this.naming.set(naming);
  }

  protected async saveName(): Promise<void> {
    const naming = this.naming();
    const name = this.name().trim();
    if (!naming) return;
    try {
      switch (naming.kind) {
        case 'view': {
          const view = await this.api.saveView(name, this.address());
          this.lastView.set(view);
          this.toasts.show(`Saved the view “${view.name}”.`);
          break;
        }
        case 'rename-view':
          await this.api.changeView(naming.id!, { name });
          break;
        case 'collection':
          await this.api.createCollection(name);
          this.toasts.show(`Created the collection “${name}”.`);
          break;
        case 'rename-collection':
          await this.api.renameCollection(naming.id!, name);
          break;
        case 'tag':
          this.naming.set(null);
          await this.act(naming.id === 'untag' ? 'untag' : 'tag', name);
          return;
      }
      this.naming.set(null);
      await this.loadSide();
    } catch (problem) {
      this.nameError.set(problem instanceof ActionRefused && problem.reason ? problem.reason : 'That didn’t work. Try again.');
    }
  }

  /** Saves the changes to the saved view on screen (L2-069). */
  protected async updateView(): Promise<void> {
    const view = this.lastView();
    if (!view) return;
    const changed = await this.api.changeView(view.id, { query: this.address() }).catch(() => null);
    if (!changed) {
      this.toasts.show('Couldn’t save the view. Try again.', 'danger');
      return;
    }
    this.lastView.set(changed);
    this.toasts.show(`Saved the view “${changed.name}”.`);
    await this.loadSide();
  }

  protected optionItems(kind: 'view' | 'collection', index: number, total: number): MenuItem[] {
    return [
      { id: 'rename', label: 'Rename…' },
      { id: 'up', label: 'Move up', disabled: index === 0 },
      { id: 'down', label: 'Move down', disabled: index === total - 1 },
      { id: 'delete', label: kind === 'view' ? 'Delete view…' : 'Delete collection…', danger: true },
    ];
  }

  protected chooseOption(kind: 'view' | 'collection', item: { id: string; name: string }, option: string): void {
    if (option === 'rename') this.openNaming({ kind: kind === 'view' ? 'rename-view' : 'rename-collection', id: item.id }, item.name);
    else if (option === 'delete') this.deleting.set({ kind, id: item.id, name: item.name });
    else void this.reorder(kind, item.id, option === 'up' ? -1 : 1);
  }

  /** Alt+Arrow moves a view or collection (L2-071). */
  protected nudge(event: KeyboardEvent, kind: 'view' | 'collection', id: string): void {
    if (!event.altKey || (event.key !== 'ArrowUp' && event.key !== 'ArrowDown')) return;
    event.preventDefault();
    void this.reorder(kind, id, event.key === 'ArrowUp' ? -1 : 1);
  }

  private async reorder(kind: 'view' | 'collection', id: string, by: number): Promise<void> {
    const items = kind === 'view' ? this.views().filter((v) => !v.builtIn) : this.collections();
    const ids = items.map((i) => i.id);
    const from = ids.indexOf(id);
    const to = from + by;
    if (from < 0 || to < 0 || to >= ids.length) return;
    ids.splice(to, 0, ...ids.splice(from, 1));
    const name = items[from].name;
    if (kind === 'view') this.views.set(await this.api.orderViews(ids));
    else this.collections.set(await this.api.orderCollections(ids));
    this.toasts.show(`Moved “${name}” to place ${to + 1} of ${ids.length}.`, 'info');
  }

  protected async remove(): Promise<void> {
    const item = this.deleting();
    if (!item) return;
    this.deleting.set(null);
    await (item.kind === 'view' ? this.api.deleteView(item.id) : this.api.deleteCollection(item.id)).catch(() => null);
    this.toasts.show(`Deleted the ${item.kind} “${item.name}”.`);
    await this.loadSide();
  }

  // --- Export (L2-074) --------------------------------------------------------------------------

  protected exportWhat(): string {
    return this.selection().length || this.allMatching()
      ? `the ${plural(this.chosenCount(), 'selected source', 'selected sources')}`
      : `the ${plural(this.list()?.matching ?? 0, 'source', 'sources')} this view shows`;
  }

  protected async exportNow(): Promise<void> {
    const target: BulkTarget = this.selection().length && !this.allMatching() ? { ids: [...this.selection()] } : { query: this.matchQuery() };
    try {
      const file = await this.api.exportSources(target, this.includePrivate());
      const link = document.createElement('a');
      link.href = URL.createObjectURL(new Blob([JSON.stringify(file, null, 2)], { type: 'application/json' }));
      link.download = 'fonti-sources.json';
      link.click();
      URL.revokeObjectURL(link.href);
      this.exporting.set(false);
      const left = file.leftOut ? ` ${plural(file.leftOut, 'private source was', 'private sources were')} left out.` : '';
      this.toasts.show(`Exported ${plural(file.sources.length, 'source', 'sources')}.${left}`);
    } catch {
      this.toasts.show('Couldn’t export the sources. Try again.', 'danger');
    }
  }

  // --- Keyboard (L2-076) ------------------------------------------------------------------------

  protected key(event: KeyboardEvent): void {
    if (event.ctrlKey || event.metaKey || typing(event.target) || document.querySelector('dialog[open]')) return;
    if (event.altKey) {
      if (this.handOrdered() && (event.key === 'ArrowUp' || event.key === 'ArrowDown')) {
        event.preventDefault();
        this.nudgeRow(event.key === 'ArrowUp' ? -1 : 1);
      }
      return;
    }
    const rows = this.rows();
    const at = rows.findIndex((r) => r.id === this.focused());
    const focused = at >= 0 ? rows[at] : null;
    switch (event.key) {
      case '/':
        event.preventDefault();
        this.listView()?.focusSearch();
        return;
      case 'j':
      case 'k': {
        if (!rows.length) return;
        const next = rows[Math.min(rows.length - 1, Math.max(0, at + (event.key === 'j' ? 1 : -1)))];
        this.focused.set(next.id);
        document.getElementById(`row-${next.id}`)?.scrollIntoView({ block: 'nearest' });
        return;
      }
      case 'x':
        if (focused) this.select(this.selection().includes(focused.id) ? this.selection().filter((id) => id !== focused.id) : [...this.selection(), focused.id]);
        return;
      case 'Enter':
        if (focused && !(event.target instanceof HTMLAnchorElement || event.target instanceof HTMLButtonElement)) this.openRow(focused);
        return;
      case 'f':
      case 't': {
        const action: BulkActionName = event.key === 'f' ? 'favourite' : 'flag';
        if (this.selection().length || this.allMatching()) void this.act(action);
        else if (focused) void this.act(action, null, '', { ids: [focused.id] }, 1);
        return;
      }
      case '?':
        this.helping.set(true);
        return;
      case 'Escape':
        if (this.moving()) this.moving.set(null);
        else this.clearSelection();
        return;
    }
  }

  // --- Loading ----------------------------------------------------------------------------------

  private openedId(): string | null {
    return this.route.snapshot.firstChild?.paramMap.get('id') ?? null;
  }

  private go(queryParams: Record<string, string | number | null>, replaceUrl = false): void {
    void this.router.navigate([], { queryParams, queryParamsHandling: 'merge', replaceUrl });
  }

  private addressOf(params: ParamMap, leaveOut: string[]): string {
    const query = new URLSearchParams();
    for (const key of params.keys) {
      const value = params.get(key);
      if (value && !leaveOut.includes(key)) query.set(key, value);
    }
    return query.toString().replace(/%2C/g, ',').replace(/%21/g, '!');
  }

  private target(): BulkTarget {
    return this.allMatching() ? { query: this.matchQuery() } : { ids: [...this.selection()] };
  }

  private rowsOf(list: SourcePageDto | null): SourceRow[] {
    return (list?.rows ?? []).map((line) => ({ ...row(line), href: `/sources/${line.id}${this.kept()}`, marks: marks(line) }));
  }

  private async run(pending: Pending): Promise<void> {
    this.busy.set(true);
    this.failure.set(null);
    let result: BulkResultDto;
    try {
      result = await this.api.bulk(pending.target, pending.action, pending.value);
    } catch (problem) {
      this.busy.set(false);
      this.toasts.show(problem instanceof ActionRefused && problem.reason ? problem.reason : 'That didn’t work. Nothing changed. Try again.', 'danger');
      return;
    }
    this.busy.set(false);
    const changed = plural(result.changed, 'source', 'sources');
    if (result.failed.length) {
      const verb = PARTLY[pending.action] ?? 'Changed';
      this.failure.set({ heading: `${verb} ${count(result.changed)} of ${plural(pending.count, 'source', 'sources')}.`, failed: result.failed });
    } else {
      this.offerUndo(PHRASES[pending.action].done(changed, said(pending)), result.undo);
    }
    void this.load(this.sourceQuery());
    void this.loadGroups(this.sourceQuery(), this.group(), this.then());
    void this.loadSide();
  }

  /** Undo holds for 30 seconds, or until the next action (L2-070). */
  private offerUndo(message: string, undo: BulkUndoDto | null): void {
    const token = ++this.undoToken;
    if (!undo) {
      this.toasts.show(message);
      return;
    }
    setTimeout(() => token === this.undoToken && this.undoToken++, UNDO_MS);
    this.toasts.show(message, 'success', {
      label: 'Undo',
      run: () => {
        if (token !== this.undoToken) {
          this.toasts.show('Only the last action can be undone, within 30 seconds.', 'info');
          return;
        }
        this.undoToken++;
        this.api.undo(undo).then(
          () => {
            this.toasts.show('Undone.');
            void this.load(this.sourceQuery());
          },
          () => this.toasts.show('Couldn’t undo it. Try again.', 'danger'),
        );
      },
    });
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

  private async loadGroups(query: SourceQuery, group: string, then: string): Promise<void> {
    if (!group) {
      this.groups.set(null);
      return;
    }
    this.groups.set(await this.api.groups(query, group, then || undefined).catch(() => []));
    for (const open of Object.values(this.openGroups())) {
      this.openGroups.update((groups) => ({ ...groups, [this.pathKey(open.path)]: { ...open } }));
    }
  }

  private async loadSide(): Promise<void> {
    const [views, collections] = await Promise.all([this.api.views().catch(() => null), this.api.collections().catch(() => null)]);
    if (views) this.views.set(views);
    if (collections) this.collections.set(collections);
  }

  private async loadOverview(): Promise<void> {
    this.overview.set(await this.api.overview(this.lastVisit).catch(() => null));
  }
}
