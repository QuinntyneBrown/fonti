import { ChangeDetectionStrategy, Component } from '@angular/core';
import { PageHeader } from '@fonti/components';

@Component({
  selector: 'fn-profiles-page',
  imports: [PageHeader],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<fn-page-header heading="Profiles" />`,
})
export class ProfilesPage {}
