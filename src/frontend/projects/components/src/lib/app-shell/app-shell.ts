import { Component, input, model } from '@angular/core';
import { SkipLinkDirective } from '../skip-link/skip-link.directive';
import { FontiLogo } from '../fonti-logo/fonti-logo';
import { SidebarNavigation } from '../sidebar-navigation/sidebar-navigation';
import { ConnectionIndicator } from '../connection-indicator/connection-indicator';
import { AppearanceSwitch, type Theme } from '../appearance-switch/appearance-switch';
import { ServerLine } from '../server-line/server-line';
import { BottomNavigation } from '../bottom-navigation/bottom-navigation';
import type { Section } from '../sidebar-navigation/sidebar-navigation';

@Component({
  selector: 'fn-app-shell',
  imports: [
    SkipLinkDirective,
    FontiLogo,
    SidebarNavigation,
    ConnectionIndicator,
    AppearanceSwitch,
    ServerLine,
    BottomNavigation,
  ],
  templateUrl: './app-shell.html',
  styleUrl: './app-shell.scss',
})
export class AppShell {
  readonly active = input<Section | null>(null);
  readonly address = input.required<string>();
  readonly live = input(true);
  readonly version = input('');
  readonly theme = model<Theme>('system');
  readonly reviewCount = input(0);
}
