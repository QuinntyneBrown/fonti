import { Component, input, model } from '@angular/core';
import { Icon } from '../icon/icon';
import { MoreTab } from '../more-tab/more-tab';
import { destinations, type Section } from '../sidebar-navigation/sidebar-navigation';
import type { Theme } from '../appearance-switch/appearance-switch';
@Component({
  selector: 'fn-bottom-navigation',
  imports: [Icon, MoreTab],

  templateUrl: './bottom-navigation.html',
  styleUrl: './bottom-navigation.scss',
})
export class BottomNavigation {
  readonly active = input<Section | null>(null);
  readonly theme = model<Theme>('system');
  protected readonly links = destinations.slice(0, 4);
}
