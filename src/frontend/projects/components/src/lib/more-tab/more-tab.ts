import { Component, input, computed, model } from '@angular/core';
import { Icon } from '../icon/icon';
import { AppearanceSwitch } from '../appearance-switch/appearance-switch';
import { destinations, type Section } from '../sidebar-navigation/sidebar-navigation';
import type { Theme } from '../appearance-switch/appearance-switch';
@Component({
  selector: 'fn-more-tab',
  imports: [Icon, AppearanceSwitch],
  templateUrl: './more-tab.html',
  styleUrl: './more-tab.scss',
})
export class MoreTab {
  readonly active = input<Section | null>(null);
  readonly theme = model<Theme>('system');
  protected readonly links = destinations.slice(4);
  protected readonly current = computed(() => this.links.some((link) => link.id === this.active()));
}
