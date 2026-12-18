import { HttpClient, HttpContext, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, firstValueFrom } from 'rxjs';
import { API_BASE_URL } from './api-base-url';
import { SHOWS_ITS_OWN_ERRORS } from './provide-fonti-api';
import { type TagDto, TagRefused } from './tags';

/** A saved view of Sources that filters by a tag (L2-069). */
export interface ViewReferenceDto {
  name: string;
  /** The view shows sources without the tag; otherwise it shows sources with it. */
  leavesOut: boolean;
}

/** What merging or deleting a tag would touch, read before the owner confirms (L2-082). */
export interface TagUseDto {
  /** Each other tag that shares a record with the tag, and how many sources, job runs and campaigns hold both. */
  shared: { id: string; records: number }[];
  /** The saved views that filter by the tag. */
  views: ViewReferenceDto[];
}

/** How many records of each kind lost a deleted tag, and the saved views that still filter by it. */
export interface TagDeletedDto {
  sources: number;
  jobs: number;
  campaigns: number;
  views: ViewReferenceDto[];
}

/** Merges one tag into another and deletes a tag (L2-082). Neither removes a source, a job run or a campaign. */
@Injectable({ providedIn: 'root' })
export class TagRemovalApi {
  private readonly http = inject(HttpClient);
  private readonly base = inject(API_BASE_URL);
  private readonly context = new HttpContext().set(SHOWS_ITS_OWN_ERRORS, true);

  /** @throws TagRefused */
  use(id: string): Promise<TagUseDto> {
    return this.send(this.http.get<TagUseDto>(`${this.at(id)}/use`, { context: this.context }));
  }

  /**
   * Makes every record that holds the tag hold `into` in its place, once, and removes the tag.
   * @returns The tag that stays, with its use after the merge.
   * @throws TagRefused
   */
  merge(id: string, into: string): Promise<TagDto> {
    return this.send(this.http.post<TagDto>(`${this.at(id)}/merge`, { into }, { context: this.context }));
  }

  /** Removes the tag from the catalog and from every record that holds it. @throws TagRefused */
  remove(id: string): Promise<TagDeletedDto> {
    return this.send(this.http.delete<TagDeletedDto>(this.at(id), { context: this.context }));
  }

  private at(id: string): string {
    return `${this.base}/tags/${encodeURIComponent(id)}`;
  }

  private async send<T>(request: Observable<T>): Promise<T> {
    try {
      return await firstValueFrom(request);
    } catch (problem) {
      const error = problem instanceof HttpErrorResponse && problem.status >= 400 && problem.status < 500 ? problem.error : null;
      throw new TagRefused(typeof error?.title === 'string' ? error.title : null);
    }
  }
}
