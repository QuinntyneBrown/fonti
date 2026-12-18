import { Injectable, signal } from '@angular/core';

/** A 500 from the API: what the server error page shows. */
export interface ServerError {
  /** Finds the error in the day's log, such as F-500-7c2e. */
  reference: string;
  /** The day's log file. */
  log: string;
}

/** The last error the API hit while a page loaded, until the page changes. */
@Injectable({ providedIn: 'root' })
export class ServerErrors {
  readonly current = signal<ServerError | null>(null);

  report(error: ServerError): void {
    this.current.set(error);
  }

  clear(): void {
    this.current.set(null);
  }
}
