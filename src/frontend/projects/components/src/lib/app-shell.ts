import { Component, input, model } from '@angular/core';
import { SkipLink } from './skip-link';
import { FontiLogo } from './fonti-logo';
import { SidebarNavigation } from './sidebar-navigation';
import { StatusFlag } from './status-flag';
import { AppearanceSwitch } from './appearance-switch';
import { ServerLine } from './server-line';
import { BottomNavigation } from './bottom-navigation';
import type { Theme } from './appearance-switch';
import type { Section } from './sidebar-navigation';
@Component({
  selector: 'fn-app-shell',
  imports: [
    SkipLink,
    FontiLogo,
    SidebarNavigation,
    StatusFlag,
    AppearanceSwitch,
    ServerLine,
    BottomNavigation,
  ],
  styles: '.app{color:var(--color-fg-default);background:var(--color-bg-canvas)}',
  template: `<div class="app adm" [attr.data-theme]="theme() === 'system' ? null : theme()">
    <a fnSkipLink href="#main">Skip to content</a>
    <aside class="app__side">
      <div class="app__brand"><fn-fonti-logo /></div>
      <fn-sidebar-navigation [active]="active()" [reviewCount]="reviewCount()" />
      <div class="app__household">
        <fn-appearance-switch compact [(theme)]="theme" /><fn-server-line
          [address]="address()"
          [live]="live()"
          [version]="version()"
        />
      </div>
    </aside>
    <div class="app__body">
      <header class="app__top">
        <fn-fonti-logo [large]="false" /><fn-status-flag [tone]="live() ? 'success' : 'muted'">
          @if (live()) {
            <span class="dot--live" aria-hidden="true"></span>Live
          } @else {
            Reconnecting
          }
        </fn-status-flag>
      </header>
      <main class="app__main" id="main" tabindex="-1"><ng-content /></main>
    </div>
    <fn-bottom-navigation [active]="active()" [(theme)]="theme" />
  </div>`,
})
export class AppShell {
  readonly active = input<Section | null>(null);
  readonly address = input.required<string>();
  readonly live = input(true);
  readonly version = input('');
  readonly theme = model<Theme>('system');
  readonly reviewCount = input(0);
}
