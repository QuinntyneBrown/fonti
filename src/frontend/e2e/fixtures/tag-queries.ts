import type { TaggedRecordDto } from '@fonti/api';
import { Refused } from './api';

/** The query of the Find by tag design: both tags, on a source or on a job that failed. */
export const EXAMPLE =
  'tags has all ("Prenatal", "Toronto") and (kind = source or status = failed)';

const has = (record: TaggedRecordDto, ...names: string[]) =>
  names.every((name) => record.tags.some((tag) => tag.name === name));
const both = (record: TaggedRecordDto) => has(record, 'Prenatal', 'Toronto');
const either = (record: TaggedRecordDto) => has(record, 'Prenatal') || has(record, 'Toronto');
const refused = (why: string, position: number) => new Refused(why, 400, { position });

/**
 * The queries the browser tests type, each with what Fonti makes of it: the records it keeps, or
 * why it refuses it and where (L2-081). The fake API does not read the language: Fonti's own
 * tests prove that. A query that is not listed here fails its test.
 */
const QUERIES: Record<string, ((record: TaggedRecordDto) => boolean) | Refused> = {
  '': () => true,
  'tags has all ("Prenatal", "Toronto")': both,
  'tags has any ("Prenatal", "Toronto") and not tags has "Online"': (record) =>
    either(record) && !has(record, 'Online'),
  [EXAMPLE]: (record) => both(record) && (record.kind === 'source' || record.status === 'failed'),
  'tags has "Twins"': (record) => has(record, 'Twins'),
  'tags has all ("Prenatal", "Toronot") and not': refused('No tag called “Toronot”', 27),
  'tags has "Prenatal" and colour = plum': refused(
    'Unknown field “colour”. Use tags, kind, title or status',
    25,
  ),
  'kind = job and title ~ "prenatal classes': refused('This quote is never closed', 24),
  'tags has "Prenatal" and': refused('The query ends too early', 24),
};

/** What Fonti makes of a typed query. */
export function queried(text: string): ((record: TaggedRecordDto) => boolean) | Refused {
  const made = QUERIES[text.trimEnd()];
  if (!made)
    throw new Error(
      `The fake API has no answer for the query ${text}. Add it to fixtures/tag-queries.ts.`,
    );
  return made;
}
