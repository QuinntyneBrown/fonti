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
  /** Whether it waits in fonti serve's queue for a slot (L2-054). */
  queued: boolean;
}

/** GET /api/sources (L2-055). */
export interface SourcePageDto {
  counts: Record<SourceTab, number>;
  matching: number;
  page: number;
  pages: number;
  rows: SourceLineDto[];
  needAttention: SourceLineDto[];
  /** What the filter menus offer: only what the catalog holds. */
  choices: SourceChoicesDto;
}

export interface TopicChoiceDto {
  slug: string;
  name: string;
}

export interface SourceChoicesDto {
  types: SourceType[];
  topics: TopicChoiceDto[];
  categories: string[];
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

export type GenerationStep = 'record' | 'write' | 'check' | 'test';

/** How generating an adapter is going (L2-013). */
export interface GenerationDto {
  running: boolean;
  /** The step that started last, or null if none did. */
  step: GenerationStep | null;
  /** Whether the adapter passed its test and was registered; null while it runs or if it never ran. */
  registered: boolean | null;
  items: number;
  /** What was wrong with the last try. */
  problems: string[];
  codePath: string | null;
  /** Why it could not start or carry on. */
  error: string | null;
}

/** A fixture that was recorded (L2-014). */
export interface FixtureDto {
  items: number;
  url: string;
}

/** How an adapter did against its fixture (L2-014). */
export interface AdapterTestDto {
  passed: boolean;
  expected: number;
  found: number;
  problems: string[];
}

/** Why an action on a source didn't happen: what Fonti said, or null if it didn't answer. */
export class ActionRefused extends Error {
  constructor(readonly reason: string | null) {
    super(reason ?? 'Fonti didn’t answer.');
  }
}

export interface SourceQuery {
  tab?: SourceTab;
  search?: string;
  page?: number;
  type?: SourceType | '';
  /** A topic's slug. */
  topic?: string;
  /** A category's name. */
  category?: string;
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
    if (query.type) params = params.set('type', query.type);
    if (query.topic) params = params.set('topic', query.topic);
    if (query.category) params = params.set('category', query.category);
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

  approve(id: string, terms: TermsVerdict | null): Promise<SourceDetailsDto> {
    return this.act(id, 'approve', { terms });
  }

  reject(id: string, reason: string): Promise<SourceDetailsDto> {
    return this.act(id, 'reject', { reason });
  }

  retire(id: string): Promise<SourceDetailsDto> {
    return this.act(id, 'retire', {});
  }

  /** @param every An interval such as 30m, 6h or 1d. */
  schedule(id: string, every: string): Promise<SourceDetailsDto> {
    return this.act(id, 'schedule', { every });
  }

  recordFixture(id: string): Promise<FixtureDto> {
    return this.act(id, 'fixture', {});
  }

  testAdapter(id: string): Promise<AdapterTestDto> {
    return this.act(id, 'test', {});
  }

  /** Starts generating an adapter, or answers with the generation that is already running. */
  generate(id: string): Promise<GenerationDto> {
    return this.act(id, 'adapter', {});
  }

  /** The source's latest generation, or null if none ran since Fonti started. */
  async generation(id: string): Promise<GenerationDto | null> {
    try {
      return await firstValueFrom(
        this.http.get<GenerationDto | null>(`${this.base}/sources/${encodeURIComponent(id)}/adapter`, { context: this.context }),
      );
    } catch {
      throw new ActionRefused(null);
    }
  }

  private async act<T>(id: string, action: string, body: object): Promise<T> {
    try {
      return await firstValueFrom(
        this.http.post<T>(`${this.base}/sources/${encodeURIComponent(id)}/${action}`, body, { context: this.context }),
      );
    } catch (problem) {
      const said = problem instanceof HttpErrorResponse && problem.status >= 400 && problem.status < 500 ? problem.error?.title : null;
      throw new ActionRefused(typeof said === 'string' ? said : null);
    }
  }
}
