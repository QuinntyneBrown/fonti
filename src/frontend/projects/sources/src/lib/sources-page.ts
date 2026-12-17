import { ChangeDetectionStrategy, Component } from '@angular/core';
import { PageHeader } from '@fonti/components';

@Component({
  selector: 'fn-sources-page',
  imports: [PageHeader],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<fn-page-header heading="Sources" />`,
})
export class SourcesPage {}
