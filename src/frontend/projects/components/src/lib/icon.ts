import { Component, input } from '@angular/core';

// Lucide paths from docs/mocks/_build/build.py (see assets/LICENSE-lucide.txt).
export type IconName =
  | 'dashboard'
  | 'sources'
  | 'jobs'
  | 'campaigns'
  | 'profiles'
  | 'settings'
  | 'more'
  | 'play'
  | 'plus'
  | 'x'
  | 'check'
  | 'check-circle'
  | 'alert'
  | 'triangle'
  | 'refresh'
  | 'retry'
  | 'download'
  | 'search'
  | 'external'
  | 'stop'
  | 'shield'
  | 'clock'
  | 'code'
  | 'ban'
  | 'archive'
  | 'calendar'
  | 'key'
  | 'rss'
  | 'globe'
  | 'braces'
  | 'terminal'
  | 'wifi-off'
  | 'pause'
  | 'sun'
  | 'moon'
  | 'monitor'
  | 'file'
  | 'chevron-left'
  | 'chevron-right'
  | 'inbox'
  | 'lock'
  | 'compass';
@Component({
  selector: 'fn-icon',
  styles: ':host{display:contents}',
  template: `<svg
    class="icon"
    [class.icon--sm]="size() === 'sm'"
    [class.icon--lg]="size() === 'lg'"
    aria-hidden="true"
    viewBox="0 0 24 24"
  >
    @switch (name()) {
      @case ('dashboard') {
        <rect x="3" y="3" width="7" height="9" rx="1.5" />
        <rect x="14" y="3" width="7" height="5" rx="1.5" />
        <rect x="14" y="12" width="7" height="9" rx="1.5" />
        <rect x="3" y="16" width="7" height="5" rx="1.5" />
      }
      @case ('sources') {
        <ellipse cx="12" cy="5" rx="9" ry="3" />
        <path d="M3 5v14a9 3 0 0 0 18 0V5" />
        <path d="M3 12a9 3 0 0 0 18 0" />
      }
      @case ('jobs') {
        <path d="m3 17 2 2 4-4" />
        <path d="m3 7 2 2 4-4" />
        <path d="M13 6h8M13 12h8M13 18h8" />
      }
      @case ('campaigns') {
        <circle cx="12" cy="12" r="10" />
        <path d="m16.2 7.8-2.1 6.3-6.3 2.1 2.1-6.3z" />
      }
      @case ('profiles') {
        <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" />
        <path d="M14 2v6h6M16 13H8M16 17H8M10 9H8" />
      }
      @case ('settings') {
        <path d="M4 21v-7M4 10V3M12 21v-9M12 8V3M20 21v-5M20 12V3M1 14h6M9 8h6M17 16h6" />
      }
      @case ('more') {
        <circle cx="5" cy="12" r="1" />
        <circle cx="12" cy="12" r="1" />
        <circle cx="19" cy="12" r="1" />
      }
      @case ('play') {
        <path d="M6 3.5v17L20 12z" />
      }
      @case ('plus') {
        <path d="M12 5v14M5 12h14" />
      }
      @case ('x') {
        <path d="M18 6 6 18M6 6l12 12" />
      }
      @case ('check') {
        <path d="M20 6 9 17l-5-5" />
      }
      @case ('check-circle') {
        <circle cx="12" cy="12" r="10" />
        <path d="m8 12 3 3 5-6" />
      }
      @case ('alert') {
        <circle cx="12" cy="12" r="10" />
        <path d="M12 8v4M12 16h.01" />
      }
      @case ('triangle') {
        <path d="M10.3 3.9 1.8 18a2 2 0 0 0 1.7 3h17a2 2 0 0 0 1.7-3L13.7 3.9a2 2 0 0 0-3.4 0z" />
        <path d="M12 9v4M12 17h.01" />
      }
      @case ('refresh') {
        <path d="M3 12a9 9 0 0 1 15-6.7L21 8" />
        <path d="M21 3v5h-5" />
        <path d="M21 12a9 9 0 0 1-15 6.7L3 16" />
        <path d="M8 16H3v5" />
      }
      @case ('retry') {
        <path d="M3 12a9 9 0 1 0 3-6.7L3 8" />
        <path d="M3 3v5h5" />
      }
      @case ('download') {
        <path d="M12 3v12m-5-5 5 5 5-5M3 15v4a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2v-4" />
      }
      @case ('search') {
        <circle cx="11" cy="11" r="8" />
        <path d="m21 21-4.3-4.3" />
      }
      @case ('external') {
        <path d="M15 3h6v6M10 14 21 3M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6" />
      }
      @case ('stop') {
        <rect x="6" y="6" width="12" height="12" rx="1.5" />
      }
      @case ('shield') {
        <path d="M12 2 4 5v6c0 5 3.5 9.5 8 11 4.5-1.5 8-6 8-11V5Z" />
        <path d="m9 12 2 2 4-4" />
      }
      @case ('clock') {
        <circle cx="12" cy="12" r="10" />
        <path d="M12 6v6l4 2" />
      }
      @case ('code') {
        <path d="m16 18 6-6-6-6M8 6l-6 6 6 6" />
      }
      @case ('ban') {
        <circle cx="12" cy="12" r="10" />
        <path d="m4.9 4.9 14.2 14.2" />
      }
      @case ('archive') {
        <rect x="2" y="3" width="20" height="5" rx="1" />
        <path d="M4 8v11a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8M10 12h4" />
      }
      @case ('calendar') {
        <rect x="3" y="4" width="18" height="18" rx="2" />
        <path d="M16 2v4M8 2v4M3 10h18" />
      }
      @case ('key') {
        <circle cx="7.5" cy="15.5" r="5.5" />
        <path d="m21 2-9.6 9.6M15.5 7.5l3 3L22 7l-3-3" />
      }
      @case ('rss') {
        <path d="M4 11a9 9 0 0 1 9 9M4 4a16 16 0 0 1 16 16" />
        <circle cx="5" cy="19" r="1" />
      }
      @case ('globe') {
        <circle cx="12" cy="12" r="10" />
        <path d="M2 12h20M12 2a15 15 0 0 1 0 20M12 2a15 15 0 0 0 0 20" />
      }
      @case ('braces') {
        <path
          d="M8 3H7a2 2 0 0 0-2 2v5a2 2 0 0 1-2 2 2 2 0 0 1 2 2v5a2 2 0 0 0 2 2h1M16 21h1a2 2 0 0 0 2-2v-5a2 2 0 0 1 2-2 2 2 0 0 1-2-2V5a2 2 0 0 0-2-2h-1"
        />
      }
      @case ('terminal') {
        <path d="m4 17 6-6-6-6M12 19h8" />
      }
      @case ('wifi-off') {
        <path
          d="M12 20h.01M8.5 16.4a5 5 0 0 1 7 0M5 12.9a10 10 0 0 1 5.2-2.7M19 12.9a10 10 0 0 0-2.4-1.7M2 8.8a15 15 0 0 1 4.2-2.8M22 8.8a15 15 0 0 0-11.3-3.8M2 2l20 20"
        />
      }
      @case ('pause') {
        <rect x="6" y="4" width="4" height="16" rx="1" />
        <rect x="14" y="4" width="4" height="16" rx="1" />
      }
      @case ('sun') {
        <circle cx="12" cy="12" r="4" />
        <path
          d="M12 2v2M12 20v2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M2 12h2M20 12h2M6.3 17.7l-1.4 1.4M19.1 4.9l-1.4 1.4"
        />
      }
      @case ('moon') {
        <path d="M12 3a6 6 0 0 0 9 9 9 9 0 1 1-9-9Z" />
      }
      @case ('monitor') {
        <rect x="2" y="3" width="20" height="14" rx="2" />
        <path d="M8 21h8M12 17v4" />
      }
      @case ('file') {
        <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" />
        <path d="M14 2v6h6" />
      }
      @case ('chevron-left') {
        <path d="m15 18-6-6 6-6" />
      }
      @case ('chevron-right') {
        <path d="m9 18 6-6-6-6" />
      }
      @case ('inbox') {
        <path d="M22 12h-6l-2 3h-4l-2-3H2" />
        <path
          d="M5.5 5.1 2 12v6a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2v-6l-3.5-6.9A2 2 0 0 0 16.8 4H7.2a2 2 0 0 0-1.7 1.1z"
        />
      }
      @case ('lock') {
        <rect x="3" y="11" width="18" height="11" rx="2" />
        <path d="M7 11V7a5 5 0 0 1 10 0v4" />
      }
      @case ('compass') {
        <circle cx="12" cy="12" r="10" />
        <path d="m16.2 7.8-2.1 6.3-6.3 2.1 2.1-6.3z" />
      }
    }
  </svg>`,
})
export class Icon {
  readonly name = input.required<IconName>();
  readonly size = input<'sm' | 'md' | 'lg'>('md');
}
