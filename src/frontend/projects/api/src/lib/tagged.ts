import { HttpClient, HttpContext, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from './api-base-url';
import { SHOWS_ITS_OWN_ERRORS } from './provide-fonti-api';
import type { TagColour } from './tags';

/** What a tag can be put on (L2-077). A job is a run kept in Jobs. */
export type TaggedKind = 'source' | 'job' | 'campaign';

/** The kinds in the order Find by tag lists them. */
export const TAGGED_KINDS: readonly TaggedKind[] = ['source', 'job', 'campaign'];

/** A tag as a record shows it. */
export interface TaggedTagDto {
  id: string;
  name: string;
  colour: TagColour;
}

/** A source, a job run or a campaign that a search by tag found (L2-079). */
export interface TaggedRecordDto {
  kind: TaggedKind;
  id: string;
  /** A source's name, a job's source's name, or a campaign's profile's name. */
  title: string;
  /** A source: needs-attention, proposed, approved, rejected or retired. A job: its result, such as succeeded or nothing-new. A campaign: running, waiting, stopping, stopped or finished. */
  status: string;
  /** A source's address, why a job failed, or which campaign it is, such as "Campaign 3". */
  context: string | null;
  /** The events a job wrote, or the sources a campaign found. */
  count: number | null;
  /** When a job or a campaign started. */
  at: string | null;
  /** A source the owner marked private (L2-074). */
  private: boolean;
  /** Its tags, in the order they were assigned. */
  tags: TaggedTagDto[];
}

/** One page of a search by tag. */
export interface TaggedPageDto {
  /** The sources that match, whether or not sources were asked for; so with jobs and campaigns. */
  sources: number;
  jobs: number;
  campaigns: number;
  /** The matching records of the kinds that were asked for. */
  matching: number;
  /** The catalog holds no source, no job run and no campaign. */
  empty: boolean;
  page: number;
  pages: number;
  rows: TaggedRecordDto[];
}

/** A search by tag. Something else than the tag picker, such as a typed query, can make one too. */
export interface TaggedSearch {
  /** The IDs of the tags a record must have. */
  has: readonly string[];
  /** The IDs of the tags to leave out. A left-out tag always wins. */
  not: readonly string[];
  /** A record needs any of `has`, not all of them. */
  any: boolean;
  /** Kept if a record's title or the name of one of its tags contains it. */
  text: string;
  /** The kinds whose rows are wanted. */
  kinds: readonly TaggedKind[];
  page: number;
  /** The search as a typed query (L2-081), which Fonti reads in place of `has`, `not` and `any`; null to search by those. */
  query: string | null;
}

/** Why Fonti could not read a typed query (L2-081). */
export interface QueryRefusal {
  /** What is wrong, in Fonti's words. */
  message: string;
  /** The number of the character where it is wrong, counted from 1. */
  position: number;
}

/** Why a search has no result: Fonti did not answer, it could not read the query, or it answered with another error. */
export class SearchFailed extends Error {
  constructor(
    readonly offline: boolean,
    readonly refused: QueryRefusal | null = null,
  ) {
    super(offline ? 'Fonti didn’t answer.' : 'The search failed.');
  }
}

/** Finds sources, job runs and campaigns by their tags (L2-079). */
@Injectable({ providedIn: 'root' })
export class TaggedApi {
  private readonly http = inject(HttpClient);
  private readonly base = inject(API_BASE_URL);
  private readonly context = new HttpContext().set(SHOWS_ITS_OWN_ERRORS, true);

  /** @throws SearchFailed */
  async find(search: TaggedSearch): Promise<TaggedPageDto> {
    const params: Record<string, string> = {};
    if (search.query !== null) params['query'] = search.query;
    else {
      if (search.has.length) params['has'] = search.has.join(',');
      if (search.not.length) params['not'] = search.not.join(',');
      if (search.any) params['match'] = 'any';
    }
    if (search.text) params['search'] = search.text;
    if (search.kinds.length && search.kinds.length < TAGGED_KINDS.length) params['kinds'] = search.kinds.join(',');
    if (search.page > 1) params['page'] = String(search.page);
    try {
      return await firstValueFrom(this.http.get<TaggedPageDto>(`${this.base}/tagged`, { params, context: this.context }));
    } catch (problem) {
      if (!(problem instanceof HttpErrorResponse)) throw new SearchFailed(false);
      const why = problem.error as { title?: unknown; position?: unknown } | null;
      const refused = problem.status === 400 && typeof why?.title === 'string' && typeof why.position === 'number' ? { message: why.title, position: why.position } : null;
      throw new SearchFailed(problem.status === 0, refused);
    }
  }
}
