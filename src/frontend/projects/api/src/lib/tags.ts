import { HttpClient, HttpContext, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from './api-base-url';
import { SHOWS_ITS_OWN_ERRORS } from './provide-fonti-api';

/** The six colours a tag can have (L2-077). */
export type TagColour = 'spring' | 'sky' | 'amber' | 'plum' | 'clay' | 'slate';

/** A tag of the shared catalog, with how many sources, job runs and campaigns hold it (L2-077). */
export interface TagDto {
  id: string;
  name: string;
  colour: TagColour;
  description: string | null;
  /** "owner" for a tag the owner made. */
  createdBy: string;
  /** Null for a tag from before Fonti kept the time. */
  createdAt: string | null;
  sources: number;
  jobs: number;
  campaigns: number;
}

/** What the tag dialog sends to create or change a tag. */
export interface TagDraft {
  name: string;
  colour: TagColour;
  description: string | null;
}

/** The longest name and meaning a tag can have (L2-078). */
export const TAG_NAME_MAX = 60;
export const TAG_MEANING_MAX = 200;

/** What Fonti says when a name breaks the rule, wherever a tag is typed (L2-063). */
export const TAG_NAME_RULE = 'Use 1 to 60 letters, digits, spaces or hyphens.';

const ALLOWED = /^[\p{L}\p{N}][\p{L}\p{N} -]*$/u;

/** The name as Fonti keeps it: trimmed, with single spaces and its capitals. */
export function tagName(text: string): string {
  return text.trim().replace(/\s+/g, ' ');
}

/** What two spellings of one tag share: the kept name in lower case. */
export function tagLookup(text: string): string {
  return tagName(text).toLowerCase();
}

/** How a name breaks the rule, or null: it is blank, too long, or has a character other than a letter, digit, space or hyphen. */
export function tagNameFault(text: string): 'blank' | 'long' | 'characters' | null {
  const name = tagName(text);
  if (!name) return 'blank';
  if (name.length > TAG_NAME_MAX) return 'long';
  return ALLOWED.test(name) ? null : 'characters';
}

/**
 * Why a tag cannot have this name, in the words the tag dialog shows, or null (L2-078).
 * @param tags The tags there are; another tag with the name, whatever its capitals, is a duplicate.
 * @param exceptId The tag being edited, which may keep its own name.
 */
export function tagNameProblem(text: string, tags: readonly Pick<TagDto, 'id' | 'name'>[] = [], exceptId?: string): string | null {
  switch (tagNameFault(text)) {
    case 'blank':
      return 'Give the tag a name.';
    case 'long':
      return 'Keep it to 60 characters or fewer.';
    case 'characters':
      return 'Use letters, digits, spaces or hyphens.';
  }
  const lookup = tagLookup(text);
  const other = tags.find((t) => t.id !== exceptId && tagLookup(t.name) === lookup);
  return other ? `“${other.name}” already exists.` : null;
}

/** Why a tag was not saved: what Fonti said, or null if it didn't answer. */
export class TagRefused extends Error {
  constructor(readonly reason: string | null) {
    super(reason ?? 'Fonti didn’t answer.');
  }
}

/** The shared tag catalog: list, create and edit (L2-077, L2-078). */
@Injectable({ providedIn: 'root' })
export class TagsApi {
  private readonly http = inject(HttpClient);
  private readonly base = inject(API_BASE_URL);
  private readonly context = new HttpContext().set(SHOWS_ITS_OWN_ERRORS, true);

  /** Every tag, by name, with its use across the whole catalog. */
  list(): Promise<TagDto[]> {
    return firstValueFrom(this.http.get<TagDto[]>(`${this.base}/tags`, { context: this.context }));
  }

  /** @throws TagRefused */
  create(draft: TagDraft): Promise<TagDto> {
    return this.send(this.http.post<TagDto>(`${this.base}/tags`, draft, { context: this.context }));
  }

  /** Changes the tag's name, colour and meaning on every record that holds it. @throws TagRefused */
  edit(id: string, draft: TagDraft): Promise<TagDto> {
    return this.send(this.http.put<TagDto>(`${this.base}/tags/${encodeURIComponent(id)}`, draft, { context: this.context }));
  }

  private async send(request: ReturnType<HttpClient['post']>): Promise<TagDto> {
    try {
      return (await firstValueFrom(request)) as TagDto;
    } catch (problem) {
      const error = problem instanceof HttpErrorResponse && problem.status >= 400 && problem.status < 500 ? problem.error : null;
      throw new TagRefused(typeof error?.title === 'string' ? error.title : null);
    }
  }
}
