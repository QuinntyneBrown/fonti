import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { Router } from '@angular/router';
import { ButtonLinkDirective, EmptyState, PageHeader, destinations } from '@fonti/components';

/** Any address the application has no page for. It points to the section the address was in. */
@Component({
  selector: 'fn-not-found-page',
  imports: [ButtonLinkDirective, EmptyState, PageHeader],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fn-page-header heading="Page not found" [subtitle]="'Nothing lives at ' + path" />
    <fn-empty-state heading="This page doesn’t exist" icon="compass">
      <p class="text-muted">{{ section().why }}</p>
      <a fnButton variant="primary" [href]="section().href">Go to {{ section().name }}</a>
    </fn-empty-state>
  `,
})
export class NotFoundPage {
  protected readonly path = inject(Router).url.split(/[?#]/)[0];

  protected readonly section = computed(() => {
    const first = this.path.split('/')[1];
    const found = destinations.find((d) => d.id !== 'dashboard' && d.id === first);
    return found
      ? {
          name: found.label.toLowerCase(),
          href: found.href,
          why: `It may have been removed from the catalog, or the address has a typo.`,
        }
      : { name: 'the dashboard', href: '/', why: 'The address may have a typo.' };
  });
}
