import { Component, ElementRef, booleanAttribute, computed, inject, input, model, output, signal } from '@angular/core';
import { Icon, type IconName } from '../icon/icon';
import { SourceStatus } from '../source-status/source-status';
export interface SourceRow {
  id: string;
  name: string;
  href: string;
  address: string;
  icon?: IconName;
  status: string;
  tone: 'good' | 'bad' | 'quiet';
  schedule?: string;
  next?: string;
  last?: string;
  result?: string;
  events?: number | null;
  health?: string | null;
  healthLevel?: 'fair' | 'bad';
  reason?: string;
  action: 'Open' | 'Review' | 'Run' | 'Running' | 'Retry' | 'Cancel' | 'Queued';
  /** Makes the action a link, such as Open on a run. */
  actionHref?: string;
  disabled?: boolean;
  /** The owner's marks and the score, on the Sources screen (L2-063, L2-064, L2-074). */
  marks?: SourceMarks;
}

export interface SourceMarks {
  favourite: boolean;
  /** Such as "Score 72, set by you", or "Not scored". */
  score: string;
  /** 0 to 100, or null: the width of the score's bar. */
  scoreValue: number | null;
  /** "Private", "Public" or "Visibility not decided", in words (L2-074). */
  visibility: string;
  tags: readonly string[];
  /** "Needs troubleshooting" and "Failing for 9 days", when they apply (L2-072). */
  flags: readonly string[];
  /** Such as "Matched in note", when the search matched a field the row does not show (L2-065). */
  matched?: string;
}

/** Splits text into the parts that hold a searched word and those that do not, case and accents ignored (L2-065). */
export function highlight(text: string, search: string): { text: string; hit: boolean }[] {
  const fold = (value: string) => value.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();
  const words = [...search.matchAll(/"([^"]+)"|(\S+)/g)]
    .map((m) => (m[1] ?? m[2]).replace(/^(name|url|domain|tag|note|error):/i, ''))
    .filter((word) => word && !word.startsWith('-'))
    .map(fold);
  const folded = fold(text);
  if (!words.length || folded.length !== text.length) return [{ text, hit: false }];
  const hits = new Array<boolean>(text.length).fill(false);
  for (const word of words) {
    for (let at = folded.indexOf(word); at >= 0; at = folded.indexOf(word, at + 1)) hits.fill(true, at, at + word.length);
  }
  const parts: { text: string; hit: boolean }[] = [];
  for (let i = 0; i < text.length; i++) {
    const last = parts.at(-1);
    if (last && last.hit === hits[i]) last.text += text[i];
    else parts.push({ text: text[i], hit: hits[i] });
  }
  return parts;
}

/** The parts of a row the owner can hide (L2-076). */
export type SourceField = 'score' | 'visibility' | 'tags' | 'schedule' | 'health';

/** The words of each kind of list, as the Sources and Jobs mocks write them. */
const WORDS = {
  sources: {
    filters: 'Status',
    heads: ['Source', 'Schedule', 'Last run ', 'Status', 'Upcoming', 'Health'],
    last: 'Last run ',
    live: ' upcoming events',
    health: ' healthy',
    search: 'Search sources by name or address',
    placeholder: 'Search by name or address',
    noMatch: 'No sources match',
    tryInstead: 'Try fewer words, or search by address.',
  },
  runs: {
    filters: 'Result',
    heads: ['Source', 'Started', 'Took', 'Result', 'Written', 'Left out'],
    last: 'Took ',
    live: ' events written',
    health: ' left out',
    search: 'Search runs by source',
    placeholder: 'Search by source',
    noMatch: 'No runs match',
    tryInstead: 'Try fewer words, or a source’s ID.',
  },
} as const;

@Component({
  selector: 'fn-source-list',
  imports: [Icon, SourceStatus],
  templateUrl: './source-list.html',
  styleUrl: './source-list.scss',
})
export class SourceList {
  readonly heading = input('All sources');
  /** Sources, or runs as the Jobs screen lists them: when, how long, the result and what was written. */
  readonly kind = input<'sources' | 'runs'>('sources');
  protected readonly words = computed(() => WORDS[this.kind()]);
  readonly rows = input.required<readonly SourceRow[]>();
  readonly filters = input<readonly { label: string; count: number }[]>([]);
  readonly filter = model('All');
  readonly query = model('');
  readonly opened = input<string | null>(null);
  readonly selectable = input(false, { transform: booleanAttribute });
  readonly selection = model<readonly string[]>([]);
  readonly actionSelected = output<SourceRow>();
  /** Compact rows (L2-076). */
  readonly dense = input(false, { transform: booleanAttribute });
  /** The parts of a row that show; all of them unless the owner hid some (L2-076). */
  readonly fields = input<readonly SourceField[] | null>(null);
  /** The row the keyboard is on (L2-076). */
  readonly focused = input<string | null>(null);
  /** Rows can be dragged; dragging a selected row drags the whole selection (L2-071). */
  readonly draggable = input(false, { transform: booleanAttribute });
  readonly favouriteToggled = output<SourceRow>();
  /** Rows take a drop, to put the dragged rows before them (L2-068). */
  readonly reorderable = input(false, { transform: booleanAttribute });
  /** The row the dragged rows were dropped on. */
  readonly droppedOn = output<SourceRow>();
  /** Searches to offer when the search box is focused, newest first (L2-065). */
  readonly suggestions = input<readonly string[]>([]);
  /** The owner ran a search: pressed Enter or left the box. */
  readonly searched = output<void>();
  readonly searchable = input(true, { transform: booleanAttribute });
  /** Shows the rows; false when the screen lists them another way, such as in groups. */
  readonly table = input(true, { transform: booleanAttribute });
  protected readonly searching = signal(false);
  /** The IDs being dragged, and null when the drag ends. */
  readonly dragged = output<readonly string[] | null>();
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  /** The row ticked last, where a Shift-click range starts (L2-070). */
  private anchor: string | null = null;
  protected readonly highlight = highlight;
  protected shows(field: SourceField): boolean {
    return this.fields()?.includes(field) ?? true;
  }
  /** Puts the cursor in the search box (L2-076). */
  focusSearch(): void {
    this.host.nativeElement.querySelector<HTMLInputElement>('input[type=search]')?.focus();
  }
  protected tick(id: string, event: MouseEvent) {
    const rows = this.rows().map((row) => row.id);
    if (event.shiftKey && this.anchor && rows.includes(this.anchor)) {
      const [from, to] = [rows.indexOf(this.anchor), rows.indexOf(id)].sort((a, b) => a - b);
      const range = rows.slice(from, to + 1);
      const on = !this.selection().includes(id);
      this.selection.update((ids) => (on ? [...new Set([...ids, ...range])] : ids.filter((value) => !range.includes(value))));
    } else {
      this.toggle(id);
    }
    this.anchor = id;
  }
  protected drop(row: SourceRow, event: DragEvent) {
    event.preventDefault();
    this.droppedOn.emit(row);
  }
  protected drag(row: SourceRow, event: DragEvent) {
    const ids = this.selection().includes(row.id) ? this.selection() : [row.id];
    event.dataTransfer?.setData('text/plain', ids.join(','));
    if (event.dataTransfer) event.dataTransfer.effectAllowed = 'copyMove';
    this.dragged.emit(ids);
  }
  protected readonly all = computed(
    () => this.rows().length > 0 && this.rows().every((r) => this.selection().includes(r.id)),
  );
  protected readonly some = computed(() =>
    this.rows().some((r) => this.selection().includes(r.id)),
  );
  protected toggle(id: string) {
    this.selection.update((ids) =>
      ids.includes(id) ? ids.filter((value) => value !== id) : [...ids, id],
    );
  }
  protected togglePage() {
    const page = new Set(this.rows().map((row) => row.id));
    this.selection.set(
      this.all()
        ? this.selection().filter((id) => !page.has(id))
        : [...new Set([...this.selection(), ...page])],
    );
  }
}
