import { Component, input } from '@angular/core';

@Component({
  selector: 'fn-inline-message',
  host: {
    class: 'inline-status',
    '[class]': "tone()?'inline-status--'+tone():''",
    '[attr.role]': "tone()==='danger'?'alert':'status'",
  },
  template: `<ng-content />`,
})
export class InlineMessage {
  readonly tone = input<'success' | 'danger' | ''>('');
}
