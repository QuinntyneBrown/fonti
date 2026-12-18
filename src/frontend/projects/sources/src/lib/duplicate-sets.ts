import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { BulkFailureDto, DuplicateSetDto, SourceNeighbourDto, SourceState, SourcesApi } from '@fonti/api';
import { Alert, ButtonDirective, Dialog, EmptyState, Icon, Skeleton, Toasts, plural } from '@fonti/components';
import { refusal } from './words';

const STATES: Record<SourceState, string> = {
  proposed: 'Awaiting review',
  approved: 'Approved',
  rejected: 'Rejected',
  retired: 'Retired',
};

/** Sources that share a domain; keeping one rejects the others as its duplicates (L2-075). */
@Component({
  selector: 'fn-duplicate-sets',
  imports: [Alert, ButtonDirective, Dialog, EmptyState, Icon, Skeleton],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './duplicate-sets.html',
  styleUrl: './compare-page.scss',
})
export class DuplicateSets {
  private readonly api = inject(SourcesApi);
  private readonly toasts = inject(Toasts);

  /** The sets, null while they load. */
  protected readonly sets = signal<DuplicateSetDto[] | null>(null);
  protected readonly failed = signal(false);
  /** The source to keep, and its set, while the owner confirms. */
  protected readonly keeping = signal<{ source: SourceNeighbourDto; set: DuplicateSetDto } | null>(null);
  protected readonly confirming = signal(false);
  protected readonly busy = signal(false);
  protected readonly refused = signal('');
  /** The sources the last keep couldn't reject, and why. */
  protected readonly failures = signal<readonly BulkFailureDto[]>([]);
  protected readonly states = STATES;
  protected readonly plural = plural;

  constructor() {
    void this.load();
  }

  protected async load(): Promise<void> {
    this.failed.set(false);
    try {
      this.sets.set(await this.api.duplicates());
    } catch {
      this.failed.set(true);
    }
  }

  /** The others in its set that are not rejected already. */
  protected others(source: SourceNeighbourDto, set: DuplicateSetDto): SourceNeighbourDto[] {
    return set.sources.filter((other) => other.id !== source.id && other.state !== 'rejected');
  }

  protected ask(source: SourceNeighbourDto, set: DuplicateSetDto): void {
    this.keeping.set({ source, set });
    this.refused.set('');
    this.confirming.set(true);
  }

  protected async keep(): Promise<void> {
    const keeping = this.keeping();
    if (!keeping) return;
    const others = this.others(keeping.source, keeping.set);
    this.busy.set(true);
    this.refused.set('');
    try {
      const result = await this.api.keep(keeping.source.id, others.map((other) => other.id));
      this.confirming.set(false);
      this.failures.set(result.failed);
      this.toasts.show(`Kept ${keeping.source.name} and rejected ${plural(result.changed, 'other', 'others')}.`);
      await this.load();
    } catch (problem) {
      this.refused.set(refusal(problem));
    } finally {
      this.busy.set(false);
    }
  }
}
