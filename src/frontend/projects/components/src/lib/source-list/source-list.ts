import { Component, input, computed, model, output, booleanAttribute } from '@angular/core';
import { Icon } from '../icon/icon';
import { SourceStatus } from '../source-status/source-status';
import type { IconName } from '../icon/icon';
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
  action: 'Open' | 'Review' | 'Run' | 'Running' | 'Retry';
  disabled?: boolean;
}
@Component({
  selector: 'fn-source-list',
  imports: [Icon, SourceStatus],
  templateUrl: './source-list.html',
  styleUrl: './source-list.scss',
})
export class SourceList {
  readonly heading = input('All sources');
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
