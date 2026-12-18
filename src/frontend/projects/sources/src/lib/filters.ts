import type { SourceChoicesDto, SourceLineDto } from '@fonti/api';
import type { SourceMarks } from '@fonti/components';
import { TYPE_NAMES } from './words';

export interface Choice {
  value: string;
  label: string;
}

/** A filter of the Sources screen beyond the Type, Topic and Category menus (L2-066). */
export interface FilterField {
  key: string;
  label: string;
  values(choices: SourceChoicesDto | undefined): Choice[];
}

const fixed = (choices: Choice[]) => () => choices;

export const STATES: Choice[] = [
  { value: 'proposed', label: 'Awaiting review' },
  { value: 'approved', label: 'Approved' },
  { value: 'rejected', label: 'Rejected' },
  { value: 'retired', label: 'Retired' },
];

export const HEALTH: Choice[] = [
  { value: 'working', label: 'Working' },
  { value: 'failing', label: 'Failing' },
  { value: 'attention', label: 'Needs attention' },
  { value: 'neverRun', label: 'Never run' },
];

export const VISIBILITY: Choice[] = [
  { value: 'public', label: 'Public' },
  { value: 'private', label: 'Private' },
  { value: 'unknown', label: 'Not decided' },
];

const RATINGS: Choice[] = [1, 2, 3, 4, 5].map((n) => ({ value: String(n), label: n === 1 ? '1 star' : `${n} stars` }));

/** The filters the Add filter dialog offers, in its order. */
export const FILTER_FIELDS: FilterField[] = [
  { key: 'visibility', label: 'Visibility', values: fixed(VISIBILITY) },
  { key: 'health', label: 'Health', values: fixed(HEALTH) },
  { key: 'state', label: 'Review state', values: fixed(STATES) },
  { key: 'favourite', label: 'Favourite', values: fixed([{ value: 'true', label: 'Favourite' }]) },
  { key: 'troubleshooting', label: 'Troubleshooting', values: fixed([{ value: 'true', label: 'Needs troubleshooting' }]) },
  { key: 'tag', label: 'Tag', values: (choices) => (choices?.tags ?? []).map((tag) => ({ value: tag, label: `#${tag}` })) },
  { key: 'collection', label: 'Collection', values: (choices) => (choices?.collections ?? []).map((c) => ({ value: c.id, label: c.name })) },
  { key: 'rating', label: 'Rating', values: fixed(RATINGS) },
  {
    key: 'access',
    label: 'Access',
    values: fixed([
      { value: 'open', label: 'Open' },
      { value: 'apiKey', label: 'API key' },
      { value: 'signIn', label: 'Sign-in' },
    ]),
  },
];

/** The keys the chips show: every filter but the three menus, which show their own choice. */
export const CHIP_KEYS = [...FILTER_FIELDS.map((f) => f.key), 'domain', 'changed'];

/** What changed since the last visit, for ?changed=recovered&since=… (L2-073). */
export const CHANGES: Record<string, string> = {
  found: 'Found',
  attention: 'Stopped working',
  recovered: 'Recovered',
  scoreMoved: 'Score moved 20 or more',
};

/** The address's keys behind each filter that the server counts on its own (L2-066). */
export const FILTER_PARAMS: Record<string, string[]> = {
  score: ['scoreMin', 'scoreMax'],
  found: ['foundFrom', 'foundTo'],
  ran: ['ranFrom', 'ranTo'],
  changed: ['changed', 'since'],
};

/** Ranges of the address, such as ?scoreMin=60 (L2-066). */
export const RANGES: Record<string, string> = {
  scoreMin: 'Score at least',
  scoreMax: 'Score at most',
  foundFrom: 'Found from',
  foundTo: 'Found until',
  ranFrom: 'Last ran from',
  ranTo: 'Last ran until',
};

/** How a value reads, such as Private for visibility=private. */
export function valueLabel(key: string, value: string, choices: SourceChoicesDto | undefined): string {
  if (key === 'type') return TYPE_NAMES[value as keyof typeof TYPE_NAMES] ?? value;
  if (key === 'topic') return choices?.topics.find((t) => t.slug === value)?.name ?? value;
  if (key === 'domain' || key === 'category') return value;
  const field = FILTER_FIELDS.find((f) => f.key === key);
  return field?.values(choices).find((choice) => choice.value === value)?.label ?? value;
}

export function fieldLabel(key: string): string {
  return (
    FILTER_FIELDS.find((f) => f.key === key)?.label ??
    RANGES[key] ??
    { type: 'Type', topic: 'Topic', category: 'Category', domain: 'Domain' }[key] ??
    key
  );
}

/** A filter as a chip reads, such as "Visibility is not Private" or "Health is Failing or Needs attention". */
export function describe(key: string, raw: string, choices: SourceChoicesDto | undefined): string {
  if (RANGES[key]) return `${RANGES[key]} ${raw}`;
  if (key === 'changed') return `${CHANGES[raw] ?? raw} since your last visit`;
  const values = raw.split(',').filter(Boolean);
  const not = values.every((value) => value.startsWith('!'));
  const words = values.map((value) => valueLabel(key, value.replace(/^!/, ''), choices)).join(not ? ' nor ' : ' or ');
  return `${fieldLabel(key)} is ${not ? 'not ' : ''}${words}`;
}

/** The marks a row shows (L2-063, L2-064, L2-072, L2-074). */
export function marks(line: SourceLineDto, now = Date.now()): SourceMarks {
  const flags: string[] = [];
  if (line.troubleshooting) flags.push('Needs troubleshooting');
  if (line.attentionSince) {
    const days = Math.floor((now - Date.parse(line.attentionSince)) / 86_400_000);
    if (days >= 7) flags.push(`Failing for ${days} days`);
  }
  const shown = ['name', 'url'];
  const other = (line.matchedIn ?? []).filter((field) => !shown.includes(field));
  return {
    favourite: line.favourite,
    score: line.score === null ? 'Not scored' : `Score ${line.score}${line.scoreSet ? ', set by you' : ''}`,
    scoreValue: line.score,
    visibility: line.visibility === 'unknown' ? 'Visibility not decided' : valueLabel('visibility', line.visibility, undefined),
    tags: line.tags,
    flags,
    matched: other.length ? `Matched in ${other.join(', ')}` : undefined,
  };
}
