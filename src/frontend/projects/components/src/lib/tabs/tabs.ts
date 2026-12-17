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
import { Tab } from '../tab/tab';
let nextId = 0;

@Component({
  selector: 'fn-tabs',
  imports: [NgTemplateOutlet],
  templateUrl: './tabs.html',
  styleUrl: './tabs.scss',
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
