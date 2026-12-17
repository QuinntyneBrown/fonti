import {
  Component,
  input,
  output,
  signal,
  viewChild,
  viewChildren,
  ElementRef,
  inject,
  afterRenderEffect,
} from '@angular/core';

export interface MenuItem {
  id: string;
  label: string;
  danger?: boolean;
  disabled?: boolean;
}
@Component({
  selector: 'fn-menu',
  host: {
    class: 'menu-anchor',
    '(keydown.escape)': 'close()',
    '(document:click)': 'leave($event.target)',
    '(focusout)': 'leave($event.relatedTarget)',
  },
  template: `<button
      type="button"
      class="btn"
      #trigger
      aria-haspopup="menu"
      [attr.aria-expanded]="expanded()"
      (click)="expanded() ? close() : show()"
      (keydown.arrowdown)="$event.preventDefault(); show()"
      (keydown.arrowup)="$event.preventDefault(); show(true)"
    >
      {{ label() }}
    </button>
    <ul class="menu" role="menu" [attr.aria-label]="label()" [hidden]="!expanded()">
      @for (item of items(); track item.id; let i = $index) {
        <li role="none">
          <button
            type="button"
            #entry
            role="menuitem"
            class="menu__item"
            [class.menu__item--danger]="item.danger"
            [attr.aria-disabled]="item.disabled || null"
            tabindex="-1"
            (click)="choose(item)"
            (keydown)="move($event, i)"
          >
            {{ item.label }}
          </button>
        </li>
      }
    </ul>`,
})
export class Menu {
  readonly label = input.required<string>();
  readonly items = input.required<readonly MenuItem[]>();
  readonly selected = output<string>();
  protected readonly expanded = signal(false);
  private readonly host = inject(ElementRef<HTMLElement>);
  private readonly trigger = viewChild.required<ElementRef<HTMLButtonElement>>('trigger');
  private readonly entries = viewChildren<ElementRef<HTMLButtonElement>>('entry');
  private startAtEnd = false;
  constructor() {
    afterRenderEffect(() => {
      if (this.expanded())
        this.entries()
          .at(this.startAtEnd ? -1 : 0)
          ?.nativeElement.focus();
    });
  }
  protected show(last = false) {
    this.startAtEnd = last;
    this.expanded.set(true);
  }
  protected close() {
    if (this.expanded()) {
      this.expanded.set(false);
      this.trigger().nativeElement.focus();
    }
  }
  protected leave(target: EventTarget | null) {
    if (target instanceof Node && !this.host.nativeElement.contains(target))
      this.expanded.set(false);
  }
  protected choose(item: MenuItem) {
    if (item.disabled) return;
    this.close();
    this.selected.emit(item.id);
  }
  protected move(event: KeyboardEvent, i: number) {
    const items = this.entries();
    let index: number;
    switch (event.key) {
      case 'Home':
        index = 0;
        break;
      case 'End':
        index = items.length - 1;
        break;
      case 'ArrowUp':
        index = (i + items.length - 1) % items.length;
        break;
      case 'ArrowDown':
        index = (i + 1) % items.length;
        break;
      default:
        return;
    }
    event.preventDefault();
    items[index].nativeElement.focus();
  }
}
