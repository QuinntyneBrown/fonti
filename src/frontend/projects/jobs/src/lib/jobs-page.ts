import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { Router } from '@angular/router';
import { ActionRefused, JobPageDto, JobQuery, JobsApi, JobTab, LiveUpdates } from '@fonti/api';
import {
  ButtonDirective,
  ButtonLinkDirective,
  EmptyState,
  FilterMenu,
  FilterMenus,
  Icon,
  PageHeader,
  Pagination,
  Skeleton,
  SourceList,
  SourceRow,
  Toasts,
  count,
} from '@fonti/components';
import { CancelRun } from './cancel-run';
import { RunDue } from './run-due';
import { PAGE_SIZE, TABS, queuedMessage, queuedRow, runRow } from './words';
import { RunAnnouncements } from './run-announcements';

/**
 * Job runs newest first, by result and topic and searched by source, with the sources waiting for a
 * slot; Run all due queues every due source, and a running job can be cancelled (L2-054). The tab,
 * topic, search and page live in the address.
 */
@Component({
  selector: 'fn-jobs-page',
  imports: [
    ButtonDirective,
    ButtonLinkDirective,
    CancelRun,
    EmptyState,
    FilterMenus,
    Icon,
    PageHeader,
    Pagination,
    RunDue,
    Skeleton,
    SourceList,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './jobs-page.html',
})
export class JobsPage {
  private readonly api = inject(JobsApi);
  private readonly live = inject(LiveUpdates);
  private readonly runs = inject(RunAnnouncements);
  private readonly router = inject(Router);
  private readonly toasts = inject(Toasts);

  /** From the address: ?result=&search=&page=. */
  readonly result = input<string>();
  readonly search = input<string>();
  readonly page = input<string>();
  /** A topic's slug: only the runs of its sources. */
  readonly topic = input<string>();

  protected readonly list = signal<JobPageDto | null>(null);
  protected readonly failed = signal(false);
  protected readonly runningDue = signal(false);
  /** The run whose Cancel was chosen. */
  protected readonly cancelling = signal<SourceRow | null>(null);
  private request = 0;

  protected readonly current = computed<JobTab>(() => TABS.find((t) => t.tab === this.result())?.tab ?? 'all');
  protected readonly label = computed(() => TABS.find((t) => t.tab === this.current())!.label);
  protected readonly pageNumber = computed(() => Math.max(1, Number(this.page()) || 1));
  protected readonly query = computed(() => this.search() ?? '');
  private readonly chosenTopic = computed(() => this.topic() ?? '');

  protected readonly menus = computed<FilterMenu[]>(() => [
    {
      key: 'topic',
      label: 'Topic',
      value: this.chosenTopic(),
      options: (this.list()?.topics ?? []).map((t) => ({ value: t.slug, label: t.name })),
    },
  ]);

  protected readonly filters = computed(() => {
    const counts = this.list()?.counts;
    return counts ? TABS.map((t) => ({ label: t.label, count: counts[t.tab] })) : [];
  });

  /** No run and nothing queued, and no search that could explain it. */
  protected readonly nothingYet = computed(() => {
    const list = this.list();
    return !!list && !this.query() && !this.chosenTopic() && !list.counts.all && !list.counts.queued;
  });

  protected readonly subtitle = computed(() => {
    const list = this.list();
    if (!list) return '\u00a0';
    if (this.nothingYet()) return 'Nothing has run yet';
    return [
      `${count(list.counts.running)} running`,
      `${count(list.counts.queued)} queued`,
      `${count(list.eventsToday)} events written today`,
    ].join(' · ');
  });

  /** The queue comes first, on the first page of All and on Queued, as it runs next. */
  protected readonly rows = computed<SourceRow[]>(() => {
    const list = this.list();
    if (!list) return [];
    const now = new Date();
    const queued = this.current() === 'queued' || (this.current() === 'all' && list.page === 1) ? list.queued.map((q) => queuedRow(q, now)) : [];
    return [...queued, ...list.rows.map((line) => runRow(line, now))];
  });

  protected readonly showing = computed(() => {
    const list = this.list();
    if (!list || !list.matching || this.current() === 'queued') return '';
    const first = (list.page - 1) * PAGE_SIZE + 1;
    const last = first + list.rows.length - 1;
    return `Showing ${count(first)}–${count(last)} of ${count(list.matching)}`;
  });

  constructor() {
    // Reload when the address changes, and when the live stream says a job changed.
    effect(() => {
      const query = { tab: this.current(), search: this.query(), page: this.pageNumber(), topic: this.chosenTopic() };
      this.live.jobs();
      untracked(() => void this.load(query));
    });
  }

  protected chooseTab(label: string): void {
    const tab = TABS.find((t) => t.label === label)?.tab ?? 'all';
    this.go({ result: tab === 'all' ? null : tab, page: null });
  }

  protected choose(menu: { key: string; value: string }): void {
    this.go({ [menu.key]: menu.value || null, page: null });
  }

  protected find(search: string): void {
    this.go({ search: search || null, page: null }, true);
  }

  protected toPage(page: number): void {
    this.go({ page: page > 1 ? page : null });
  }

  protected act(row: SourceRow): void {
    const line = this.list()?.rows.find((r) => r.id === row.id);
    if (row.action === 'Cancel') this.cancelling.set(row);
    else if (row.action === 'Retry' && line?.sourceId) void this.retry(line.sourceId, row.name);
  }

  protected reload(): void {
    void this.load({ tab: this.current(), search: this.query(), page: this.pageNumber(), topic: this.chosenTopic() });
  }

  protected tryAgain(): void {
    this.list.set(null);
    this.failed.set(false);
    this.reload();
  }

  private async retry(sourceId: string, name: string): Promise<void> {
    try {
      await this.api.runSource(sourceId, true);
      this.toasts.show(queuedMessage(name), 'info');
      this.reload();
    } catch (problem) {
      const reason = problem instanceof ActionRefused ? problem.reason : null;
      this.toasts.show(`Couldn’t queue it. ${reason ?? 'Fonti didn’t answer.'}`, 'danger');
    }
  }

  private go(queryParams: Record<string, string | number | null>, replaceUrl = false): void {
    void this.router.navigate([], { queryParams, queryParamsHandling: 'merge', replaceUrl });
  }

  private async load(query: JobQuery): Promise<void> {
    const request = ++this.request;
    try {
      const list = await this.api.list(query);
      if (request !== this.request) return;
      this.runs.saw(list.rows);
      this.list.set(list);
      this.failed.set(false);
    } catch {
      if (request === this.request) this.failed.set(true);
    }
  }
}
