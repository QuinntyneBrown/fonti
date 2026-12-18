import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { ServerError } from '@fonti/api';
import { ButtonDirective, ButtonLinkDirective, EmptyState, Icon, PageHeader } from '@fonti/components';

/** Shown when the API fails while a page loads. The reference finds the error in the day's log. */
@Component({
  selector: 'fn-server-error-page',
  imports: [ButtonDirective, ButtonLinkDirective, EmptyState, Icon, PageHeader],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fn-page-header heading="Something went wrong" [subtitle]="'Error reference ' + error().reference" />
    <fn-empty-state heading="Fonti hit an error showing this page" icon="alert" error>
      <p class="text-muted">
        Your sources, jobs and campaigns are safe; this only affected the page. Details are in today’s
        log at {{ error().log }}.
      </p>
      <button fnButton variant="primary" (click)="reload()"><fn-icon name="refresh" />Reload</button>
      <a fnButton variant="ghost" href="/">Go to the dashboard</a>
    </fn-empty-state>
  `,
})
export class ServerErrorPage {
  readonly error = input.required<ServerError>();

  protected reload(): void {
    location.reload();
  }
}
