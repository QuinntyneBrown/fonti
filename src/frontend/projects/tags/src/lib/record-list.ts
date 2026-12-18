import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, TemplateRef, computed, contentChild, input } from '@angular/core';
import type { TaggedRecordDto, TaggedTagDto } from '@fonti/api';
import { Icon, TagPill } from '@fonti/components';
import { recordWords } from './record-words';

/** What a template for a row's actions is given: the record of that row. */
export interface RowActions {
  $implicit: TaggedRecordDto;
}

/**
 * Sources, job runs and campaigns in one list (L2-079). Each row opens its record from its title
 * and shows its tags, with the ones the search asked for first.
 *
 * Actions beside a row, such as editing its tags, are given as a template inside the element:
 * `<fn-record-list …><ng-template let-record>…</ng-template></fn-record-list>`.
 */
@Component({
  selector: 'fn-record-list',
  imports: [Icon, NgTemplateOutlet, TagPill],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './record-list.html',
  styles: `
    :host {
      display: block;
    }
  `,
})
export class RecordList {
  readonly records = input.required<readonly TaggedRecordDto[]>();
  /** The IDs of the tags the search needs. */
  readonly asked = input<readonly string[]>([]);
  /** The text the search looks for in titles and tag names. */
  readonly text = input('');
  /** A newer result is on its way. */
  readonly busy = input(false);
  protected readonly actions = contentChild<TemplateRef<RowActions>>(TemplateRef);

  protected readonly rows = computed(() => {
    const now = new Date();
    const [asked, text] = [this.asked(), this.text().trim().toLowerCase()];
    const hit = (tag: TaggedTagDto) => asked.includes(tag.id) || (!!text && tag.name.toLowerCase().includes(text));
    return this.records().map((record) => ({
      record,
      words: recordWords(record, now),
      // The tags that were asked for first; the rest keep their order.
      tags: [...record.tags.filter(hit).map((tag) => ({ tag, hit: true })), ...record.tags.filter((tag) => !hit(tag)).map((tag) => ({ tag, hit: false }))],
    }));
  });
}
