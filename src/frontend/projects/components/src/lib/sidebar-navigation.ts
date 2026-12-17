import { Component, input } from '@angular/core';
import { Badge } from './badge';
import { Icon } from './icon';
export const destinations = [
  { id: 'dashboard', label: 'Dashboard', href: '/' },
  { id: 'sources', label: 'Sources', href: '/sources' },
  { id: 'jobs', label: 'Jobs', href: '/jobs' },
  { id: 'campaigns', label: 'Campaigns', href: '/campaigns' },
  { id: 'profiles', label: 'Profiles', href: '/profiles' },
  { id: 'settings', label: 'Settings', href: '/settings' },
] as const;
export type Section = (typeof destinations)[number]['id'];
@Component({
  selector: 'fn-sidebar-navigation',
  imports: [Badge, Icon],
  styles: ':host{display:contents}',
  template: `<nav class="side-nav" aria-label="Fonti">
    @for (link of links; track link.id) {
      <a [href]="link.href" [attr.aria-current]="link.id === active() ? 'page' : null"
        ><fn-icon [name]="link.id" />{{ link.label }}
        @if (link.id === 'sources' && reviewCount() > 0) {
          <fn-badge tone="count" [attr.aria-label]="reviewCount() + ' awaiting review'">{{
            reviewCount()
          }}</fn-badge>
        }
      </a>
    }
  </nav>`,
})
export class SidebarNavigation {
  readonly active = input<Section | null>(null);
  readonly reviewCount = input(0);
  protected readonly links = destinations;
}
