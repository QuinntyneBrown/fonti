import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { SourceDetailsDto, Visibility } from '@fonti/api';
import { Badge, ButtonDirective, Select } from '@fonti/components';
import { SourceMarking } from './source-marking';

/** The marks the owner decides, at the top of the drawer: favourite, rating and visibility (L2-063, L2-074). */
@Component({
  selector: 'fn-marks-bar',
  imports: [Badge, ButtonDirective, Select],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './marks-bar.html',
  styleUrl: './marks-bar.scss',
})
export class MarksBar {
  protected readonly marking = inject(SourceMarking);

  readonly source = input.required<SourceDetailsDto>();

  protected readonly line = computed(() => this.source().line);

  protected readonly ratings = [
    { value: 'none', label: 'No rating' },
    ...[1, 2, 3, 4, 5].map((n) => ({ value: String(n), label: n === 1 ? '1 star' : `${n} stars` })),
  ];

  protected readonly visibilities: { value: Visibility; label: string }[] = [
    { value: 'unknown', label: 'Unknown' },
    { value: 'public', label: 'Public' },
    { value: 'private', label: 'Private' },
  ];

  protected readonly rating = computed(() => String(this.line().rating ?? 'none'));

  protected favourite(): void {
    const line = this.line();
    void this.marking.mark(line.id, 'favourite', line.favourite ? 'unfavourite' : 'favourite');
  }

  protected rate(value: string): void {
    void this.marking.mark(this.line().id, 'rating', 'rate', value);
  }

  protected show(value: string): void {
    if (value !== this.line().visibility) void this.marking.mark(this.line().id, 'visibility', 'visibility', value);
  }
}
