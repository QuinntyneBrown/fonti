import { InjectionToken } from '@angular/core';

/** Where the Fonti API is served. The UI is hosted by Fonti.Api, so it is the same origin. */
export const API_BASE_URL = new InjectionToken<string>('API_BASE_URL', {
  providedIn: 'root',
  factory: () => '/api',
});
