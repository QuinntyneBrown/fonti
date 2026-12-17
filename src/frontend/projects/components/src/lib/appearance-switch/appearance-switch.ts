import { Component, input, model, booleanAttribute } from '@angular/core';
import { Icon } from '../icon/icon';
export type Theme = 'light' | 'dark' | 'system';
let nextId = 0;

@Component({
  selector: 'fn-appearance-switch',
  imports: [Icon],
  templateUrl: './appearance-switch.html',
  styleUrl: './appearance-switch.scss',
})
export class AppearanceSwitch {
  readonly theme = model<Theme>('system');
  readonly compact = input(false, { transform: booleanAttribute });
  protected readonly group = 'fn-appearance-' + nextId++;
  protected readonly options = [
    { id: 'light', label: 'Light', icon: 'sun' },
    { id: 'dark', label: 'Dark', icon: 'moon' },
    { id: 'system', label: 'Auto', icon: 'monitor' },
  ] as const;
}
