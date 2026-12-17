import { Component, input, model } from '@angular/core';
import { Icon } from './icon';
import { MoreTab } from './more-tab';
import { destinations, type Section } from './sidebar-navigation';
import type { Theme } from './appearance-switch';
@Component({
  selector: 'fn-bottom-navigation',
  imports: [Icon, MoreTab],
  styles: ':host{display:contents}',
  template: `<nav class="bottom-nav" aria-label="Fonti">
    <ul>
      @for (link of links; track link.id) {
        <li>
          <a [href]="link.href" [attr.aria-current]="link.id === active() ? 'page' : null"
            ><fn-icon [name]="link.id" />{{ link.label }}</a
          >
        </li>
      }
      <li><fn-more-tab [active]="active()" [(theme)]="theme" /></li>
    </ul>
  </nav>`,
})
export class BottomNavigation {
  readonly active = input<Section | null>(null);
  readonly theme = model<Theme>('system');
  protected readonly links = destinations.slice(0, 4);
}
