import { Injectable, inject, signal } from '@angular/core';
import { ActionRefused, BulkActionName, LiveUpdates, SourcesApi } from '@fonti/api';

/** The parts of the drawer that change a mark, each with its own error beside it. */
export type MarkField = 'favourite' | 'rating' | 'visibility' | 'tag' | 'note' | 'score' | 'collections' | 'flag' | 'log';

/**
 * Changes the owner's marks on the source in the drawer (L2-063, L2-064, L2-068, L2-072, L2-074).
 * After a change it says that a source changed, so the drawer and the list behind it reload. The
 * live stream does not see marks, which are the owner's record rather than Fonti's.
 */
@Injectable()
export class SourceMarking {
  private readonly api = inject(SourcesApi);
  private readonly live = inject(LiveUpdates);

  /** The field whose change is on its way. */
  readonly busy = signal<MarkField | null>(null);
  /** What the catalog said when it refused a change, by field. */
  readonly errors = signal<Partial<Record<MarkField, string>>>({});

  /** Whether the change was made. */
  async mark(id: string, field: MarkField, action: BulkActionName, value: string | null = null): Promise<boolean> {
    return this.change(field, async () => {
      const result = await this.api.bulk({ ids: [id] }, action, value);
      if (result.failed.length) throw new ActionRefused(result.failed[0].reason);
    });
  }

  /** Sets the owner's score, or with null goes back to the computed one. */
  async score(id: string, score: number | null, reason: string | null): Promise<boolean> {
    return this.change('score', () => this.api.setScore(id, score, reason));
  }

  /** Says what is wrong with a field before anything is sent, or clears it with ''. */
  refuse(field: MarkField, words: string): void {
    this.errors.update((errors) => ({ ...errors, [field]: words || undefined }));
  }

  private async change(field: MarkField, send: () => Promise<unknown>): Promise<boolean> {
    this.busy.set(field);
    this.refuse(field, '');
    try {
      await send();
      this.live.sources.update((n) => n + 1);
      return true;
    } catch (problem) {
      this.refuse(field, problem instanceof ActionRefused && problem.reason ? problem.reason : 'Fonti didn’t answer. Try again.');
      return false;
    } finally {
      this.busy.set(null);
    }
  }
}
