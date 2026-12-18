import { HttpClient, HttpContext, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from './api-base-url';
import { CampaignLineDto } from './campaigns';
import { SHOWS_ITS_OWN_ERRORS } from './provide-fonti-api';
import { ActionRefused } from './sources';

/** A profile on the Profiles screen, or a file with problems that stop it (L2-038). */
export interface ProfileLineDto {
  id: string;
  /** Its path in the data folder, such as profiles/gta-pregnancy-early-years.json. */
  file: string;
  /** Null when the file has problems. */
  name: string | null;
  description: string | null;
  /** How many problems stop it; 0 when it reads. */
  problems: number;
  autoApprove: boolean;
  municipalities: number;
  categories: number;
  sources: number;
  approved: number;
  lastCampaign: CampaignLineDto | null;
}

/** GET /api/profiles. */
export interface ProfileListDto {
  /** Such as ~/.fonti/profiles. */
  folder: string;
  profiles: ProfileLineDto[];
}

/** A topic profile, as its file sets it. */
export interface ProfileDto {
  id: string;
  name: string;
  description: string;
  area: { name: string; municipalities: string[] };
  audience: string;
  lifeStages: string[];
  categories: { id: string; name: string; description: string; examples: string[] }[];
  seedQueries: { query: string; category: string; organisation: string }[];
  excludedPhrases: string[];
  timeZone: string;
  oldestAge: number | null;
  autoApprove: boolean;
  campaign: { durationHours: number; maxRequestsPerDay: number; maxTokensPerDay: number; sourceIntervalHours: number };
}

/** GET /api/profiles/{id}: the profile, or the problems that stop it, each starting with its JSON path. */
export interface ProfileDetailsDto {
  id: string;
  file: string;
  profile: ProfileDto | null;
  problems: string[];
  sources: number;
  approved: number;
  lastCampaign: CampaignLineDto | null;
}

/** The Profiles screen and a profile's page (L2-038, L2-048). */
@Injectable({ providedIn: 'root' })
export class ProfilesApi {
  private readonly http = inject(HttpClient);
  private readonly base = inject(API_BASE_URL);
  private readonly context = new HttpContext().set(SHOWS_ITS_OWN_ERRORS, true);

  list(): Promise<ProfileListDto> {
    return firstValueFrom(this.http.get<ProfileListDto>(`${this.base}/profiles`, { context: this.context }));
  }

  /** Null when there is no profile with that ID. */
  async get(id: string): Promise<ProfileDetailsDto | null> {
    try {
      return await firstValueFrom(
        this.http.get<ProfileDetailsDto>(`${this.base}/profiles/${encodeURIComponent(id)}`, { context: this.context }),
      );
    } catch (problem) {
      if (problem instanceof HttpErrorResponse && problem.status === 404) return null;
      throw problem;
    }
  }

  /** Turns automatic approval on or off; nothing else in the file changes (L2-048). */
  async setAutoApprove(id: string, isOn: boolean): Promise<ProfileDetailsDto> {
    try {
      return await firstValueFrom(
        this.http.post<ProfileDetailsDto>(`${this.base}/profiles/${encodeURIComponent(id)}/auto-approve`, { isOn }, { context: this.context }),
      );
    } catch (problem) {
      const error = problem instanceof HttpErrorResponse && problem.status >= 400 && problem.status < 500 ? problem.error : null;
      throw new ActionRefused(typeof error?.title === 'string' ? error.title : null);
    }
  }
}
