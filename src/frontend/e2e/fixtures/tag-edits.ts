import type { TagDto, TaggedKind, TaggedRecordDto, TaggedTagDto } from '@fonti/api';
import { type FakeApi, Refused } from './api';
import { DESIGN_TAGS, RECORDS, findTagged } from './tagged';
import { tag } from './tags';

/** The most tags a record holds (L2-077). */
const MOST = 20;

/**
 * A catalog that keeps what a test changes, as Fonti's does (L2-077, L2-080): the design's tags
 * and records, the search over them, and the two routes that put a tag on a record and take one
 * off. A tag that is assigned by a new name is made Slate, with no description.
 */
export class FakeTagCatalog {
  readonly records: TaggedRecordDto[];
  private readonly made: TagDto[];

  constructor(
    private readonly api: FakeApi,
    records: readonly TaggedRecordDto[] = RECORDS,
  ) {
    this.records = records.map((record) => ({ ...record, tags: [...record.tags] }));
    this.made = DESIGN_TAGS.map((t) => ({ ...t }));
    // A tag that only a test's own records hold is a tag too.
    for (const held of this.records.flatMap((r) => r.tags)) {
      if (!this.made.some((t) => t.id === held.id)) this.made.push(tag(held.id, held.name, held.colour));
    }
    this.serve();
  }

  /** Every tag by name, with how many of the records hold it now. */
  get tags(): TagDto[] {
    const uses = (id: string, kind: TaggedKind) => this.records.filter((r) => r.kind === kind && r.tags.some((t) => t.id === id)).length;
    return this.made
      .map((t) => ({ ...t, sources: uses(t.id, 'source'), jobs: uses(t.id, 'job'), campaigns: uses(t.id, 'campaign') }))
      .sort((a, b) => a.name.localeCompare(b.name, undefined, { sensitivity: 'base' }));
  }

  /** The names of the record's tags, in the order they were assigned. */
  held(id: string): string[] {
    return this.record(id).tags.map((t) => t.name);
  }

  record(id: string): TaggedRecordDto {
    const found = this.records.find((r) => r.id === id);
    if (!found) throw new Error(`No record ${id}`);
    return found;
  }

  /** Answers every route again as Fonti does, after a test made one fail. */
  serve(): void {
    this.api.answer('GET', '/api/tags', () => this.tags);
    this.api.answer('GET', '/api/tagged', (query) => findTagged(query, this.records, this.made));
    for (const record of this.records) {
      this.api.answer('POST', path(record), (_, sent) => this.assign(record, (sent as { name?: string }).name ?? ''));
      for (const t of this.made) this.serveRemoval(record, t.id);
    }
  }

  private serveRemoval(record: TaggedRecordDto, tagId: string): void {
    this.api.answer('DELETE', `${path(record)}/${tagId}`, () => {
      record.tags = record.tags.filter((t) => t.id !== tagId);
      return record.tags;
    });
  }

  private assign(record: TaggedRecordDto, name: string): TaggedTagDto[] | Refused {
    const kept = name.trim().replace(/\s+/g, ' ');
    let found = this.made.find((t) => t.name.toLowerCase() === kept.toLowerCase());
    if (record.tags.some((t) => t.id === found?.id)) return record.tags;
    if (record.tags.length >= MOST) return new Refused('A record can have at most 20 tags.');
    if (!found) {
      found = tag(`tag_${String(this.made.length + 1).padStart(4, '0')}`, kept, 'slate', { createdAt: new Date().toISOString() });
      this.made.push(found);
      for (const each of this.records) this.serveRemoval(each, found.id);
    }
    record.tags = [...record.tags, { id: found.id, name: found.name, colour: found.colour }];
    return record.tags;
  }
}

/** The route that changes a record's tags, such as /api/tagged/source/src_0001. */
export function path(record: Pick<TaggedRecordDto, 'kind' | 'id'>): string {
  return `/api/tagged/${record.kind}/${record.id}`;
}
