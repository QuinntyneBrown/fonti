import { HttpClient, HttpContext, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from './api-base-url';
import { SHOWS_ITS_OWN_ERRORS } from './provide-fonti-api';
import type { TaggedKind, TaggedTagDto } from './tagged';

/** The most tags a source, a job run or a campaign can hold (L2-077). */
export const MOST_TAGS_ON_A_RECORD = 20;

/** Why a record's tags were not changed: what Fonti said, if it said anything, or that it did not answer. */
export class TagChangeFailed extends Error {
  constructor(
    readonly reason: string | null,
    readonly offline: boolean,
  ) {
    super(reason ?? (offline ? 'Fonti didn’t answer.' : 'The change failed.'));
  }
}

/** Changes the tags of one source, job run or campaign (L2-077, L2-080). Each answer is the record's tags in the order they were assigned. */
@Injectable({ providedIn: 'root' })
export class RecordTagsApi {
  private readonly http = inject(HttpClient);
  private readonly base = inject(API_BASE_URL);
  private readonly context = new HttpContext().set(SHOWS_ITS_OWN_ERRORS, true);

  /**
   * Assigns the tag with that name, whatever its capitals, making it if there is none: Slate, with no description.
   * A tag the record holds already changes nothing, so the same change can be sent again.
   * @throws TagChangeFailed
   */
  add(kind: TaggedKind, id: string, name: string): Promise<TaggedTagDto[]> {
    return this.send(this.http.post<TaggedTagDto[]>(this.route(kind, id), { name }, { context: this.context }));
  }

  /** Takes the tag off the record. The tag stays in the catalog. @throws TagChangeFailed */
  remove(kind: TaggedKind, id: string, tagId: string): Promise<TaggedTagDto[]> {
    return this.send(this.http.delete<TaggedTagDto[]>(`${this.route(kind, id)}/${encodeURIComponent(tagId)}`, { context: this.context }));
  }

  private route(kind: TaggedKind, id: string): string {
    return `${this.base}/tagged/${kind}/${encodeURIComponent(id)}`;
  }

  private async send(request: ReturnType<HttpClient['post']>): Promise<TaggedTagDto[]> {
    try {
      return (await firstValueFrom(request)) as TaggedTagDto[];
    } catch (problem) {
      const status = problem instanceof HttpErrorResponse ? problem.status : -1;
      const said = status >= 400 && status < 500 ? (problem as HttpErrorResponse).error : null;
      throw new TagChangeFailed(typeof said?.title === 'string' ? said.title : null, status === 0);
    }
  }
}
