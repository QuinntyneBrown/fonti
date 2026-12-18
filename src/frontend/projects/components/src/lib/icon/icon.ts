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
  | 'minus'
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
  | 'compass'
  | 'star'
  | 'star-filled'
  | 'flag'
  | 'tag'
  | 'tags'
  | 'pencil'
  | 'merge'
  | 'trash'
  | 'arrow-right'
  | 'folder'
  | 'undo';

@Component({
  selector: 'fn-icon',
  templateUrl: './icon.html',
  styleUrl: './icon.scss',
})
export class Icon {
  readonly name = input.required<IconName>();
  readonly size = input<'sm' | 'md' | 'lg'>('md');
}
