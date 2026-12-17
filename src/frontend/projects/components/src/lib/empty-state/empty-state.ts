import { Component, input, booleanAttribute } from '@angular/core';
import { Icon } from '../icon/icon';
import type { IconName } from '../icon/icon';
@Component({
  selector: 'fn-empty-state',
  imports: [Icon],
  templateUrl: './empty-state.html',
  styleUrl: './empty-state.scss',
})
export class EmptyState {
  readonly heading = input.required<string>();
  readonly compact = input(false, { transform: booleanAttribute });
  readonly error = input(false, { transform: booleanAttribute });
  readonly icon = input<IconName>('inbox');
}
