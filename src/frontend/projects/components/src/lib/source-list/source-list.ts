import { Component, input, computed, model, output, booleanAttribute } from '@angular/core';
import { Icon, type IconName } from '../icon/icon';
import { SourceStatus } from '../source-status/source-status';
export interface SourceRow {
  id: string;
  name: string;
  href: string;
  address: string;
  icon?: IconName;
  status: string;
  tone: 'good' | 'bad' | 'quiet';
  schedule?: string;
  next?: string;
  last?: string;
  result?: string;
  events?: number | null;
  health?: string | null;
  healthLevel?: 'fair' | 'bad';
  reason?: string;
  action: 'Open' | 'Review' | 'Run' | 'Running' | 'Retry' | 'Cancel' | 'Queued';
  /** Makes the action a link, such as Open on a run. */
  actionHref?: string;
  disabled?: boolean;
}

/** The words of each kind of list, as the Sources and Jobs mocks write them. */
const WORDS = {
  sources: {
    filters: 'Status',
    heads: ['Source', 'Schedule', 'Last run ', 'Status', 'Upcoming', 'Health'],
    last: 'Last run ',
    live: ' upcoming events',
    health: ' healthy',
    search: 'Search sources by name or address',
    placeholder: 'Search by name or address',
    noMatch: 'No sources match',
    tryInstead: 'Try fewer words, or search by address.',
  },
  runs: {
    filters: 'Result',
    heads: ['Source', 'Started', 'Took', 'Result', 'Written', 'Left out'],
    last: 'Took ',
    live: ' events written',
    health: ' left out',
    search: 'Search runs by source',
    placeholder: 'Search by source',
    noMatch: 'No runs match',
    tryInstead: 'Try fewer words, or a source’s ID.',
  },
} as const;

@Component({
  selector: 'fn-source-list',
  imports: [Icon, SourceStatus],
  templateUrl: './source-list.html',
  styleUrl: './source-list.scss',
})
export class SourceList {
  readonly heading = input('All sources');
  /** Sources, or runs as the Jobs screen lists them: when, how long, the result and what was written. */
  readonly kind = input<'sources' | 'runs'>('sources');
  protected readonly words = computed(() => WORDS[this.kind()]);
  readonly rows = input.required<readonly SourceRow[]>();
  readonly filters = input<readonly { label: string; count: number }[]>([]);
  readonly filter = model('All');
  readonly query = model('');
  readonly opened = input<string | null>(null);
  readonly selectable = input(false, { transform: booleanAttribute });
  readonly selection = model<readonly string[]>([]);
  readonly actionSelected = output<SourceRow>();
  protected readonly all = computed(
    () => this.rows().length > 0 && this.rows().every((r) => this.selection().includes(r.id)),
  );
  protected readonly some = computed(() =>
    this.rows().some((r) => this.selection().includes(r.id)),
  );
  protected toggle(id: string) {
    this.selection.update((ids) =>
      ids.includes(id) ? ids.filter((value) => value !== id) : [...ids, id],
    );
  }
  protected togglePage() {
    const page = new Set(this.rows().map((row) => row.id));
    this.selection.set(
      this.all()
        ? this.selection().filter((id) => !page.has(id))
        : [...new Set([...this.selection(), ...page])],
    );
  }
}
