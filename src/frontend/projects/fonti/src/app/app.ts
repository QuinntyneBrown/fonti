import { ChangeDetectionStrategy, Component, computed, effect, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, NavigationStart, Router, RouterOutlet } from '@angular/router';
import { LiveUpdates, ServerErrors, SessionService } from '@fonti/api';
import { Alert, AnnouncerRegion, AppShell, ButtonDirective, Section, Theme, ToastOutlet, destinations } from '@fonti/components';
import { filter, map } from 'rxjs';
import { ServerErrorPage } from './pages/server-error-page';

const THEME_KEY = 'fonti-theme';

/**
 * The application shell (L2-058): the side rail from 768 px, the header and bottom bar below it,
 * and the sign-in page on its own. A browser that is not signed in goes to the sign-in page (L2-052).
 */
@Component({
  selector: 'fn-root',
  imports: [Alert, AnnouncerRegion, AppShell, ButtonDirective, RouterOutlet, ServerErrorPage, ToastOutlet],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './app.html',
  host: { '(click)': 'follow($event)' },
})
export class App {
  private readonly router = inject(Router);
  protected readonly session = inject(SessionService);
  protected readonly errors = inject(ServerErrors);
  protected readonly live = inject(LiveUpdates);
  /** Whether the page is in touch with fonti serve, for the connection flag. */
  protected readonly connected = computed(
    () => this.session.state() !== 'unreachable' && !['lost', 'stopped'].includes(this.live.connection()),
  );

  private readonly url = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map(() => this.router.url),
    ),
    { initialValue: location.pathname },
  );

  /** The sign-in page stands alone, without the rail or the bar. */
  protected readonly alone = computed(() => this.url().startsWith('/sign-in'));
  protected readonly active = computed<Section | null>(() => {
    const first = this.url().split(/[/?#]/)[1] ?? '';
    return first === '' ? 'dashboard' : (destinations.find((d) => d.id === first)?.id ?? null);
  });
  protected readonly address = computed(() => this.session.session()?.address ?? location.host);
  protected readonly theme = signal<Theme>(stored(localStorage.getItem(THEME_KEY)));

  /** Kept at once, not on the next change detection, so that a page opened right after keeps it too. */
  protected chooseTheme(theme: Theme): void {
    this.theme.set(theme);
    localStorage.setItem(THEME_KEY, theme);
  }

  constructor() {
    if (!this.alone()) void this.session.check();
    effect(() => {
      if (this.session.state() === 'signed-in') this.live.start();
    });
    effect(() => {
      if (this.session.state() === 'signed-out' && !this.alone()) {
        void this.router.navigateByUrl('/sign-in');
      }
    });
    // An error belongs to the page it happened on: going to another page clears it.
    this.router.events
      .pipe(filter((event) => event instanceof NavigationStart && this.router.navigated))
      .subscribe(() => this.errors.clear());
  }

  /**
   * Follows a link to another page of Fonti without loading the application again. The design
   * system's navigation uses plain links, so the shell routes them.
   */
  protected follow(event: MouseEvent): void {
    if (event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
    const link = (event.target as Element | null)?.closest('a');
    if (!link || (link.target && link.target !== '_self') || link.hasAttribute('download')) return;
    const to = new URL(link.href, location.href);
    if (to.origin !== location.origin) return;
    event.preventDefault();
    link.closest('details')?.removeAttribute('open');
    void this.router.navigateByUrl(to.pathname + to.search + to.hash);
  }
}

function stored(value: string | null): Theme {
  return value === 'light' || value === 'dark' ? value : 'system';
}
