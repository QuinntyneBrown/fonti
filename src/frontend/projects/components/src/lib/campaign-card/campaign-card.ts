import { Component, input, computed } from '@angular/core';
import { SourceStatus } from '../source-status/source-status';
import { ProgressBar } from '../progress-bar/progress-bar';
import { DecimalPipe, NgTemplateOutlet } from '@angular/common';
/** What each state says, on the card's status. */
export const CAMPAIGN_STATES = {
  running: 'Running',
  waiting: 'Waiting for tomorrow’s budget',
  stopping: 'Stopping',
  stopped: 'Stopped',
  complete: 'Plan complete',
  timeUp: 'Time is up',
  starting: 'Starting',
  failed: 'Failed',
};

/** A campaign card's state. */
export type CampaignState = keyof typeof CAMPAIGN_STATES;

@Component({
  selector: 'fn-campaign-card',
  imports: [SourceStatus, ProgressBar, DecimalPipe, NgTemplateOutlet],
  templateUrl: './campaign-card.html',
  styleUrl: './campaign-card.scss',
})
export class CampaignCard {
  readonly heading = input.required<string>();
  readonly href = input('');
  /** 3 inside a titled section, such as Running on the Campaigns screen. */
  readonly level = input<2 | 3>(2);
  readonly state = input.required<CampaignState>();
  readonly window = input.required<string>();
  readonly summary = input('');
  readonly completed = input.required<number>();
  readonly total = input.required<number>();
  protected readonly states = CAMPAIGN_STATES;
  protected readonly percent = computed(() =>
    this.total() > 0 ? Math.round((1000 * this.completed()) / this.total()) / 10 : null,
  );
}
