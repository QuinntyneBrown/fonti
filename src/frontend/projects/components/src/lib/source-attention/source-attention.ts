import { Component, input, computed, output } from '@angular/core';
import { Icon } from '../icon/icon';
export interface AttentionItem {
  id: string;
  name: string;
  href: string;
  reason: string;
  count?: number;
  action: 'Retry' | 'Review' | 'Open';
}

@Component({
  selector: 'fn-source-attention',
  imports: [Icon],
  templateUrl: './source-attention.html',
  styleUrl: './source-attention.scss',
})
export class SourceAttention {
  readonly heading = input('Needs attention');
  readonly items = input.required<readonly AttentionItem[]>();
  protected readonly visible = computed(() => this.items().slice(0, 5));
  readonly actionSelected = output<AttentionItem>();
  readonly viewAll = output<void>();
}
