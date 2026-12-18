import { HttpClient, HttpContext, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from './api-base-url';
import { RunKind, RunResult } from './dashboard';
import { SHOWS_ITS_OWN_ERRORS } from './provide-fonti-api';
import { ActionRefused, TopicChoiceDto } from './sources';

export type JobTab = 'all' | 'running' | 'queued' | 'succeeded' | 'failed' | 'cancelled';

/** One run in the Jobs list. */
export interface JobRunDto {
  id: string;
  sourceId: string | null;
  sourceName: string | null;
  kind: RunKind;
  topic: string | null;
  startedAt: string;
  endedAt: string | null;
  result: RunResult;
  count: number;
  /** Items left out, for every reason. */
  leftOut: number;
  error: string | null;
}

/** A source waiting for a free slot. */
export interface QueuedLineDto {
  sourceId: string;
  name: string;
  host: string;
  queuedAt: string;
}

/** GET /api/jobs (L2-054). */
export interface JobPageDto {
  counts: Record<JobTab, number>;
  /** Events today's job runs wrote. */
  eventsToday: number;
  matching: number;
  page: number;
  pages: number;
  rows: JobRunDto[];
  queued: QueuedLineDto[];
  /** The topics the topic menu offers. */
  topics: TopicChoiceDto[];
}

export interface RunLogLineDto {
  at: string;
  level: 'information' | 'warning' | 'error' | 'debug' | 'verbose' | 'fatal';
  message: string;
}

export interface EventLineDto {
  title: string | null;
  start: string | null;
  end: string | null;
  venue: string | null;
  area: string | null;
  category: string | null;
  price: number | null;
}

/** GET /api/runs/{id}: everything the run page shows (L2-054). */
export interface RunDetailsDto {
  line: JobRunDto;
  sourceUrl: string | null;
  requests: number;
  outputPath: string | null;
  /** Whether the run's file is still where it wrote it, for Download JSON. */
  hasFile: boolean;
  truncated: boolean;
  leftOutBy: Record<string, number>;
  notes: string[];
  /** Events in the run's file. */
  eventCount: number;
  /** The first 20 of them. */
  events: EventLineDto[];
  log: RunLogLineDto[];
  /** Whether this fonti serve runs the job, so that it can cancel it. */
  canCancel: boolean;
}

/** GET /api/jobs/due: what "Run all due" would queue. */
export interface DueSourcesDto {
  due: { id: string; name: string; host: string; dueAt: string | null }[];
  /** Scheduled sources that need attention, which batches skip. */
  skipped: number;
}

export interface JobQuery {
  tab?: JobTab;
  search?: string;
  page?: number;
  /** A topic's slug. */
  topic?: string;
}

/** The Jobs screen and the run page: runs, the queue, Run now, Run all due and Cancel (L2-054). */
@Injectable({ providedIn: 'root' })
export class JobsApi {
  private readonly http = inject(HttpClient);
  private readonly base = inject(API_BASE_URL);
  private readonly context = new HttpContext().set(SHOWS_ITS_OWN_ERRORS, true);

  list(query: JobQuery): Promise<JobPageDto> {
    let params = new HttpParams();
    if (query.tab && query.tab !== 'all') params = params.set('result', query.tab);
    if (query.search?.trim()) params = params.set('search', query.search.trim());
    if (query.page && query.page > 1) params = params.set('page', query.page);
    if (query.topic) params = params.set('topic', query.topic);
    return firstValueFrom(this.http.get<JobPageDto>(`${this.base}/jobs`, { params, context: this.context }));
  }

  /** Null when there is no run with that ID. */
  async run(id: string): Promise<RunDetailsDto | null> {
    try {
      return await firstValueFrom(
        this.http.get<RunDetailsDto>(`${this.base}/runs/${encodeURIComponent(id)}`, { context: this.context }),
      );
    } catch (problem) {
      if (problem instanceof HttpErrorResponse && problem.status === 404) return null;
      throw problem;
    }
  }

  /** Where the browser downloads the run's file. */
  fileUrl(id: string): string {
    return `${this.base}/runs/${encodeURIComponent(id)}/file`;
  }

  /**
   * Queues a source's job.
   * @param clear Say first that the source no longer needs attention, as Retry does.
   */
  async runSource(sourceId: string, clear = false): Promise<void> {
    await this.post(`sources/${encodeURIComponent(sourceId)}/run`, { clear });
  }

  due(): Promise<DueSourcesDto> {
    return firstValueFrom(this.http.get<DueSourcesDto>(`${this.base}/jobs/due`, { context: this.context }));
  }

  /** Queues every due source, and says how many. */
  async runDue(): Promise<number> {
    return (await this.post<{ queued: number }>('jobs/due', {})).queued;
  }

  /** Stops a running job after its current request. */
  async cancel(runId: string): Promise<void> {
    await this.post(`runs/${encodeURIComponent(runId)}/cancel`, {});
  }

  private async post<T>(path: string, body: object): Promise<T> {
    try {
      return await firstValueFrom(this.http.post<T>(`${this.base}/${path}`, body, { context: this.context }));
    } catch (problem) {
      const said = problem instanceof HttpErrorResponse && problem.status >= 400 && problem.status < 500 ? problem.error?.title : null;
      throw new ActionRefused(typeof said === 'string' ? said : null);
    }
  }
}
