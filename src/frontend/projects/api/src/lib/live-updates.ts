import { Injectable, inject, signal } from '@angular/core';
import type { HubConnection } from '@microsoft/signalr';
import type { AgentJobDto } from './agent';
import { API_BASE_URL } from './api-base-url';
import { SessionService } from './session';

/**
 * connecting: not open yet. live: open. lost: it dropped and is retrying. reconnected: it is back,
 * for a few seconds. stopping: fonti serve said it is stopping. stopped: it stopped, and is retried.
 */
export type Connection = 'connecting' | 'live' | 'lost' | 'reconnected' | 'stopping' | 'stopped';

/** How long a lost connection waits before it tries again, and how long "Reconnected" shows. */
export const RETRY_AFTER_MS = 2000;
export const RECONNECTED_FOR_MS = 4000;

/**
 * Listens on /api/hub, and tells screens when sources, jobs or campaigns change, so that they show it
 * within 2 seconds without a reload (L2-057, L2-091). After a lost connection it tries again until
 * fonti serve answers, and then every screen reloads what it shows.
 */
@Injectable({ providedIn: 'root' })
export class LiveUpdates {
  private readonly base = inject(API_BASE_URL);
  private readonly session = inject(SessionService);
  private hub?: HubConnection;
  private retry?: ReturnType<typeof setTimeout>;
  private settle?: ReturnType<typeof setTimeout>;

  readonly connection = signal<Connection>('connecting');
  /** Counts up each time a source changes, or the connection comes back. */
  readonly sources = signal(0);
  readonly jobs = signal(0);
  readonly campaigns = signal(0);
  /** The last agent job that was queued, started or ended, as the hub said (L2-091). */
  readonly agentJob = signal<AgentJobDto | null>(null);
  /** Counts up each time an agent job changes, or the connection comes back. */
  readonly agentJobs = signal(0);

  /**
   * Connects, once, when the browser is next idle, so that loading the hub's code never slows the
   * first screen (L2-060). A change in the meantime is not lost: the screen has just loaded it.
   */
  start(): void {
    if (this.hub || this.retry || this.opening || this.waiting) return;
    this.waiting = true;
    const whenIdle = (window.requestIdleCallback ?? ((run: () => void) => setTimeout(run, 1))).bind(window);
    whenIdle(
      () => {
        this.waiting = false;
        if (!this.hub && !this.retry && !this.opening) this.open();
      },
      { timeout: 1000 },
    );
  }

  private waiting = false;

  /** Tries again now, rather than at the next retry. */
  retryNow(): void {
    clearTimeout(this.retry);
    this.retry = undefined;
    void this.reconnect();
  }

  private opening = false;

  private open(): void {
    if (this.opening) return;
    this.opening = true;
    // Loaded apart from the first page's code, which stays within its budget.
    void import('@microsoft/signalr').then(
      (signalr) => {
        this.opening = false;
        this.connect(signalr);
      },
      () => {
        this.opening = false;
        this.connection.set('lost');
        this.later();
      },
    );
  }

  private connect(signalr: typeof import('@microsoft/signalr')): void {
    const { HubConnectionBuilder, HttpTransportType, LogLevel } = signalr;
    // WebSockets only, with no negotiation: one request, which the session cookie and Origin guard.
    const hub = new HubConnectionBuilder()
      .withUrl(`${this.base}/hub`, { transport: HttpTransportType.WebSockets, skipNegotiation: true })
      .configureLogging(LogLevel.None)
      .build();
    this.hub = hub;
    hub.on('changed', (kind: string) => {
      if (kind === 'source') this.sources.update((n) => n + 1);
      else if (kind === 'job') this.jobs.update((n) => n + 1);
      else if (kind === 'campaign') this.campaigns.update((n) => n + 1);
    });
    hub.on('job', (job: AgentJobDto) => {
      this.agentJob.set(job);
      this.agentJobs.update((n) => n + 1);
    });
    hub.on('stopping', () => this.connection.set('stopping'));
    hub.onclose(() => this.dropped(hub));
    hub.start().then(
      () => {
        const back = this.connection() !== 'connecting';
        this.connection.set(back ? 'reconnected' : 'live');
        if (back) {
          this.changed();
          clearTimeout(this.settle);
          this.settle = setTimeout(() => this.connection.set('live'), RECONNECTED_FOR_MS);
        }
      },
      () => this.dropped(hub),
    );
  }

  private dropped(hub: HubConnection): void {
    if (this.hub !== hub) return;
    this.hub = undefined;
    const was = this.connection();
    this.connection.set(was === 'stopping' || was === 'stopped' ? 'stopped' : 'lost');
    this.later();
  }

  private later(): void {
    clearTimeout(this.retry);
    this.retry = setTimeout(() => {
      this.retry = undefined;
      void this.reconnect();
    }, RETRY_AFTER_MS);
  }

  /** A restarted fonti serve has forgotten this browser's session, which then signs in again. */
  private async reconnect(): Promise<void> {
    await this.session.check();
    const state = this.session.state();
    if (state === 'signed-in') this.open();
    else if (state !== 'signed-out') this.later();
  }

  private changed(): void {
    this.sources.update((n) => n + 1);
    this.jobs.update((n) => n + 1);
    this.campaigns.update((n) => n + 1);
    this.agentJobs.update((n) => n + 1);
  }
}
