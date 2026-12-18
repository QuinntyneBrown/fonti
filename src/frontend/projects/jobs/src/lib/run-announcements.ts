import { Injectable, inject } from '@angular/core';
import { JobRunDto, RunResult } from '@fonti/api';
import { Announcer, count } from '@fonti/components';

const UNDER_WAY: readonly RunResult[] = ['queued', 'running'];

/** Says when a run the screen shows ends, through the polite live region (L2-059). */
@Injectable({ providedIn: 'root' })
export class RunAnnouncements {
  private readonly announcer = inject(Announcer);
  private readonly known = new Map<string, RunResult>();

  /** Notes the runs' results; any that ended since the screen last saw them is announced. */
  saw(lines: readonly JobRunDto[]): void {
    for (const line of lines) {
      const before = this.known.get(line.id);
      this.known.set(line.id, line.result);
      if (before === undefined || !UNDER_WAY.includes(before) || UNDER_WAY.includes(line.result)) continue;
      this.announcer.say(`Run ${line.id}${line.sourceName ? ` for ${line.sourceName}` : ''} ${ended(line)}`);
    }
  }
}

function ended(line: JobRunDto): string {
  switch (line.result) {
    case 'succeeded':
      return `succeeded: ${count(line.count)} ${line.count === 1 ? 'event' : 'events'}.`;
    case 'nothingNew':
      return 'found nothing new.';
    case 'failed':
      return `failed: ${line.error ?? 'no reason was given.'}`;
    default:
      return 'was cancelled.';
  }
}
