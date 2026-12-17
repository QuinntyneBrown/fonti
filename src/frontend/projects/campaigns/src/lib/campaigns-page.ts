import { ChangeDetectionStrategy, Component } from '@angular/core';
import { PageHeader } from '@fonti/components';

@Component({
  selector: 'fn-campaigns-page',
  imports: [PageHeader],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<fn-page-header heading="Campaigns" />`,
})
export class CampaignsPage {}
