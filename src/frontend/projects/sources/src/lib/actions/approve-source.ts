import { ChangeDetectionStrategy, Component, computed, effect, inject, input, model, output, signal, untracked } from '@angular/core';
import { ActionRefused, SourceDetailsDto, SourcesApi, TermsVerdict } from '@fonti/api';
import { Alert, ButtonDirective, Dialog, Icon, RadioGroup, RadioOption, Toasts } from '@fonti/components';
import { address } from '../words';

const VERDICTS: readonly RadioOption[] = [
  { value: 'allows', label: 'Allow automated access', detail: 'They say so, or they permit it for personal use' },
  { value: 'silent', label: 'Say nothing about it', detail: 'No rule either way' },
  { value: 'forbids', label: 'Forbid automated access', detail: 'The source can’t be approved' },
];

/** Approves a candidate once the owner says what its terms say (L2-009, L2-025). */
@Component({
  selector: 'fn-approve-source',
  imports: [Alert, ButtonDirective, Dialog, Icon, RadioGroup],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './approve-source.html',
})
export class ApproveSource {
  private readonly api = inject(SourcesApi);
  private readonly toasts = inject(Toasts);

  readonly source = input.required<SourceDetailsDto>();
  readonly open = model(false);
  /** The source, approved. */
  readonly done = output<SourceDetailsDto>();
  /** The terms forbid it, and the owner chose to reject it. */
  readonly rejectInstead = output<void>();

  protected readonly verdicts = VERDICTS;
  protected readonly verdict = signal('');
  protected readonly invalid = signal('');
  protected readonly busy = signal(false);
  /** Why it didn't approve: what Fonti said, or null if it didn't answer. */
  protected readonly failed = signal<string | null | undefined>(undefined);
  protected readonly terms = computed(() => this.source().termsUrl);
  protected readonly forbids = computed(() => this.verdict() === 'forbids');
  protected readonly address = address;

  constructor() {
    effect(() => {
      if (this.open()) untracked(() => this.reset());
    });
  }

  protected choose(verdict: string): void {
    this.verdict.set(verdict);
    this.invalid.set('');
  }

  protected async approve(): Promise<void> {
    if (this.terms() && !this.verdict()) {
      this.invalid.set('Choose what the terms say before approving.');
      return;
    }
    this.busy.set(true);
    this.failed.set(undefined);
    try {
      const approved = await this.api.approve(this.source().line.id, (this.verdict() || null) as TermsVerdict | null);
      this.open.set(false);
      this.toasts.show(`Approved ${approved.line.name}. It runs once its adapter passes a test.`);
      this.done.emit(approved);
    } catch (problem) {
      this.failed.set(problem instanceof ActionRefused ? problem.reason : null);
    } finally {
      this.busy.set(false);
    }
  }

  protected reject(): void {
    this.open.set(false);
    this.rejectInstead.emit();
  }

  private reset(): void {
    this.verdict.set(this.source().terms === 'forbids' ? '' : (this.source().terms ?? ''));
    this.invalid.set('');
    this.failed.set(undefined);
    this.busy.set(false);
  }
}
