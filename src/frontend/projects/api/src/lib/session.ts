import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from './api-base-url';

/** What GET /api/session answers once this browser is signed in. */
export interface Session {
  /** Where Fonti listens, such as 127.0.0.1:4590. */
  address: string;
  version: string;
}

/**
 * checking: not known yet. signed-in: the API answered. signed-out: the API answered 401.
 * unreachable: fonti serve did not answer. failed: it answered with an error.
 */
export type SessionState = 'checking' | 'signed-in' | 'signed-out' | 'unreachable' | 'failed';

/** How a sign-in with the one-time link ended. */
export type SignInResult = 'signed-in' | 'used' | 'unreachable';

/** This browser's session with fonti serve (L2-052). */
@Injectable({ providedIn: 'root' })
export class SessionService {
  private readonly http = inject(HttpClient);
  private readonly base = inject(API_BASE_URL);

  readonly state = signal<SessionState>('checking');
  readonly session = signal<Session | null>(null);

  /** Asks the API whether this browser is signed in. */
  async check(): Promise<void> {
    try {
      this.session.set(await firstValueFrom(this.http.get<Session>(`${this.base}/session`)));
      this.state.set('signed-in');
    } catch (problem) {
      this.state.set(stateOf(problem));
    }
  }

  /** Exchanges the token from the link fonti serve printed for a session. The link works once. */
  async signIn(token: string): Promise<SignInResult> {
    try {
      await firstValueFrom(this.http.post(`${this.base}/session`, { token }));
    } catch (problem) {
      return problem instanceof HttpErrorResponse && problem.status === 410 ? 'used' : 'unreachable';
    }
    await this.check();
    return 'signed-in';
  }

  /** The API answered 401: the session ended, such as when fonti serve restarted. */
  signedOut(): void {
    this.session.set(null);
    this.state.set('signed-out');
  }
}

function stateOf(problem: unknown): SessionState {
  if (!(problem instanceof HttpErrorResponse)) return 'failed';
  if (problem.status === 401) return 'signed-out';
  return problem.status === 0 ? 'unreachable' : 'failed';
}
