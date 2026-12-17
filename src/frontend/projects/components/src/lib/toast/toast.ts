import { Component, input, output } from '@angular/core';
import { Icon } from '../icon/icon';
import type { MessageTone } from '../alert/alert';

@Component({
  selector: 'fn-toast',
  imports: [Icon],
  host: {
    class: 'toast',
    '[class]': "'toast--'+tone()",
    '[attr.role]': "tone()==='danger'?'alert':null",
  },
  templateUrl: './toast.html',
  styleUrl: './toast.scss',
})
export class Toast {
  readonly message = input.required<string>();
  readonly tone = input<MessageTone>('success');
  readonly action = input('');
  readonly actionSelected = output<void>();
  readonly dismissed = output<void>();
}
