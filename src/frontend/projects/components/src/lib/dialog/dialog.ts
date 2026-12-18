import {
  Component,
  input,
  model,
  viewChild,
  ElementRef,
  afterRenderEffect,
  booleanAttribute,
} from '@angular/core';
import { ButtonDirective } from '../button/button.directive';
import { Icon } from '../icon/icon';
import { ToastOutlet } from '../toasts/toasts';

let nextId = 0;

@Component({
  selector: 'fn-dialog',
  imports: [ButtonDirective, Icon, ToastOutlet],
  templateUrl: './dialog.html',
  styleUrl: './dialog.scss',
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
