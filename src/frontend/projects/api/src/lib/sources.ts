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
export type Visibility = 'unknown' | 'public' | 'private';
/** How a source is doing: working, failing (some failures in a row), attention (it needs the owner) or never run. */
export type HealthState = 'working' | 'failing' | 'attention' | 'neverRun';
export type SourceAccess = 'open' | 'apiKey' | 'signIn';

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
  /** The score the owner set, or else the computed one, or null if it is not scored (L2-064). */
  score: number | null;
  /** The owner set the score. */
  scoreSet: boolean;
  favourite: boolean;
  rating: number | null;
  tags: string[];
  visibility: Visibility;
  troubleshooting: boolean;
  healthState: HealthState;
  domain: string;
  foundAt: string | null;
  attentionSince: string | null;
  eventsWritten: number;
  access: SourceAccess;
  /** The fields other than its name and address that the search matched (L2-065). */
  matchedIn: string[];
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
  /** The search could not be read by its rules and was searched as plain words (L2-065). */
  plainSearch: boolean;
  /** When nothing matches: how many sources each filter in use alone would match (L2-066). */
  filterCounts: Record<string, number> | null;
}

export interface TopicChoiceDto {
  slug: string;
  name: string;
}

export interface SourceChoicesDto {
  types: SourceType[];
  topics: TopicChoiceDto[];
  categories: string[];
  tags: string[];
  collections: CollectionChoiceDto[];
}

export interface CollectionChoiceDto {
  id: string;
  name: string;
}

/** A source's quality and its four parts, each 0 to 100 (L2-064). */
export interface QualityScoreDto {
  total: number;
  reliability: number;
  yield: number;
  freshness: number;
  completeness: number;
}

/** What a source's job runs of the last 30 days did. */
export interface RunStatsDto {
  finished: number;
  worked: number;
  read: number;
  written: number;
  withEvents: number;
  lastWroteAt: string | null;
}

export interface TroubleshootingEntryDto {
  at: string;
  text: string;
}

/** Another source on the same domain (L2-075). */
export interface SourceNeighbourDto {
  id: string;
  name: string;
  state: SourceState;
  score: number | null;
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
  /** The computed score, or null if it is not scored. */
  score: QualityScoreDto | null;
  stats: RunStatsDto;
  scoreReason: string | null;
  note: string | null;
  noteChangedAt: string | null;
  troubleshootingLog: TroubleshootingEntryDto[];
  snoozedUntil: string | null;
  recoveredAt: string | null;
  collections: CollectionChoiceDto[];
  sameDomain: SourceNeighbourDto[];
}

export type BulkActionName =
  | 'favourite' | 'unfavourite' | 'rate' | 'tag' | 'untag' | 'note' | 'visibility' | 'collect' | 'uncollect'
  | 'flag' | 'unflag' | 'log' | 'snooze' | 'approve' | 'reject' | 'retire' | 'run';

/** The sources an action is for: their IDs, or every source that matches the screen's address query (L2-070). */
export type BulkTarget = { ids: string[] } | { query: string };

/** Opaque: what puts back what an action changed. */
export type BulkUndoDto = object;

export interface BulkFailureDto {
  id: string;
  name: string;
  reason: string;
}

export interface BulkResultDto {
  changed: number;
  failed: BulkFailureDto[];
  undo: BulkUndoDto | null;
}

export interface SourceGroupDto {
  key: string;
  value: string;
  label: string;
  count: number;
  averageScore: number | null;
  attention: number;
  groups: SourceGroupDto[] | null;
}

/** The catalog at a glance (L2-073). */
export interface SourceOverviewDto {
  total: number;
  working: number;
  failing: number;
  awaitingReview: number;
  neverRun: number;
  public: number;
  private: number;
  unknownVisibility: number;
  /** 0–19, 20–39, 40–59, 60–79 and 80–100. */
  scoreBands: number[];
  unscored: number;
  changes: { found: number; startedNeedingAttention: number; recovered: number; scoreMoved: number } | null;
}

export interface DuplicateSetDto {
  domain: string;
  sources: SourceNeighbourDto[];
}

export interface SourceExportDto {
  exportedAt: string;
  /** Private sources left out. */
  leftOut: number;
  sources: object[];
}

export interface CollectionDto {
  id: string;
  name: string;
  count: number;
}

/** A built-in or saved view: a name for an address query (L2-069). */
export interface ViewDto {
  id: string;
  name: string;
  query: string;
  builtIn: boolean;
  count: number;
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
  /** Any other filter, sort or range of the address, as it is written there, such as { visibility: 'private,!unknown', sort: '-score' }. */
  more?: Record<string, string>;
}

/** The address query of a SourceQuery, as GET /api/sources and saved views take it. */
export function sourceParams(query: SourceQuery): HttpParams {
  let params = new HttpParams();
  if (query.tab && query.tab !== 'all') params = params.set('tab', query.tab);
  if (query.search?.trim()) params = params.set('search', query.search.trim());
  if (query.page && query.page > 1) params = params.set('page', query.page);
  if (query.type) params = params.set('type', query.type);
  if (query.topic) params = params.set('topic', query.topic);
  if (query.category) params = params.set('category', query.category);
  for (const [key, value] of Object.entries(query.more ?? {})) if (value) params = params.set(key, value);
  return params;
}

@Injectable({ providedIn: 'root' })
export class SourcesApi {
  private readonly http = inject(HttpClient);
  private readonly base = inject(API_BASE_URL);
  private readonly context = new HttpContext().set(SHOWS_ITS_OWN_ERRORS, true);

  list(query: SourceQuery): Promise<SourcePageDto> {
    return firstValueFrom(this.http.get<SourcePageDto>(`${this.base}/sources`, { params: sourceParams(query), context: this.context }));
  }

  /** The groups of the sources that match, nested one level with `then` (L2-067). */
  async groups(query: SourceQuery, group: string, then?: string): Promise<SourceGroupDto[]> {
    let params = sourceParams(query).set('group', group);
    if (then) params = params.set('then', then);
    const answer = await firstValueFrom(this.http.get<{ groups: SourceGroupDto[] }>(`${this.base}/sources/groups`, { params, context: this.context }));
    return answer.groups;
  }

  /** @param since The owner's last visit, for what changed since then (L2-073). */
  overview(since: string | null): Promise<SourceOverviewDto> {
    const params = since ? new HttpParams().set('since', since) : new HttpParams();
    return firstValueFrom(this.http.get<SourceOverviewDto>(`${this.base}/sources/overview`, { params, context: this.context }));
  }

  /** The sources to troubleshoot, those needing attention longest first (L2-072). */
  troubleshoot(): Promise<SourceLineDto[]> {
    return firstValueFrom(this.http.get<SourceLineDto[]>(`${this.base}/sources/troubleshoot`, { context: this.context }));
  }

  duplicates(): Promise<DuplicateSetDto[]> {
    return firstValueFrom(this.http.get<DuplicateSetDto[]>(`${this.base}/sources/duplicates`, { context: this.context }));
  }

  /** The sources chosen, or every source that matches, without private ones unless asked (L2-074). */
  exportSources(target: BulkTarget, includePrivate: boolean): Promise<SourceExportDto> {
    let params = 'ids' in target ? new HttpParams().set('ids', target.ids.join(',')) : new HttpParams({ fromString: target.query });
    if (includePrivate) params = params.set('includePrivate', 'true');
    return firstValueFrom(this.http.get<SourceExportDto>(`${this.base}/sources/export`, { params, context: this.context }));
  }

  /** One action on several sources (L2-070). */
  bulk(target: BulkTarget, action: BulkActionName, value?: string | null): Promise<BulkResultDto> {
    return this.post(`${this.base}/sources/bulk`, { ...target, action, value: value ?? null });
  }

  undo(undo: BulkUndoDto): Promise<unknown> {
    return this.post(`${this.base}/sources/undo`, undo);
  }

  /** Sets the owner's score with a reason, or with null goes back to the computed one (L2-064). */
  setScore(id: string, score: number | null, reason: string | null): Promise<SourceDetailsDto> {
    return this.act(id, 'score', { score, reason });
  }

  markFixed(id: string): Promise<SourceDetailsDto> {
    return this.act(id, 'fixed', {});
  }

  /** Keeps one of a set of possible duplicates and rejects the others (L2-075). */
  keep(id: string, others: string[]): Promise<BulkResultDto> {
    return this.act(id, 'keep', { others });
  }

  collections(): Promise<CollectionDto[]> {
    return firstValueFrom(this.http.get<CollectionDto[]>(`${this.base}/collections`, { context: this.context }));
  }

  createCollection(name: string): Promise<CollectionDto> {
    return this.post(`${this.base}/collections`, { name });
  }

  renameCollection(id: string, name: string): Promise<CollectionDto> {
    return this.send('PUT', `${this.base}/collections/${encodeURIComponent(id)}`, { name });
  }

  deleteCollection(id: string): Promise<unknown> {
    return this.send('DELETE', `${this.base}/collections/${encodeURIComponent(id)}`, null);
  }

  orderCollections(ids: string[]): Promise<CollectionDto[]> {
    return this.post(`${this.base}/collections/order`, { ids });
  }

  /** Moves sources within a collection: those named first, in that order (L2-068). */
  orderCollection(id: string, ids: string[]): Promise<unknown> {
    return this.post(`${this.base}/collections/${encodeURIComponent(id)}/order`, { ids });
  }

  views(): Promise<ViewDto[]> {
    return firstValueFrom(this.http.get<ViewDto[]>(`${this.base}/views`, { context: this.context }));
  }

  saveView(name: string, query: string): Promise<ViewDto> {
    return this.post(`${this.base}/views`, { name, query });
  }

  changeView(id: string, change: { name?: string; query?: string }): Promise<ViewDto> {
    return this.send('PUT', `${this.base}/views/${encodeURIComponent(id)}`, change);
  }

  deleteView(id: string): Promise<unknown> {
    return this.send('DELETE', `${this.base}/views/${encodeURIComponent(id)}`, null);
  }

  orderViews(ids: string[]): Promise<ViewDto[]> {
    return this.post(`${this.base}/views/order`, { ids });
  }

  private post<T>(url: string, body: unknown): Promise<T> {
    return this.send('POST', url, body);
  }

  private async send<T>(method: 'POST' | 'PUT' | 'DELETE', url: string, body: unknown): Promise<T> {
    try {
      return await firstValueFrom(this.http.request<T>(method, url, { body, context: this.context }));
    } catch (problem) {
      const said = problem instanceof HttpErrorResponse && problem.status >= 400 && problem.status < 500 ? problem.error?.title : null;
      throw new ActionRefused(typeof said === 'string' ? said : null);
    }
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
