import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CollectionDto, QualityScoreDto, SourceDetailsDto, SourceState, SourcesApi } from '@fonti/api';
import { ButtonDirective, ButtonLinkDirective, Checkbox, DescriptionList, Icon, LinkDirective, Table, TextField, Textarea, ago, count, dateTime, plural } from '@fonti/components';
import { SourceMarking } from './source-marking';

type Part = Exclude<keyof QualityScoreDto, 'total'>;

/** The parts of the quality score, with their weights (L2-064). */
const PARTS: readonly { part: Part; label: string; weight: number }[] = [
  { part: 'reliability', label: 'Reliability', weight: 40 },
  { part: 'yield', label: 'Yield', weight: 25 },
  { part: 'freshness', label: 'Freshness', weight: 20 },
  { part: 'completeness', label: 'Completeness', weight: 15 },
];

const STATES: Record<SourceState, string> = {
  proposed: 'Awaiting review',
  approved: 'Approved',
  rejected: 'Rejected',
  retired: 'Retired',
};

const NOTE_LIMIT = 2000;

/**
 * The owner's record of a source in the drawer: its quality score, health, note, tags,
 * collections, troubleshooting and the other sources on its domain (L2-063, L2-064, L2-068,
 * L2-072, L2-075).
 */
@Component({
  selector: 'fn-source-record',
  imports: [ButtonDirective, ButtonLinkDirective, Checkbox, DescriptionList, Icon, LinkDirective, RouterLink, Table, TextField, Textarea],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './source-record.html',
  styleUrl: './source-record.scss',
})
export class SourceRecord {
  private readonly api = inject(SourcesApi);
  protected readonly marking = inject(SourceMarking);

  readonly source = input.required<SourceDetailsDto>();

  protected readonly line = computed(() => this.source().line);
  protected readonly states = STATES;

  // Quality score (L2-064).
  protected readonly parts = computed(() => {
    const s = this.source();
    const score = s.score;
    if (!score) return [];
    return PARTS.map(({ part, label, weight }) => ({ label, weight: `${weight}%`, score: score[part], from: from(part, s) }));
  });
  protected readonly scoring = signal(false);
  protected readonly ownScore = signal('');
  protected readonly ownReason = signal('');
  /** The field a refused score is shown beside. */
  protected readonly scoreWrong = signal<'score' | 'reason'>('reason');

  // Health.
  protected readonly health = computed(() => {
    const s = this.source();
    const good = s.lastGood ?? s.recentRuns.find((run) => run.result === 'succeeded' || run.result === 'nothingNew') ?? null;
    const items = [
      { label: 'Last success', value: good ? dateTime(good.startedAt) : s.line.lastResult === 'succeeded' && s.line.lastRunAt ? dateTime(s.line.lastRunAt) : 'None yet' },
      { label: 'Failures in a row', value: String(s.line.failuresInARow) },
    ];
    if (s.recoveredAt) items.push({ label: 'Recovered', value: dateTime(s.recoveredAt) });
    if (s.snoozedUntil) items.push({ label: 'Snoozed until', value: dateTime(s.snoozedUntil) });
    return items;
  });

  // Note (L2-063).
  private readonly savedNote = computed(() => this.source().note ?? '');
  protected readonly note = linkedSignal(() => this.savedNote());
  protected readonly noteHelp = computed(() => {
    const at = this.source().noteChangedAt;
    return `Up to 2,000 characters. Only you see it.${at ? ` Changed ${dateTime(at)}.` : ''}`;
  });

  // Tags (L2-063).
  protected readonly tag = signal('');

  // Collections (L2-068).
  protected readonly collections = signal<CollectionDto[] | null>(null);
  protected readonly collectionsFailed = signal(false);
  protected readonly inCollection = computed(() => new Set(this.source().collections.map((c) => c.id)));

  // Troubleshooting (L2-072).
  protected readonly why = signal('');
  protected readonly tried = signal('');
  protected readonly log = computed(() => [...this.source().troubleshootingLog].sort((a, b) => b.at.localeCompare(a.at)));

  protected readonly dateTime = dateTime;

  constructor() {
    this.api.collections().then(
      (collections) => this.collections.set(collections),
      () => this.collectionsFailed.set(true),
    );
  }

  protected editScore(): void {
    const s = this.source();
    this.ownScore.set(String(s.line.score ?? s.score?.total ?? ''));
    this.ownReason.set(s.scoreReason ?? '');
    this.marking.refuse('score', '');
    this.scoring.set(true);
  }

  protected async saveScore(): Promise<void> {
    const score = Number(this.ownScore().trim());
    const reason = this.ownReason().trim();
    if (!this.ownScore().trim() || !Number.isInteger(score) || score < 0 || score > 100) {
      this.scoreWrong.set('score');
      this.marking.refuse('score', 'Use a whole number from 0 to 100.');
    } else if (!reason || reason.length > 200) {
      this.scoreWrong.set('reason');
      this.marking.refuse('score', 'Give a reason of 1 to 200 characters.');
    } else {
      this.scoreWrong.set('reason');
      if (await this.marking.score(this.line().id, score, reason)) this.scoring.set(false);
    }
  }

  protected clearScore(): void {
    void this.marking.score(this.line().id, null, null);
  }

  protected saveNote(): void {
    if (this.note().length > NOTE_LIMIT) this.marking.refuse('note', 'Keep the note to 2,000 characters.');
    else void this.marking.mark(this.line().id, 'note', 'note', this.note());
  }

  protected async addTag(): Promise<void> {
    if (!this.tag().trim()) {
      this.marking.refuse('tag', 'Use 1 to 40 letters, digits, spaces or hyphens.');
    } else if (await this.marking.mark(this.line().id, 'tag', 'tag', this.tag())) {
      this.tag.set('');
    }
  }

  protected removeTag(tag: string): void {
    void this.marking.mark(this.line().id, 'tag', 'untag', tag);
  }

  protected collect(id: string, checked: boolean): void {
    void this.marking.mark(this.line().id, 'collections', checked ? 'collect' : 'uncollect', id);
  }

  protected async flag(): Promise<void> {
    if (await this.marking.mark(this.line().id, 'flag', 'flag', this.why().trim() || null)) this.why.set('');
  }

  protected unflag(): void {
    void this.marking.mark(this.line().id, 'flag', 'unflag');
  }

  protected async addToLog(): Promise<void> {
    if (!this.tried().trim()) this.marking.refuse('log', 'Say what you tried.');
    else if (await this.marking.mark(this.line().id, 'log', 'log', this.tried().trim())) this.tried.set('');
  }
}

/** The figures a part of the score came from, over the last 30 days. */
function from(part: Part, s: SourceDetailsDto): string {
  const stats = s.stats;
  switch (part) {
    case 'reliability':
      return `${count(stats.worked)} of ${plural(stats.finished, 'finished run', 'finished runs')} worked`;
    case 'yield':
      return stats.worked ? `${plural(Math.round(stats.written / stats.worked), 'event', 'events')} a successful run` : 'No successful run';
    case 'freshness':
      return stats.lastWroteAt ? `Last wrote events ${when(stats.lastWroteAt)}` : 'Wrote no events in 30 days';
    case 'completeness':
      return `${count(stats.written)} of ${plural(stats.read, 'item read was', 'items read were')} written`;
  }
}

/** "2 h ago", "yesterday" or "on Dec 15". */
function when(at: string): string {
  const words = ago(at);
  if (words === 'Yesterday' || words === 'Today' || words.endsWith('ago') || words === 'Just now') return words.toLowerCase();
  return `on ${words}`;
}
