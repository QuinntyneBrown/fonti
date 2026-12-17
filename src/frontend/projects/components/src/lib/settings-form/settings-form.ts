import { Component, input, output } from '@angular/core';
import { ButtonDirective } from '../button/button.directive';
import { Icon } from '../icon/icon';

@Component({
  selector: 'fn-settings-form',
  imports: [ButtonDirective, Icon],
  templateUrl: './settings-form.html',
  styleUrl: './settings-form.scss',
})
export class SettingsForm {
  readonly busy = input(false);
  readonly saved = input('');
  readonly saveRequested = output<void>();
  protected requestSave() {
    if (!this.busy()) this.saveRequested.emit();
  }
}
