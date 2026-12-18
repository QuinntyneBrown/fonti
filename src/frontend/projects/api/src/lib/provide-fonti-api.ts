import {
  HttpContextToken,
  HttpErrorResponse,
  HttpInterceptorFn,
  provideHttpClient,
  withInterceptors,
  withXsrfConfiguration,
} from '@angular/common/http';
import { EnvironmentProviders, inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { ServerErrors } from './server-errors';
import { SessionService } from './session';

/** Set on a request whose screen shows its own error state, rather than the server error page. */
export const SHOWS_ITS_OWN_ERRORS = new HttpContextToken<boolean>(() => false);

/**
 * Notices a 401, which means this browser is no longer signed in, and a 500 while a page loads,
 * which the server error page shows.
 */
const watchForProblems: HttpInterceptorFn = (request, next) => {
  const session = inject(SessionService);
  const errors = inject(ServerErrors);
  return next(request).pipe(
    catchError((problem: unknown) => {
      if (problem instanceof HttpErrorResponse) {
        if (problem.status === 401) session.signedOut();
        if (problem.status === 500 && request.method === 'GET' && !request.context.get(SHOWS_ITS_OWN_ERRORS)) {
          const body = (problem.error ?? {}) as { reference?: string; log?: string };
          errors.report({ reference: body.reference ?? 'unknown', log: body.log ?? 'the Fonti logs folder' });
        }
      }
      return throwError(() => problem);
    }),
  );
};

/**
 * The HTTP client every API service uses. Each change sends the session's CSRF token, which the
 * API checks with the Origin header (L2-052).
 */
export function provideFontiApi(): EnvironmentProviders {
  return provideHttpClient(
    withXsrfConfiguration({ cookieName: 'fonti-xsrf', headerName: 'X-Fonti-Xsrf' }),
    withInterceptors([watchForProblems]),
  );
}
