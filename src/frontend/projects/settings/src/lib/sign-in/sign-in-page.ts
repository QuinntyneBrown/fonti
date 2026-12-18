import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { Router } from '@angular/router';
import { SessionService } from '@fonti/api';
import { AuthPage, ButtonDirective, ButtonLinkDirective, Icon, Spinner } from '@fonti/components';

type SignInState = 'signing-in' | 'used' | 'missing' | 'error';

const headings: Record<SignInState, string> = {
  'signing-in': 'Signing you in…',
  used: 'This link was already used',
  missing: 'Open Fonti from your terminal',
  error: 'Couldn’t sign you in',
};

/** Exchanges the one-time link that fonti serve printed for a session in this browser (L2-052). */
@Component({
  selector: 'fn-sign-in-page',
  imports: [AuthPage, ButtonDirective, ButtonLinkDirective, Icon, Spinner],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './sign-in-page.html',
})
export class SignInPage implements OnInit {
  private readonly session = inject(SessionService);
  private readonly router = inject(Router);

  /** The one-time token from the link's query. */
  readonly token = input<string>();

  protected readonly state = signal<SignInState>('signing-in');
  protected readonly heading = computed(() => headings[this.state()]);
  protected readonly address = location.host;

  ngOnInit(): void {
    void this.signIn();
  }

  protected async signIn(): Promise<void> {
    const token = this.token();
    if (!token) {
      this.state.set('missing');
      return;
    }
    this.state.set('signing-in');
    const result = await this.session.signIn(token);
    if (result === 'signed-in') {
      await this.router.navigateByUrl('/', { replaceUrl: true });
      return;
    }
    this.state.set(result === 'used' ? 'used' : 'error');
  }
}
