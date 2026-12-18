import { TAGGED_KINDS, type TaggedKind } from '@fonti/api';
import { count } from '@fonti/components';

/**
 * The tags a search asks for (L2-079), as plain data: the IDs of the tags a record must have, the
 * IDs of the tags to leave out, and whether any of the needed tags is enough. A tag is on one
 * side at most.
 */
export interface TagFilter {
  readonly has: readonly string[];
  readonly not: readonly string[];
  readonly any: boolean;
}

export const NO_TAGS: TagFilter = { has: [], not: [], any: false };

const chosen = (filter: TagFilter, id: string) => filter.has.includes(id) || filter.not.includes(id);

/** The record must have this tag. A tag that is already chosen stays where it is. */
export function need(filter: TagFilter, id: string): TagFilter {
  return chosen(filter, id) ? filter : { ...filter, has: [...filter.has, id] };
}

/** Records with this tag are left out. */
export function leaveOut(filter: TagFilter, id: string): TagFilter {
  return chosen(filter, id) ? filter : { ...filter, not: [...filter.not, id] };
}

/** The tag is no longer asked for, on either side. */
export function drop(filter: TagFilter, id: string): TagFilter {
  return { ...filter, has: filter.has.filter((t) => t !== id), not: filter.not.filter((t) => t !== id) };
}

/** Removes the last tag chosen: a left-out tag first, as they show last. */
export function dropLast(filter: TagFilter): TagFilter {
  return filter.not.length ? { ...filter, not: filter.not.slice(0, -1) } : { ...filter, has: filter.has.slice(0, -1) };
}

/** Keeps only the tags that `known` says exist: a tag that was deleted or merged away leaves the search. */
export function keep(filter: TagFilter, known: (id: string) => boolean): TagFilter {
  return filter.has.every(known) && filter.not.every(known) ? filter : { ...filter, has: filter.has.filter(known), not: filter.not.filter(known) };
}

/** The search read as a query, such as `tags has all ("Prenatal", "Toronto") and not tags has "Online"`. */
export function queryLine(filter: TagFilter, name: (id: string) => string): string {
  const quoted = (id: string) => `"${name(id)}"`;
  const parts: string[] = [];
  if (filter.has.length === 1) parts.push(`tags has ${quoted(filter.has[0])}`);
  else if (filter.has.length) parts.push(`tags has ${filter.any ? 'any' : 'all'} (${filter.has.map(quoted).join(', ')})`);
  parts.push(...filter.not.map((id) => `not tags has ${quoted(id)}`));
  return parts.join(' and ') || 'No tags chosen — showing everything';
}

/** Such as "‘Prenatal’, ‘Toronto’ and ‘Free’". */
export function tagNames(ids: readonly string[], word: string, name: (id: string) => string): string {
  const quoted = ids.map((id) => `‘${name(id)}’`);
  return quoted.length < 2 ? (quoted[0] ?? '') : `${quoted.slice(0, -1).join(', ')} ${word} ${quoted.at(-1)}`;
}

const KIND_WORDS: Record<TaggedKind, string> = { source: 'sources', job: 'jobs', campaign: 'campaigns' };

/** The result in words, such as "3 records tagged with all of ‘Prenatal’ and ‘Toronto’, leaving out ‘Online’ · sources and jobs only". */
export function summary(records: number, filter: TagFilter, text: string, kinds: readonly TaggedKind[], name: (id: string) => string): string {
  let line = `${count(records)} ${records === 1 ? 'record' : 'records'}`;
  if (!filter.has.length) line += filter.not.length ? '' : ', no tags chosen';
  else if (filter.has.length === 1) line += ` tagged with ‘${name(filter.has[0])}’`;
  else line += ` tagged with ${filter.any ? 'any' : 'all'} of ${tagNames(filter.has, filter.any ? 'or' : 'and', name)}`;
  if (filter.not.length) line += `, leaving out ${tagNames(filter.not, 'and', name)}`;
  if (text) line += `, matching “${text}”`;
  if (kinds.length < TAGGED_KINDS.length) line += ` · ${kinds.map((kind) => KIND_WORDS[kind]).join(' and ')} only`;
  return line;
}
