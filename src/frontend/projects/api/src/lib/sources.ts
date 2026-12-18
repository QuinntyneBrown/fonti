import { HttpClient, HttpContext, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from './api-base-url';
import { RunResult } from './dashboard';
import { SHOWS_ITS_OWN_ERRORS } from './provide-fonti-api';

export type SourceTab = 'all' | 'approved' | 'attention' | 'review' | 'rejected' | 'retired';
export type SourceState = 'proposed' | 'approved' | 'rejected' | 'retired';
export type SourceType = 'rss' | 'atom' | 'jsonApi' | 'graphql' | 'sitemap' | 'csv' | 'download' | 'html';
export type TermsVerdict = 'allows' | 'silent' | 'forbids';

/** One source in a list. */
export interface SourceLineDto {
  id: string;
  name: string;
  url: string;
  type: SourceType;
  state: SourceState;
  /** Why it needs attention, or null. */
  attention: string | null;
  failuresInARow: number;
  everyMinutes: number | null;
  nextRunAt: string | null;
  lastRunAt: string | null;
  lastResult: RunResult | null;
  lastCount: number | null;
  lastError: string | null;
  /** The share of the last 30 days' finished runs that worked, 0 to 100. */
  health: number | null;
  topics: string[];
  /** The adapter it uses, or null for a built-in one chosen by type, or none yet. */
  adapter: string | null;
}

/** GET /api/sources (L2-055). */
export interface SourcePageDto {
  counts: Record<SourceTab, number>;
  matching: number;
  page: number;
  pages: number;
  rows: SourceLineDto[];
  needAttention: SourceLineDto[];
}

export interface SourceRunDto {
  id: string;
  result: RunResult;
  startedAt: string;
  endedAt: string | null;
  count: number;
  leftOut: number;
  error: string | null;
}

export interface SampleItemDto {
  title: string;
  start: string | null;
  venue: string | null;
  url: string | null;
}

/** GET /api/sources/{id}: everything the drawer shows (L2-055, L2-008). */
export interface SourceDetailsDto {
  line: SourceLineDto;
  description: string | null;
  reason: string | null;
  access: 'open' | 'apiKey' | 'signIn';
  apiKeyEnv: string | null;
  approvedAt: string | null;
  approvedBy: 'rule' | 'owner' | null;
  approvalRules: string[];
  waitsBecause: string | null;
  rejectedAt: string | null;
  rejectedReason: string | null;
  retiredAt: string | null;
  attentionSince: string | null;
  adapterTestedAt: string | null;
  termsUrl: string | null;
  terms: TermsVerdict | null;
  termsQuote: string | null;
  robots: string | null;
  rateLimit: string | null;
  sampledAt: string | null;
  sample: SampleItemDto[];
  sampleNote: string | null;
  recentRuns: SourceRunDto[];
  runCount: number;
  eventsWritten: number;
  lastGood: SourceRunDto | null;
}

export interface SourceQuery {
  tab?: SourceTab;
  search?: string;
  page?: number;
}

@Injectable({ providedIn: 'root' })
export class SourcesApi {
  private readonly http = inject(HttpClient);
  private readonly base = inject(API_BASE_URL);
  private readonly context = new HttpContext().set(SHOWS_ITS_OWN_ERRORS, true);

  list(query: SourceQuery): Promise<SourcePageDto> {
    let params = new HttpParams();
    if (query.tab && query.tab !== 'all') params = params.set('tab', query.tab);
    if (query.search?.trim()) params = params.set('search', query.search.trim());
    if (query.page && query.page > 1) params = params.set('page', query.page);
    return firstValueFrom(this.http.get<SourcePageDto>(`${this.base}/sources`, { params, context: this.context }));
  }

  /** Null when there is no source with that ID. */
  async get(id: string): Promise<SourceDetailsDto | null> {
    try {
      return await firstValueFrom(
        this.http.get<SourceDetailsDto>(`${this.base}/sources/${encodeURIComponent(id)}`, { context: this.context }),
      );
    } catch (problem) {
      if (problem instanceof HttpErrorResponse && problem.status === 404) return null;
      throw problem;
    }
  }
}
