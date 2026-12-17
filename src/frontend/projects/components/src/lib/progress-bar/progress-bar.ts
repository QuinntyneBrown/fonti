import { Component, input, computed } from '@angular/core';

@Component({
  selector: 'fn-progress-bar',
  templateUrl: './progress-bar.html',
  styleUrl: './progress-bar.scss',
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
