import { ChangeDetectionStrategy, Component } from '@angular/core';
import { PageHeader } from '@fonti/components';

@Component({
  selector: 'fn-jobs-page',
  imports: [PageHeader],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<fn-page-header heading="Jobs" />`,
})
export class JobsPage {}
