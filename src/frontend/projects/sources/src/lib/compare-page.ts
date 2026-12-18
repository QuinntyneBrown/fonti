import { ChangeDetectionStrategy, Component, computed, effect, inject, input, linkedSignal, signal, untracked } from '@angular/core';
import { Router } from '@angular/router';
import { SourceDetailsDto, SourcesApi, Visibility } from '@fonti/api';
import { ButtonDirective, ButtonLinkDirective, EmptyState, Icon, PageHeader, Skeleton, Tab, Tabs, count, dateTime } from '@fonti/components';
import { DuplicateSets } from './duplicate-sets';
import { TYPE_NAMES, lastResult } from './words';

/** The most sources side by side (L2-075). */
const MOST = 4;

const VISIBILITY: Record<Visibility, string> = { public: 'Public', private: 'Private', unknown: 'Not decided' };

/** One row of the comparison: a value for each source, and which are best, said in words. */
interface CompareRow {
  label: string;
  values: string[];
  best: boolean[];
  /** A part of the score, shown under it. */
  part?: boolean;
}

/** Sources side by side, and possible duplicates (L2-075). */
@Component({
  selector: 'fn-compare-page',
  imports: [ButtonDirective, ButtonLinkDirective, DuplicateSets, EmptyState, Icon, PageHeader, Skeleton, Tab, Tabs],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './compare-page.html',
  styleUrl: './compare-page.scss',
})
export class ComparePage {
  private readonly api = inject(SourcesApi);
  private readonly router = inject(Router);

  /** From ?ids=src_0001,src_0002: the sources to compare. */
  readonly ids = input<string>();
  /** From ?tab=duplicates. */
  readonly tab = input<string>();

  protected readonly active = linkedSignal<number>(() => (this.tab() === 'duplicates' ? 1 : 0));

  protected readonly chosen = computed(() =>
    [...new Set((this.ids() ?? '').split(',').map((id) => id.trim()).filter(Boolean))].slice(0, MOST),
  );

  /** Each chosen source, null if there is none with its ID; null while they load. */
  protected readonly sources = signal<(SourceDetailsDto | null)[] | null>(null);
  protected readonly failed = signal(false);
  private request = 0;

  protected readonly columns = computed(() => (this.sources() ?? []).filter((s): s is SourceDetailsDto => !!s));
  protected readonly missing = computed(() => this.chosen().filter((_, i) => this.sources()?.[i] === null));

  protected readonly rows = computed<CompareRow[]>(() => {
    const columns = this.columns();
    const numeric = (label: string, of: (s: SourceDetailsDto) => number | null, words: (value: number) => string, none: string, part = false) => {
      const values = columns.map(of);
      return { label, values: values.map((v) => (v === null ? none : words(v))), best: best(values), part };
    };
    const plain = (label: string, of: (s: SourceDetailsDto) => string): CompareRow => ({
      label,
      values: columns.map(of),
      best: columns.map(() => false),
    });
    const score = (s: SourceDetailsDto) => s.score;
    return [
      numeric('Score', (s) => s.line.score, (v) => `${v}`, 'Not scored'),
      numeric('Reliability · 40%', (s) => score(s)?.reliability ?? null, String, '—', true),
      numeric('Yield · 25%', (s) => score(s)?.yield ?? null, String, '—', true),
      numeric('Freshness · 20%', (s) => score(s)?.freshness ?? null, String, '—', true),
      numeric('Completeness · 15%', (s) => score(s)?.completeness ?? null, String, '—', true),
      numeric('Health', (s) => s.line.health, (v) => `${v}%`, 'No runs yet'),
      numeric('Events written', (s) => s.eventsWritten, count, '0'),
      plain('Last run', (s) => (s.line.lastRunAt ? `${dateTime(s.line.lastRunAt)} · ${lastResult(s.line)}` : 'Never')),
      plain('Type', (s) => TYPE_NAMES[s.line.type]),
      plain('Topics', (s) => s.line.topics.join(', ') || 'None'),
      plain('Visibility', (s) => VISIBILITY[s.line.visibility]),
      plain('Favourite', (s) => (s.line.favourite ? 'Favourite' : 'No')),
      numeric('Rating', (s) => s.line.rating, (v) => `${v} of 5`, 'Not rated'),
    ];
  });

  constructor() {
    effect(() => {
      const ids = this.chosen();
      untracked(() => void this.load(ids));
    });
  }

  protected async load(ids: readonly string[] = this.chosen()): Promise<void> {
    const request = ++this.request;
    this.failed.set(false);
    if (ids.length < 2) {
      this.sources.set([]);
      return;
    }
    // Sources already shown are kept, so removing one asks for nothing.
    const known = new Map(this.columns().map((s) => [s.line.id, s]));
    this.sources.set(ids.every((id) => known.has(id)) ? ids.map((id) => known.get(id)!) : null);
    if (this.sources()) return;
    try {
      const sources = await Promise.all(ids.map((id) => known.get(id) ?? this.api.get(id)));
      if (request === this.request) this.sources.set(sources);
    } catch {
      if (request === this.request) this.failed.set(true);
    }
  }

  protected remove(id: string): void {
    const ids = this.chosen().filter((other) => other !== id);
    void this.router.navigate([], { queryParams: { ids: ids.join(',') || null }, queryParamsHandling: 'merge' });
  }

  protected show(index: number): void {
    this.active.set(index);
    void this.router.navigate([], {
      queryParams: { tab: index === 1 ? 'duplicates' : null },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }
}

/** Which values are the best: the highest, unless every value is the same. */
function best(values: (number | null)[]): boolean[] {
  const known = values.filter((v): v is number => v !== null);
  const top = Math.max(...known);
  const differ = known.length < values.length || known.some((v) => v !== top);
  return values.map((v) => differ && known.length > 0 && v === top);
}
