import { ChangeDetectionStrategy, Component, effect, inject, input, model, output, signal, untracked } from '@angular/core';
import { CampaignDetailsDto, CampaignRefused, CampaignsApi } from '@fonti/api';
import { Alert, ButtonDirective, Dialog, count } from '@fonti/components';

/** Stops a campaign at its next checkpoint, once the owner confirms (L2-044). */
@Component({
  selector: 'fn-stop-campaign',
  imports: [Alert, ButtonDirective, Dialog],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fn-dialog [(open)]="open" size="sm" heading="Stop this campaign?">
      @if (failed() !== undefined) {
        <fn-alert tone="danger">
          <p><b>Couldn’t stop it.</b> {{ failed() ?? 'Fonti didn’t answer. Try again.' }}</p>
        </fn-alert>
      }
      <p class="dialog__desc">
        It stops at its next checkpoint, within 30 seconds, with step {{ step() }} saved. Resume carries on from there.
        Approved sources keep running on their schedules.
      </p>
      <button footer fnButton [disabled]="busy()" (click)="open.set(false)">Keep running</button>
      <button footer fnButton variant="danger" [busy]="busy()" (click)="stop()">
        {{ busy() ? 'Stopping…' : failed() !== undefined ? 'Try again' : 'Stop campaign' }}
      </button>
    </fn-dialog>
  `,
})
export class StopCampaign {
  private readonly api = inject(CampaignsApi);

  readonly campaignId = input.required<string>();
  /** The steps it has done. */
  readonly stepsDone = input.required<number>();
  readonly open = model(false);
  /** What the campaign is now: stopping, or stopped. */
  readonly stopped = output<CampaignDetailsDto>();

  protected readonly busy = signal(false);
  /** Why it didn't stop: what Fonti said, or null if it didn't answer. */
  protected readonly failed = signal<string | null | undefined>(undefined);
  protected readonly step = () => count(this.stepsDone());

  constructor() {
    effect(() => {
      if (this.open()) untracked(() => this.failed.set(undefined));
    });
  }

  protected async stop(): Promise<void> {
    this.busy.set(true);
    this.failed.set(undefined);
    try {
      const campaign = await this.api.stop(this.campaignId());
      this.open.set(false);
      this.stopped.emit(campaign);
    } catch (problem) {
      this.failed.set(problem instanceof CampaignRefused ? problem.reason : null);
    } finally {
      this.busy.set(false);
    }
  }
}
