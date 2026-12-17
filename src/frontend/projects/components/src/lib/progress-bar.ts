import { Component, input, computed } from '@angular/core';

@Component({
  selector: 'fn-progress-bar',
  template: `<div
    class="progress"
    role="progressbar"
    [class.progress--indeterminate]="percent() === null"
    [class.progress--success]="tone() === 'success'"
    [class.progress--danger]="tone() === 'danger'"
    [attr.aria-label]="label()"
    aria-valuemin="0"
    aria-valuemax="100"
    [attr.aria-valuenow]="percent()"
  >
    <div class="progress__bar" [style.width.%]="percent()"></div>
  </div>`,
})
export class ProgressBar {
  readonly label = input.required<string>();
  readonly value = input<number | null>(null);
  readonly tone = input<'success' | 'danger' | ''>('');
  protected readonly percent = computed(() => {
    const n = this.value();
    return n === null || !Number.isFinite(n) ? null : Math.max(0, Math.min(100, n));
  });
}
