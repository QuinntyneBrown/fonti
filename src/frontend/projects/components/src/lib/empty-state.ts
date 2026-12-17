import { Component, input, booleanAttribute } from '@angular/core';
import { Icon } from './icon';
import type { IconName } from './icon';
@Component({
  selector: 'fn-empty-state',
  imports: [Icon],
  template: `<div class="empty" [class.empty--error]="error()" [class.empty--compact]="compact()">
    <span class="empty__icon"><fn-icon [name]="icon()" /></span>
    <h2 class="empty__title">{{ heading() }}</h2>
    <ng-content />
  </div>`,
})
export class EmptyState {
  readonly heading = input.required<string>();
  readonly compact = input(false, { transform: booleanAttribute });
  readonly error = input(false, { transform: booleanAttribute });
  readonly icon = input<IconName>('inbox');
}
