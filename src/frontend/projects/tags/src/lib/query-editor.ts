import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  input,
  output,
  viewChild,
} from '@angular/core';
import type { QueryRefusal } from '@fonti/api';
import { Icon } from '@fonti/components';

/** What can be written in a query, in the words of the language. */
const HINT =
  'AND · OR · NOT · ( ) — tags has "Free" · tags has all ("A", "B") · tags has any (…) · kind = source | job | campaign · title ~ "word" · status = failed';

/**
 * The query editor of Find by tag (L2-081), which stands in for the tag picker: the query as
 * text, what Fonti says is wrong with it and where, what can be written, and Back to tags.
 * It does not read the query: Fonti does.
 */
@Component({
  selector: 'fn-tag-query',
  imports: [Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './query-editor.html',
  styles: `
    :host {
      display: block;
    }
  `,
})
export class QueryEditor {
  readonly text = input.required<string>();
  /** Why Fonti could not read the text, or null. */
  readonly refused = input<QueryRefusal | null>(null);
  readonly textChange = output<string>();
  /** The owner wants the tag picker back. */
  readonly back = output<void>();

  private readonly box = viewChild.required<ElementRef<HTMLTextAreaElement>>('box');
  protected readonly hint = HINT;

  focus(): void {
    this.box().nativeElement.focus();
  }

  protected typed(event: Event): void {
    this.textChange.emit((event.target as HTMLTextAreaElement).value);
  }
}
