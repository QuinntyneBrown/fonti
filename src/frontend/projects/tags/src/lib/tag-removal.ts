import type { TagDto, TagUseDto } from '@fonti/api';
import { plural } from '@fonti/components';
import type { TagFilter } from './tag-filter';

/** A piece of a sentence; a tag's name is strong. */
export interface Words {
  text: string;
  strong?: boolean;
}

const byName = (a: TagDto, b: TagDto) => a.name.localeCompare(b.name, undefined, { sensitivity: 'base' });
const singular = (name: string) => name.toLowerCase().replace(/s$/, '');

/** How many sources, job runs and campaigns hold the tag. */
export function records(tag: TagDto): number {
  return tag.sources + tag.jobs + tag.campaigns;
}

/** The tags a tag can be merged into: every other tag, by name (L2-082). */
export function mergeInto(tag: TagDto, tags: readonly TagDto[]): TagDto[] {
  return tags.filter((other) => other.id !== tag.id).sort(byName);
}

/** Where Merge into starts: the tag whose name is the same but for a final "s", or else the first. */
export function nearestTag(tag: TagDto, others: readonly TagDto[]): TagDto | undefined {
  return others.find((other) => singular(other.name) === singular(tag.name)) ?? others[0];
}

/**
 * What a merge will do, said before it is confirmed: how many records change, how many hold both
 * tags already, and which tag stays.
 * @param use What Fonti counted for `tag`.
 */
export function mergeEffect(tag: TagDto, into: TagDto, use: TagUseDto): Words[] {
  const [held, both] = [records(tag), use.shared.find((shared) => shared.id === into.id)?.records ?? 0];
  const stays: Words[] = [{ text: into.name, strong: true }, { text: ' stays; ' }, { text: tag.name, strong: true }, { text: ' is removed.' }];
  if (!held) return [{ text: `Nothing is tagged with ${tag.name}, so no records change. ` }, ...stays];
  const shared = both ? ` ${both} already ${both === 1 ? 'has' : 'have'} both, so ${both === 1 ? 'it keeps' : 'they keep'} one.` : '';
  return [{ text: `${plural(held, 'record', 'records')} will change to ` }, { text: into.name, strong: true }, { text: `.${shared} ` }, ...stays];
}

/** What a delete will do, said before it is confirmed: what loses the tag, and that every record stays. */
export function deleteEffect(tag: TagDto): string {
  const loses = records(tag)
    ? `${plural(tag.sources, 'source', 'sources')}, ${plural(tag.jobs, 'job', 'jobs')} and ${plural(tag.campaigns, 'campaign', 'campaigns')} will lose this tag.`
    : 'Nothing is tagged with it.';
  return `${loses} Every record stays — only the tag goes.`;
}

/** The search after `from` was merged into `into`: it asks for `into` where it asked for `from`, as a needed tag if it is now on both sides. */
export function swapped(filter: TagFilter, from: string, into: string): TagFilter {
  const swap = (ids: readonly string[]) => [...new Set(ids.map((id) => (id === from ? into : id)))];
  const has = swap(filter.has);
  return { ...filter, has, not: swap(filter.not).filter((id) => !has.includes(id)) };
}
