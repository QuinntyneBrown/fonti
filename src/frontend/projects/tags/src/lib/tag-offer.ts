import { MOST_TAGS_ON_A_RECORD, type TagDto, type TaggedTagDto, tagLookup, tagName, tagNameFault } from '@fonti/api';
import { used } from './tag-picker';

/** The most tags the editor offers at once. */
const OFFERED = 6;

/** What the editor of a record's tags offers for the text typed in it (L2-080). */
export interface Offer {
  /** Up to six tags the record does not hold whose name contains the text: the most used first, then by name. */
  tags: TagDto[];
  /** The name a new tag would have, when the text passes the name rule and no tag has it. */
  create: string | null;
  /** Why the text, or anything, cannot be added. */
  problem: string | null;
}

/**
 * @param tags Every tag there is.
 * @param held The record's tags.
 */
export function offer(tags: readonly TagDto[], held: readonly TaggedTagDto[], text: string): Offer {
  if (held.length >= MOST_TAGS_ON_A_RECORD) {
    return { tags: [], create: null, problem: `A record can have at most ${MOST_TAGS_ON_A_RECORD} tags. Remove one to add another.` };
  }
  const [name, lookup] = [tagName(text), tagLookup(text)];
  const has = new Set(held.map((tag) => tag.id));
  const found = tags
    .filter((tag) => !has.has(tag.id) && tag.name.toLowerCase().includes(lookup))
    .sort((a, b) => used(b) - used(a) || a.name.localeCompare(b.name, undefined, { sensitivity: 'base' }))
    .slice(0, OFFERED);
  if (!name) return { tags: found, create: null, problem: null };
  switch (tagNameFault(text)) {
    case 'long':
      return { tags: [], create: null, problem: 'Keep it to 60 characters or fewer.' };
    case 'characters':
      return { tags: [], create: null, problem: 'Use letters, digits, spaces or hyphens.' };
  }
  const on = held.find((tag) => tagLookup(tag.name) === lookup);
  if (on) return { tags: found, create: null, problem: `“${on.name}” is already on this record.` };
  return { tags: found, create: tags.some((tag) => tagLookup(tag.name) === lookup) ? null : name, problem: null };
}
