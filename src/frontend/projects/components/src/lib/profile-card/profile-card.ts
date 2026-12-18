import { Component, input } from '@angular/core';
import { DescriptionList } from '../description-list/description-list';
import { SourceStatus } from '../source-status/source-status';

/** A fact on a profile card, such as "Categories · 8". */
export interface ProfileFact {
  label: string;
  value: string;
  mono?: boolean;
}

/** One topic profile on the Profiles screen: its name, a status, what it covers and its facts. */
@Component({
  selector: 'fn-profile-card',
  imports: [DescriptionList, SourceStatus],
  templateUrl: './profile-card.html',
  styleUrl: './profile-card.scss',
})
export class ProfileCard {
  readonly heading = input.required<string>();
  readonly href = input('');
  /** Such as "Campaign running"; nothing shows when it is empty. */
  readonly status = input('');
  readonly tone = input<'good' | 'quiet' | 'bad'>('quiet');
  readonly description = input('');
  readonly facts = input.required<readonly ProfileFact[]>();
}
