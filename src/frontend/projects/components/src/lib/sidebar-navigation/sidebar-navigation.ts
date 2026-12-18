import { Component, input } from '@angular/core';
import { Badge } from '../badge/badge';
import { Icon } from '../icon/icon';
export const destinations = [
  { id: 'dashboard', label: 'Dashboard', href: '/' },
  { id: 'sources', label: 'Sources', href: '/sources' },
  { id: 'jobs', label: 'Jobs', href: '/jobs' },
  { id: 'campaigns', label: 'Campaigns', href: '/campaigns' },
  { id: 'tags', label: 'Tags', href: '/tags' },
  { id: 'profiles', label: 'Profiles', href: '/profiles' },
  { id: 'settings', label: 'Settings', href: '/settings' },
] as const;
export type Section = (typeof destinations)[number]['id'];

@Component({
  selector: 'fn-sidebar-navigation',
  imports: [Badge, Icon],
  templateUrl: './sidebar-navigation.html',
  styleUrl: './sidebar-navigation.scss',
})
export class SidebarNavigation {
  readonly active = input<Section | null>(null);
  readonly reviewCount = input(0);
  protected readonly links = destinations;
}
