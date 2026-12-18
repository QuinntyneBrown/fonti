import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from './api-base-url';
import { SHOWS_ITS_OWN_ERRORS } from './provide-fonti-api';

export type RunResult = 'queued' | 'running' | 'succeeded' | 'nothingNew' | 'failed' | 'cancelled';
export type RunKind = 'discovery' | 'job' | 'import';

export interface SourceCountsDto {
  total: number;
  approved: number;
  awaitingReview: number;
  rejected: number;
  retired: number;
  needAttention: number;
}

export interface CampaignProgressDto {
  id: string;
  profileId: string;
  name: string;
  waiting: boolean;
  startedAt: string;
  endsAt: string;
  /** Such as "22:00:00" or "2.04:00:00". */
  timeLeft: string;
  stepsDone: number;
  steps: number;
  now: string | null;
  candidatesFound: number;
  approvedByRule: number;
  awaitingReview: number;
  eventsWritten: number;
}

export interface RunLineDto {
  id: string;
  kind: RunKind;
  sourceId: string | null;
  name: string;
  result: RunResult;
  startedAt: string;
  endedAt: string | null;
  count: number;
  leftOut: number;
  error: string | null;
}

/** GET /api/dashboard (L2-053). */
export interface DashboardDto {
  /** The local date, such as 2026-12-17. */
  today: string;
  sources: SourceCountsDto;
  jobsRunning: number;
  jobsQueued: number;
  eventsToday: number;
  campaigns: CampaignProgressDto[];
  lastRuns: RunLineDto[];
}

@Injectable({ providedIn: 'root' })
export class DashboardApi {
  private readonly http = inject(HttpClient);
  private readonly base = inject(API_BASE_URL);

  get(): Promise<DashboardDto> {
    return firstValueFrom(
      this.http.get<DashboardDto>(`${this.base}/dashboard`, { context: new HttpContext().set(SHOWS_ITS_OWN_ERRORS, true) }),
    );
  }
}
