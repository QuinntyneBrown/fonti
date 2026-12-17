import { Component, input, computed } from '@angular/core';
import { SourceStatus } from '../source-status/source-status';
import { ProgressBar } from '../progress-bar/progress-bar';
import { DecimalPipe } from '@angular/common';
const states = {
  running: 'Running',
  waiting: 'Waiting for tomorrow’s budget',
  stopped: 'Stopped',
  complete: 'Plan complete',
  starting: 'Starting',
  failed: 'Failed',
};

@Component({
  selector: 'fn-campaign-card',
  imports: [SourceStatus, ProgressBar, DecimalPipe],
  templateUrl: './campaign-card.html',
  styleUrl: './campaign-card.scss',
})
export class CampaignCard {
  readonly heading = input.required<string>();
  readonly href = input('');
  readonly state = input.required<keyof typeof states>();
  readonly window = input.required<string>();
  readonly summary = input('');
  readonly completed = input.required<number>();
  readonly total = input.required<number>();
  protected readonly states = states;
  protected readonly percent = computed(() =>
    this.total() > 0 ? Math.round((1000 * this.completed()) / this.total()) / 10 : null,
  );
}
