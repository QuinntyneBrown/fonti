import { HttpClient, HttpContext, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from './api-base-url';
import { SHOWS_ITS_OWN_ERRORS } from './provide-fonti-api';

export type CampaignStatus = 'running' | 'waiting' | 'stopping' | 'stopped' | 'finished';

/** One campaign, as the Campaigns screens show it (L2-056, L2-045). */
export interface CampaignLineDto {
  id: string;
  /** Counts the campaigns, as "Campaign 3". */
  number: number;
  profileId: string;
  name: string;
  status: CampaignStatus;
  /** Why it finished: "Plan complete" or "Time is up". */
  ended: string | null;
  /** Why it stopped by itself, such as a missing key; null when the owner stopped it. */
  problem: string | null;
  startedAt: string;
  /** When a running one ends if nothing pauses it. */
  endsAt: string | null;
  /** When it finished, or was stopped. */
  endedAt: string | null;
  durationHours: number;
  /** The time it has run, not counting stops. */
  ranMinutes: number;
  stepsDone: number;
  steps: number;
  /** The step it is on, such as "Prenatal classes and workshops · Brampton". */
  now: string | null;
  candidatesFound: number;
  approvedByRule: number;
  awaitingReview: number;
  workingAdapters: number;
  jobsRun: number;
  eventsWritten: number;
}

/** A profile a campaign can start for, with the size of its plan. */
export interface ProfileChoiceDto {
  id: string;
  name: string;
  durationHours: number;
  maxRequestsPerDay: number;
  categories: number;
  municipalities: number;
  /** The fewest queries a category has in a municipality, and the most. */
  fewestQueries: number;
  mostQueries: number;
  steps: number;
  /** Sources that pass every rule are approved without the owner. */
  autoApprove: boolean;
  /** The first municipalities it searches, in order. */
  firstMunicipalities: string[];
}

/** GET /api/campaigns. */
export interface CampaignListDto {
  /** Newest first. */
  campaigns: CampaignLineDto[];
  profiles: ProfileChoiceDto[];
}

/** A category in a municipality; null when nothing has searched it and nothing searches it now. */
export interface CoverageCellDto {
  sources: number;
  events: number;
  now: boolean;
}

/** GET /api/campaigns/{id}: everything the campaign page shows (L2-056, L2-045, L2-046). */
export interface CampaignDetailsDto {
  line: CampaignLineDto;
  /** The coverage grid's columns, in the order they are searched. */
  municipalities: string[];
  coverage: { id: string; category: string; cells: (CoverageCellDto | null)[] }[];
  /** The step it is on: the query, and which of its cell's queries it is. */
  step: { category: string; municipality: string; query: string; number: number; of: number } | null;
  requestsToday: number;
  maxRequestsPerDay: number;
  tokensToday: number;
  maxTokensPerDay: number;
  /** The day's budget is spent: it waits until then (L2-046). */
  waitingUntil: string | null;
}

/** Why a campaign action didn't happen: what Fonti said, or null if it didn't answer, and the running campaign it names. */
export class CampaignRefused extends Error {
  constructor(
    readonly reason: string | null,
    readonly campaignId: string | null = null,
  ) {
    super(reason ?? 'Fonti didn’t answer.');
  }
}

/** The Campaigns screens: list, open, start, stop and resume (L2-056, L2-044). */
@Injectable({ providedIn: 'root' })
export class CampaignsApi {
  private readonly http = inject(HttpClient);
  private readonly base = inject(API_BASE_URL);
  private readonly context = new HttpContext().set(SHOWS_ITS_OWN_ERRORS, true);

  list(): Promise<CampaignListDto> {
    return firstValueFrom(this.http.get<CampaignListDto>(`${this.base}/campaigns`, { context: this.context }));
  }

  /** Null when there is no campaign with that ID. */
  async get(id: string): Promise<CampaignDetailsDto | null> {
    try {
      return await firstValueFrom(
        this.http.get<CampaignDetailsDto>(`${this.base}/campaigns/${encodeURIComponent(id)}`, { context: this.context }),
      );
    } catch (problem) {
      if (problem instanceof HttpErrorResponse && problem.status === 404) return null;
      throw problem;
    }
  }

  /** @param hours From 1 to 720. */
  start(profile: string, hours: number): Promise<CampaignDetailsDto> {
    return this.post('campaigns', { profile, hours });
  }

  /** Stops it at its next checkpoint, or now if nothing is running it. */
  stop(id: string): Promise<CampaignDetailsDto> {
    return this.post(`campaigns/${encodeURIComponent(id)}/stop`, {});
  }

  /** Carries on from its last checkpoint. */
  resume(id: string): Promise<CampaignDetailsDto> {
    return this.post(`campaigns/${encodeURIComponent(id)}/resume`, {});
  }

  private async post<T>(path: string, body: object): Promise<T> {
    try {
      return await firstValueFrom(this.http.post<T>(`${this.base}/${path}`, body, { context: this.context }));
    } catch (problem) {
      const error = problem instanceof HttpErrorResponse && problem.status >= 400 && problem.status < 500 ? problem.error : null;
      throw new CampaignRefused(
        typeof error?.title === 'string' ? error.title : null,
        typeof error?.campaignId === 'string' ? error.campaignId : null,
      );
    }
  }
}
