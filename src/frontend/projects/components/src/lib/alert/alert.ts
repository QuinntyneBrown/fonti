import { Component, input, output, booleanAttribute } from '@angular/core';
import { Icon } from '../icon/icon';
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
  templateUrl: './alert.html',
  styleUrl: './alert.scss',
})
export class Alert {
  readonly heading = input('');
  readonly tone = input<MessageTone>('info');
  readonly banner = input(false, { transform: booleanAttribute });
  readonly dismissible = input(false, { transform: booleanAttribute });
  readonly dismissed = output<void>();
}
