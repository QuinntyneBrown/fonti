import type { TagColour, TagDto, TaggedKind, TaggedPageDto, TaggedRecordDto } from '@fonti/api';
import { type FakeApi, Refused } from './api';
import { queried } from './tag-queries';
import { tag } from './tags';

/** The 14 tags of the Find by tag design, in the order the catalog made them. Use is counted from RECORDS. */
const NAMES: [string, TagColour][] = [
  ['Prenatal', 'plum'],
  ['Toronto', 'sky'],
  ['EarlyON', 'spring'],
  ['Newborn', 'amber'],
  ['Postpartum', 'clay'],
  ['Free', 'spring'],
  ['Drop-in', 'slate'],
  ['Drop-ins', 'slate'],
  ['Online', 'sky'],
  ['Library', 'amber'],
  ['Peel', 'clay'],
  ['Breastfeeding', 'plum'],
  ['For fathers', 'slate'],
  ['Twins', 'amber'],
];

const ID = new Map(NAMES.map(([name], i) => [name, `tag_${String(i + 1).padStart(4, '0')}`]));
const COLOUR = new Map(NAMES);

/** The ID of one of the design's tags, such as tag_0001 for Prenatal. */
export function tagId(name: string): string {
  const id = ID.get(name);
  if (!id) throw new Error(`The design has no tag ${name}`);
  return id;
}

const PROFILE = 'Pregnancy and the early years in the GTA';
const minutesAgo = (minutes: number) => new Date(Date.now() - minutes * 60_000).toISOString();
const on = (month: number, day: number) => new Date(new Date().getFullYear(), month - 1, day, 12).toISOString();
const held = (names: string) => names.split(', ').map((name) => ({ id: tagId(name), name, colour: COLOUR.get(name)! }));

function source(n: number, title: string, address: string, tags: string, extra: Partial<TaggedRecordDto> = {}): TaggedRecordDto {
  return { kind: 'source', id: `src_000${n}`, title, status: 'approved', context: `https://${address}`, count: null, at: null, private: false, tags: held(tags), ...extra };
}

function job(n: number, title: string, minutes: number, count: number, tags: string, extra: Partial<TaggedRecordDto> = {}): TaggedRecordDto {
  return { kind: 'job', id: `run_000${n}`, title, status: 'succeeded', context: null, count, at: minutesAgo(minutes), private: false, tags: held(tags), ...extra };
}

function campaign(n: number, status: string, count: number, at: string, tags: string): TaggedRecordDto {
  return { kind: 'campaign', id: `cmp_000${n}`, title: PROFILE, status, context: `Campaign ${n}`, count, at, private: false, tags: held(tags) };
}

/**
 * The 14 records of the Find by tag design, as Fonti lists them: 7 sources by name, 4 job runs
 * and 3 campaigns from the newest. Prenatal and Toronto together find 5; leaving out Online, 3;
 * any of the two without Online, 8.
 */
export const RECORDS: TaggedRecordDto[] = [
  source(5, 'Brampton Library · storytimes', 'bramptonlibrary.example/events', 'Library, Peel, Drop-ins, Newborn', { status: 'needs-attention' }),
  source(3, 'EarlyON Toronto · programs', 'toronto.example/data/earlyon', 'EarlyON, Toronto, Drop-in, Free, Newborn'),
  source(6, 'La Leche League Canada · online meetings', 'lllc.example/meetings', 'Breastfeeding, Online, Postpartum'),
  source(2, 'Mount Sinai · prenatal classes', 'sinaihealth.example/patient-education', 'Prenatal, Toronto, Online', { private: true }),
  source(4, 'Peel Public Health · prenatal classes', 'peelregion.example/health', 'Prenatal, Peel, Free', { status: 'needs-attention' }),
  source(1, 'Toronto Public Health · prenatal classes', 'torontopublichealth.example/prenatal', 'Prenatal, Toronto, Free'),
  source(7, 'Toronto Public Library · events', 'torontopubliclibrary.example/rss', 'Library, Toronto, Drop-in, Free', { status: 'proposed' }),
  job(2, 'Mount Sinai · prenatal classes', 20, 0, 'Prenatal, Toronto, Online', { status: 'failed', context: 'HTTP 403 Forbidden' }),
  job(3, 'EarlyON Toronto · programs', 25, 506, 'EarlyON, Toronto'),
  job(1, 'Toronto Public Health · prenatal classes', 30, 14, 'Prenatal, Toronto'),
  job(4, 'Peel Public Health · prenatal classes', 35, 12, 'Prenatal, Peel'),
  campaign(3, 'running', 233, on(12, 15), 'Prenatal, Toronto, Free'),
  campaign(2, 'finished', 17, on(11, 24), 'Postpartum, Breastfeeding, Newborn, Online'),
  campaign(1, 'stopped', 9, on(11, 3), 'Peel, Drop-ins, Drop-in'),
];

/** What GET /api/tags answers for the design: each tag with how many of RECORDS hold it. */
export const DESIGN_TAGS: TagDto[] = NAMES.map(([name, colour]) => {
  const uses = (kind: TaggedKind) => RECORDS.filter((r) => r.kind === kind && r.tags.some((t) => t.name === name)).length;
  return tag(tagId(name), name, colour, { sources: uses('source'), jobs: uses('job'), campaigns: uses('campaign') });
});

const PAGE = 50;
const listed = (value: string | null) => (value ? value.split(',') : []);

/** What Fonti answers to a search of these records, by the rules of L2-079. It refuses a tag that is not one, and answers a typed query from `tag-queries.ts`. */
export function findTagged(
  query: URLSearchParams,
  records: readonly TaggedRecordDto[] = RECORDS,
  tags: readonly Pick<TagDto, 'id'>[] = DESIGN_TAGS,
): TaggedPageDto | Refused {
  const [has, not, kinds] = [listed(query.get('has')), listed(query.get('not')), listed(query.get('kinds'))];
  // With a typed query the tags of the pills are not read (L2-081).
  const typed = query.has('query') ? queried(query.get('query')!) : null;
  if (typed instanceof Refused) return typed;
  if (!typed && [...has, ...not].some((id) => !tags.some((t) => t.id === id))) return new Refused('No tag with that ID.');
  const text = (query.get('search') ?? '').toLowerCase();
  const chosen = (record: TaggedRecordDto) => {
    const ids = record.tags.map((t) => t.id);
    if (not.some((id) => ids.includes(id))) return false;
    return !has.length || (query.get('match') === 'any' ? has.some((id) => ids.includes(id)) : has.every((id) => ids.includes(id)));
  };
  const keeps = typed ?? chosen;
  const found = records.filter((record) => keeps(record) && (!text || record.title.toLowerCase().includes(text) || record.tags.some((t) => t.name.toLowerCase().includes(text))));
  const of = (kind: TaggedKind) => found.filter((r) => r.kind === kind).length;
  const wanted = found.filter((r) => !kinds.length || kinds.includes(r.kind));
  const pages = Math.max(1, Math.ceil(wanted.length / PAGE));
  const page = Math.min(Math.max(Number(query.get('page') ?? 1), 1), pages);
  return {
    sources: of('source'),
    jobs: of('job'),
    campaigns: of('campaign'),
    matching: wanted.length,
    empty: records.length === 0,
    page,
    pages,
    rows: wanted.slice((page - 1) * PAGE, page * PAGE),
  };
}

/** Fills the fake API with the design's tags and records, searched as Fonti searches them. */
export function fillTagged(api: FakeApi, records: readonly TaggedRecordDto[] = RECORDS): void {
  api.json('GET', '/api/tags', DESIGN_TAGS);
  api.answer('GET', '/api/tagged', (query) => findTagged(query, records));
}
