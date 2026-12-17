import { Component, input } from '@angular/core';

@Component({
  selector: 'fn-badge',
  host: { class: 'badge', '[class]': "tone() ? 'badge--'+tone() : ''" },
  templateUrl: './badge.html',
  styleUrl: './badge.scss',
})
export class Badge {
  readonly tone = input<'count' | 'success' | 'warning' | 'danger' | 'info' | 'solid' | ''>('');
}
