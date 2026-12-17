import {
  Component,
  input,
  model,
  viewChild,
  ElementRef,
  afterRenderEffect,
  booleanAttribute,
} from '@angular/core';
import { Button } from './button';
import { Icon } from './icon';
let nextId = 0;
@Component({
  selector: 'fn-dialog',
  imports: [Button, Icon],
  styles: `
    dialog.dialog {
      margin: 0;
      border: 0;
      width: 100%;
      height: 100%;
      max-width: none;
      max-height: none;
      background: transparent;
    }
    dialog::backdrop {
      background: var(--color-bg-backdrop);
    }
    dialog:not([open]),
    .dialog__footer:empty {
      display: none;
    }
  `,
  template: `<dialog
    #modal
    class="dialog"
    [attr.role]="confirm() ? 'alertdialog' : 'dialog'"
    [attr.aria-labelledby]="id"
    [attr.aria-describedby]="description() ? id + '-desc' : null"
    [class.dialog--drawer]="drawer()"
    (cancel)="$event.preventDefault(); open.set(false)"
    (close)="!modal.open && open.set(false)"
  >
    <div
      class="dialog__panel"
      [class.dialog__panel--sm]="size() === 'sm'"
      [class.dialog__panel--lg]="size() === 'lg'"
    >
      <div class="dialog__header">
        <h2 class="dialog__title" [id]="id">{{ heading() }}<ng-content select="[status]" /></h2>
        <button fnButton iconOnly variant="ghost" aria-label="Close" (click)="open.set(false)">
          <fn-icon name="x" /></button
        ><ng-content select="[headerExtra]" />
      </div>
      <div class="dialog__body">
        @if (description()) {
          <p class="dialog__desc" [id]="id + '-desc'">{{ description() }}</p>
        }
        <ng-content />
      </div>
      <div class="dialog__footer"><ng-content select="[footer]" /></div>
    </div>
  </dialog>`,
})
export class Dialog {
  readonly open = model(false);
  readonly heading = input.required<string>();
  readonly description = input('');
  readonly drawer = input(false, { transform: booleanAttribute });
  readonly confirm = input(false, { transform: booleanAttribute });
  readonly size = input<'sm' | 'md' | 'lg'>('md');
  protected readonly id = 'fn-dialog-' + nextId++;
  private readonly modal = viewChild.required<ElementRef<HTMLDialogElement>>('modal');
  constructor() {
    afterRenderEffect(() => {
      const modal = this.modal().nativeElement;
      if (this.open() && !modal.open) modal.showModal();
      else if (!this.open() && modal.open) modal.close();
    });
  }
}
