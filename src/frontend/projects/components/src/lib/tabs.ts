import {
  Component,
  input,
  computed,
  model,
  viewChildren,
  contentChildren,
  ElementRef,
} from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { Tab } from './tab';
let nextId = 0;
@Component({
  selector: 'fn-tabs',
  imports: [NgTemplateOutlet],
  template: `<div class="tabs" role="tablist" [attr.aria-label]="label()">
      @for (tab of tabs(); track tab; let i = $index) {
        <button
          type="button"
          class="tab"
          role="tab"
          #button
          [id]="id + '-tab-' + i"
          [attr.aria-controls]="id + '-panel-' + i"
          [attr.aria-selected]="current() === i"
          [tabIndex]="current() === i ? 0 : -1"
          [disabled]="tab.disabled()"
          (click)="active.set(i)"
          (keydown)="move($event, i)"
        >
          {{ tab.label() }}
        </button>
      }
    </div>
    @for (tab of tabs(); track tab; let i = $index) {
      <div
        [id]="id + '-panel-' + i"
        role="tabpanel"
        [attr.aria-labelledby]="id + '-tab-' + i"
        [hidden]="current() !== i"
        tabindex="0"
      >
        @if (current() === i) {
          <ng-container [ngTemplateOutlet]="tab.content()" />
        }
      </div>
    }`,
})
export class Tabs {
  readonly label = input.required<string>();
  readonly active = model(0);
  protected readonly id = 'fn-tabs-' + nextId++;
  protected readonly tabs = contentChildren(Tab);
  private readonly buttons = viewChildren<ElementRef<HTMLButtonElement>>('button');
  protected readonly current = computed(() => {
    const tab = this.tabs()[this.active()];
    return tab && !tab.disabled() ? this.active() : this.tabs().findIndex((t) => !t.disabled());
  });
  protected move(event: KeyboardEvent, index: number) {
    const enabled = this.tabs()
      .map((t, i) => (t.disabled() ? -1 : i))
      .filter((i) => i >= 0);
    const i = enabled.indexOf(index);
    const n = enabled.length;
    let next: number;
    switch (event.key) {
      case 'ArrowLeft':
        next = enabled[(i + n - 1) % n];
        break;
      case 'ArrowRight':
        next = enabled[(i + 1) % n];
        break;
      case 'Home':
        next = enabled[0];
        break;
      case 'End':
        next = enabled[n - 1];
        break;
      default:
        return;
    }
    event.preventDefault();
    this.active.set(next);
    this.buttons()[next].nativeElement.focus();
  }
}
