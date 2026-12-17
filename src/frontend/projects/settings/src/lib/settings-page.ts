import { ChangeDetectionStrategy, Component } from '@angular/core';
import { PageHeader } from '@fonti/components';

@Component({
  selector: 'fn-settings-page',
  imports: [PageHeader],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<fn-page-header heading="Settings" />`,
})
export class SettingsPage {}
