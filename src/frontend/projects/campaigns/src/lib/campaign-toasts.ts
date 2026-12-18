import { Injectable, inject } from '@angular/core';
import { Router } from '@angular/router';
import { CampaignDetailsDto, CampaignLineDto, CampaignsApi } from '@fonti/api';
import { Announcer, Toasts, count } from '@fonti/components';
import { firstSentence, named } from './words';

/**
 * Says when a campaign the screen shows starts waiting for tomorrow's budget, stops by itself or finishes its plan,
 * as the campaign toasts in the mocks do (L2-045, L2-046). Other ends, and carrying on after a wait, are said
 * through the polite live region only (L2-059).
 */
@Injectable({ providedIn: 'root' })
export class CampaignToasts {
  private readonly toasts = inject(Toasts);
  private readonly announcer = inject(Announcer);
  private readonly router = inject(Router);
  private readonly api = inject(CampaignsApi);
  private readonly known = new Map<string, CampaignLineDto['status']>();

  /** Notes the campaigns' states; any that changed since the screen last saw them get a toast. */
  saw(lines: readonly CampaignLineDto[], details?: CampaignDetailsDto): void {
    for (const line of lines) {
      const before = this.known.get(line.id);
      this.known.set(line.id, line.status);
      if (before === undefined || before === line.status) continue;
      const open = { label: 'Open', run: () => void this.router.navigateByUrl(`/campaigns/${line.id}`) };
      if (line.status === 'waiting') {
        const what = details && details.requestsToday < details.maxRequestsPerDay
          ? 'today’s language model budget'
          : `today’s ${count(details?.maxRequestsPerDay ?? 20000)} requests`;
        this.toasts.show(`${named(line)} used ${what}. It waits until midnight.`, 'warning', open);
      } else if (line.status === 'stopped' && line.problem) {
        this.toasts.show(`${named(line)} stopped: ${firstSentence(line.problem)} Its state is saved; resume when it’s fixed.`, 'danger', {
          label: 'Resume',
          run: () => void this.resume(line),
        });
      } else if (line.status === 'finished' && line.ended === 'Plan complete') {
        this.toasts.show(
          `${named(line)} finished its plan: ${count(line.candidatesFound)} candidates, ${count(line.eventsWritten)} events written.`,
          'success',
          open,
        );
      } else if (line.status === 'finished') {
        this.announcer.say(`${named(line)} ended: ${line.ended ?? 'Time is up'}.`);
      } else if (line.status === 'running' && before === 'waiting') {
        this.announcer.say(`${named(line)} carries on with today’s budget.`);
      }
    }
  }

  private async resume(line: CampaignLineDto): Promise<void> {
    try {
      await this.api.resume(line.id);
      this.known.set(line.id, 'running');
      this.toasts.show(`${named(line)} resumed at step ${count(line.stepsDone + 1)}. Nothing is repeated.`, 'info');
    } catch {
      this.toasts.show(`Couldn’t resume ${named(line)}. Fonti didn’t answer.`, 'danger');
    }
  }
}
