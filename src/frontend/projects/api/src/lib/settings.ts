import { HttpClient, HttpContext, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from './api-base-url';
import { SHOWS_ITS_OWN_ERRORS } from './provide-fonti-api';

/** GET /api/settings: what config.json holds, and where Fonti keeps it (L2-061). */
export interface SettingsDto {
  /** Null until the owner sets one; no request is made without it (L2-024). */
  contact: string | null;
  delaySeconds: number;
  maxRequestsPerDay: number;
  model: string;
  /** The models to choose from, the one set among them. */
  models: string[];
  /** The environment variable that holds the model's key; Fonti never stores the key. */
  modelKeyEnv: string;
  maxTokensPerDay: number;
  /** What every request says before the contact, such as Fonti/0.1. */
  userAgent: string;
  /** Such as ~/.fonti/config.json. */
  file: string;
  /** Such as ~/.fonti. */
  dataFolder: string;
  /** Such as 127.0.0.1:4590. */
  address: string;
}

/** The settings as the owner typed them; the server checks each by its rule. */
export interface SettingsForm {
  contact: string;
  delaySeconds: string;
  maxRequestsPerDay: string;
  model: string;
  maxTokensPerDay: string;
}

/** The settings were not saved: the rule each refused value broke, by setting key, or why Fonti couldn't save them. */
export class SettingsRefused extends Error {
  constructor(
    readonly errors: Readonly<Record<string, string>>,
    readonly reason: string | null = null,
  ) {
    super(reason ?? 'Fonti didn’t answer.');
  }
}

/** The Settings screen (L2-061, L2-024, L2-046). */
@Injectable({ providedIn: 'root' })
export class SettingsApi {
  private readonly http = inject(HttpClient);
  private readonly base = inject(API_BASE_URL);
  private readonly context = new HttpContext().set(SHOWS_ITS_OWN_ERRORS, true);

  /** Throws with the server's reason, such as a config.json that can't be read. */
  async get(): Promise<SettingsDto> {
    try {
      return await firstValueFrom(this.http.get<SettingsDto>(`${this.base}/settings`, { context: this.context }));
    } catch (problem) {
      throw new SettingsRefused({}, reasonOf(problem));
    }
  }

  async save(form: SettingsForm): Promise<SettingsDto> {
    try {
      return await firstValueFrom(this.http.post<SettingsDto>(`${this.base}/settings`, form, { context: this.context }));
    } catch (problem) {
      const errors = problem instanceof HttpErrorResponse && problem.status === 400 ? problem.error?.errors : null;
      throw new SettingsRefused(errors && typeof errors === 'object' ? errors : {}, reasonOf(problem));
    }
  }
}

function reasonOf(problem: unknown): string | null {
  const title = problem instanceof HttpErrorResponse && problem.status >= 400 ? problem.error?.title : null;
  return typeof title === 'string' ? title : null;
}
