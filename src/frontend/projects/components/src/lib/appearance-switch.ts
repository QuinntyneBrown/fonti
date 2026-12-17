import { Component, input, model, booleanAttribute } from '@angular/core';
import { Icon } from './icon';
export type Theme = 'light' | 'dark' | 'system';
let nextId = 0;
@Component({
  selector: 'fn-appearance-switch',
  imports: [Icon],
  template: `<div
    class="appearance"
    [class.appearance--compact]="compact()"
    role="radiogroup"
    aria-label="Appearance"
  >
    @for (option of options; track option.id) {
      <label class="appearance__option" [title]="option.label"
        ><input
          type="radio"
          [name]="group"
          [value]="option.id"
          [checked]="theme() === option.id"
          [attr.aria-label]="option.label"
          (change)="theme.set(option.id)"
        /><fn-icon [name]="option.icon" />
        @if (!compact()) {
          <span>{{ option.label }}</span>
        }
      </label>
    }
  </div>`,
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
