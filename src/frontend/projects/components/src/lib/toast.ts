import { Component, input, output } from '@angular/core';
import { Icon } from './icon';
import type { MessageTone } from './alert';
@Component({
  selector: 'fn-toast',
  imports: [Icon],
  host: {
    class: 'toast',
    '[class]': "'toast--'+tone()",
    '[attr.role]': "tone()==='danger'?'alert':null",
  },
  template: `<fn-icon
      [name]="
        tone() === 'success'
          ? 'check-circle'
          : tone() === 'warning'
            ? 'triangle'
            : tone() === 'danger'
              ? 'alert'
              : 'clock'
      "
    />
    <div class="toast__body">
      <p class="toast__text">{{ message() }}</p>
    </div>
    @if (action()) {
      <button type="button" class="toast__action" (click)="actionSelected.emit()">
        {{ action() }}
      </button>
    }
    <button type="button" aria-label="Dismiss" class="close" (click)="dismissed.emit()">
      <fn-icon name="x" size="sm" />
    </button>`,
})
export class Toast {
  readonly message = input.required<string>();
  readonly tone = input<MessageTone>('success');
  readonly action = input('');
  readonly actionSelected = output<void>();
  readonly dismissed = output<void>();
}
