import { Component, input, output, booleanAttribute } from '@angular/core';
import { Icon } from './icon';
export type MessageTone = 'success' | 'info' | 'danger' | 'warning';
@Component({
  selector: 'fn-alert',
  imports: [Icon],
  host: {
    class: 'alert',
    '[class]': "'alert--'+tone()",
    '[class.banner]': 'banner()',
    '[attr.role]': "tone()==='danger'?'alert':'status'",
  },
  styles: '.alert__actions:empty{display:none}',
  template: `<fn-icon
      [name]="tone() === 'success' ? 'check-circle' : tone() === 'warning' ? 'triangle' : 'alert'"
    />
    <div class="alert__body">
      @if (heading()) {
        <p class="alert__title">{{ heading() }}</p>
      }
      <ng-content />
      <div class="alert__actions"><ng-content select="[actions]" /></div>
    </div>
    @if (dismissible()) {
      <button type="button" class="close" aria-label="Dismiss" (click)="dismissed.emit()">
        <fn-icon name="x" />
      </button>
    }`,
})
export class Alert {
  readonly heading = input('');
  readonly tone = input<MessageTone>('info');
  readonly banner = input(false, { transform: booleanAttribute });
  readonly dismissible = input(false, { transform: booleanAttribute });
  readonly dismissed = output<void>();
}
