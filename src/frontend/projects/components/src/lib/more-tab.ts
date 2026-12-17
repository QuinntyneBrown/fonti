import { Component, input, computed, model } from '@angular/core';
import { Icon } from './icon';
import { AppearanceSwitch } from './appearance-switch';
import { destinations, type Section } from './sidebar-navigation';
import type { Theme } from './appearance-switch';
@Component({
  selector: 'fn-more-tab',
  imports: [Icon, AppearanceSwitch],
  template: `<details
    class="adm-navmore"
    #details
    (keydown.escape)="details.open = false; summary.focus()"
  >
    <summary
      #summary
      [attr.aria-current]="current() ? 'page' : null"
      [attr.data-current]="current() || null"
    >
      <fn-icon name="more" />More
    </summary>
    <div class="adm-menu">
      @for (link of links; track link.id) {
        <a [href]="link.href" [attr.aria-current]="link.id === active() ? 'page' : null"
          ><fn-icon [name]="link.id" />{{ link.label }}</a
        >
      }
      <div class="adm-option"><fn-appearance-switch compact [(theme)]="theme" /></div>
    </div>
  </details>`,
})
export class MoreTab {
  readonly active = input<Section | null>(null);
  readonly theme = model<Theme>('system');
  protected readonly links = destinations.slice(4);
  protected readonly current = computed(() => this.links.some((link) => link.id === this.active()));
}
