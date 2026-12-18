import type { TagDeletedDto, TagDto, TagUseDto, TaggedKind, TaggedRecordDto, ViewReferenceDto } from '@fonti/api';
import { type FakeApi, Refused } from './api';
import { DESIGN_TAGS, RECORDS, findTagged, tagId } from './tagged';

/**
 * The design's 14 tags and 14 records as a catalog that a merge or a delete changes (L2-082), so
 * that what the screen reads afterwards, and after the page is loaded again, is what Fonti would
 * answer. `canMerge` and `canDelete` say which changes the test lets Fonti do.
 */
export class FakeTagCatalog {
  private records: TaggedRecordDto[] = RECORDS.map((record) => ({ ...record, tags: [...record.tags] }));
  private tags: TagDto[] = DESIGN_TAGS.map((tag) => ({ ...tag }));

  /**
   * @param views By tag name, the saved views that filter by it.
   */
  constructor(
    private readonly api: FakeApi,
    private readonly views: Record<string, ViewReferenceDto[]> = {},
  ) {
    api.answer('GET', '/api/tags', () => this.list());
    api.answer('GET', '/api/tagged', (query) => {
      const asked = [...(query.get('has') ?? '').split(','), ...(query.get('not') ?? '').split(',')].filter(Boolean);
      return asked.every((id) => this.tags.some((tag) => tag.id === id)) ? findTagged(query, this.records) : new Refused('No tag with that ID.');
    });
    for (const tag of this.tags) {
      api.answer('GET', `/api/tags/${tag.id}/use`, () => this.use(tag.name));
    }
  }

  /** Every tag there is now, each with how many records hold it. */
  list(): TagDto[] {
    const uses = (id: string, kind: TaggedKind) => this.records.filter((r) => r.kind === kind && r.tags.some((t) => t.id === id)).length;
    return this.tags.map((tag) => ({ ...tag, sources: uses(tag.id, 'source'), jobs: uses(tag.id, 'job'), campaigns: uses(tag.id, 'campaign') }));
  }

  /** What GET /api/tags/{id}/use answers: the records the tag shares with each other tag, and the saved views that filter by it. */
  use(name: string): TagUseDto {
    const id = tagId(name);
    const shared = new Map<string, number>();
    for (const record of this.records.filter((r) => r.tags.some((t) => t.id === id))) {
      for (const other of record.tags.filter((t) => t.id !== id)) shared.set(other.id, (shared.get(other.id) ?? 0) + 1);
    }
    return { shared: [...shared].map(([other, records]) => ({ id: other, records })), views: this.views[name] ?? [] };
  }

  /** Lets POST /api/tags/{from}/merge merge the one tag into the other, as Fonti does. The path it answers is returned. */
  canMerge(from: string, into: string): string {
    const path = `/api/tags/${tagId(from)}/merge`;
    this.api.answer('POST', path, () => {
      const [gone, kept] = [tagId(from), this.tags.find((tag) => tag.id === tagId(into))!];
      for (const record of this.records) {
        if (!record.tags.some((t) => t.id === gone)) continue;
        const has = record.tags.some((t) => t.id === kept.id);
        record.tags = record.tags.flatMap((t) => (t.id !== gone ? [t] : has ? [] : [{ id: kept.id, name: kept.name, colour: kept.colour }]));
      }
      this.tags = this.tags.filter((tag) => tag.id !== gone);
      return this.list().find((tag) => tag.id === kept.id);
    });
    return path;
  }

  /** Lets DELETE /api/tags/{id} delete the tag, as Fonti does. The path it answers is returned. */
  canDelete(name: string): string {
    const path = `/api/tags/${tagId(name)}`;
    this.api.answer('DELETE', path, (): TagDeletedDto => {
      const lost = this.list().find((tag) => tag.id === tagId(name))!;
      for (const record of this.records) record.tags = record.tags.filter((t) => t.id !== lost.id);
      this.tags = this.tags.filter((tag) => tag.id !== lost.id);
      return { sources: lost.sources, jobs: lost.jobs, campaigns: lost.campaigns, views: this.views[name] ?? [] };
    });
    return path;
  }
}
