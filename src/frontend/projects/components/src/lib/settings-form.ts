import { Component, input, output } from '@angular/core';
import { Button } from './button';
import { Icon } from './icon';

@Component({
  selector: 'fn-settings-form',
  imports: [Button, Icon],
  template: `<form class="form-col" novalidate (submit)="$event.preventDefault(); requestSave()">
    <ng-content />
    <div class="form-actions">
      <button fnButton type="submit" variant="primary" [busy]="busy()">
        {{ busy() ? 'Saving…' : 'Save settings' }}
      </button>
      @if (saved() && !busy()) {
        <span role="status" class="saved-note"
          ><fn-icon name="check" size="sm" />{{ saved() }}</span
        >
      }
    </div>
  </form>`,
})
export class SettingsForm {
  readonly busy = input(false);
  readonly saved = input('');
  readonly saveRequested = output<void>();
  protected requestSave() {
    if (!this.busy()) this.saveRequested.emit();
  }
}
