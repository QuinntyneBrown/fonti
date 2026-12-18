import { Injectable, inject, signal } from '@angular/core';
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
 * Reads /api/stream, and tells screens when sources, jobs or campaigns change, so that they show it
 * within 2 seconds without a reload (L2-057). After a lost connection it tries again until fonti
 * serve answers, and then every screen reloads what it shows.
 */
@Injectable({ providedIn: 'root' })
export class LiveUpdates {
  private readonly base = inject(API_BASE_URL);
  private readonly session = inject(SessionService);
  private stream?: EventSource;
  private retry?: ReturnType<typeof setTimeout>;
  private settle?: ReturnType<typeof setTimeout>;

  readonly connection = signal<Connection>('connecting');
  /** Counts up each time a source changes, or the connection comes back. */
  readonly sources = signal(0);
  readonly jobs = signal(0);
  readonly campaigns = signal(0);

  /** Opens the stream, once. */
  start(): void {
    if (!this.stream && !this.retry) this.open();
  }

  /** Tries again now, rather than at the next retry. */
  retryNow(): void {
    clearTimeout(this.retry);
    this.retry = undefined;
    void this.reconnect();
  }

  private open(): void {
    const stream = new EventSource(`${this.base}/stream`);
    this.stream = stream;
    stream.onopen = () => {
      const back = this.connection() !== 'connecting';
      this.connection.set(back ? 'reconnected' : 'live');
      if (back) {
        this.changed();
        clearTimeout(this.settle);
        this.settle = setTimeout(() => this.connection.set('live'), RECONNECTED_FOR_MS);
      }
    };
    stream.addEventListener('source', () => this.sources.update((n) => n + 1));
    stream.addEventListener('job', () => this.jobs.update((n) => n + 1));
    stream.addEventListener('campaign', () => this.campaigns.update((n) => n + 1));
    stream.addEventListener('stopping', () => this.connection.set('stopping'));
    stream.onerror = () => {
      stream.close();
      this.stream = undefined;
      const was = this.connection();
      this.connection.set(was === 'stopping' || was === 'stopped' ? 'stopped' : 'lost');
      this.later();
    };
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
  }
}
