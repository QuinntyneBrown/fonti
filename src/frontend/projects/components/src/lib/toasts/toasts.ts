import { Component, DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { MessageTone } from '../alert/alert';
import { Toast } from '../toast/toast';
import { ToastRegion } from '../toast-region/toast-region';

/** How long a toast with nothing to do stays, in milliseconds. A toast with an action stays until it is dismissed. */
export const TOAST_MS = 6000;

/** The most toasts on screen; the oldest goes first. */
const MOST = 3;

export interface ToastAction {
  label: string;
  run: () => void;
}

export interface ShownToast {
  id: number;
  message: string;
  tone: MessageTone;
  action?: ToastAction;
}

/**
 * Brief feedback after an action, shown by `fn-toasts`. A modal dialog hides the page below it, so
 * the outlet opened last shows the toasts: the shell's, or the one inside the open dialog.
 */
@Injectable({ providedIn: 'root' })
export class Toasts {
  private next = 0;
  private readonly outlets = signal<readonly number[]>([]);
  readonly shown = signal<readonly ShownToast[]>([]);
  /** The outlet that shows the toasts. */
  readonly top = computed(() => this.outlets().at(-1));

  show(message: string, tone: MessageTone = 'success', action?: ToastAction): void {
    const toast = { id: ++this.next, message, tone, action };
    this.shown.update((shown) => [...shown, toast].slice(-MOST));
    if (!action) setTimeout(() => this.dismiss(toast.id), TOAST_MS);
  }

  dismiss(id: number): void {
    this.shown.update((shown) => shown.filter((toast) => toast.id !== id));
  }

  /** @internal */
  open(): number {
    const id = ++this.next;
    this.outlets.update((outlets) => [...outlets, id]);
    return id;
  }

  /** @internal */
  close(id: number): void {
    this.outlets.update((outlets) => outlets.filter((outlet) => outlet !== id));
  }
}

/** Where toasts appear: once in the shell, and inside each open dialog. */
@Component({
  selector: 'fn-toasts',
  imports: [Toast, ToastRegion],
  template: `
    <fn-toast-region>
      @if (toasts.top() === id) {
        @for (toast of toasts.shown(); track toast.id) {
          <fn-toast
            [message]="toast.message"
            [tone]="toast.tone"
            [action]="toast.action?.label ?? ''"
            (actionSelected)="act(toast)"
            (dismissed)="toasts.dismiss(toast.id)"
          />
        }
      }
    </fn-toast-region>
  `,
})
export class ToastOutlet {
  protected readonly toasts = inject(Toasts);
  protected readonly id = this.toasts.open();

  constructor() {
    inject(DestroyRef).onDestroy(() => this.toasts.close(this.id));
  }

  protected act(toast: ShownToast): void {
    this.toasts.dismiss(toast.id);
    toast.action?.run();
  }
}
