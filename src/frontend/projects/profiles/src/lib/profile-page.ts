import { ChangeDetectionStrategy, Component, DestroyRef, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { ActionRefused, ProfileDetailsDto, ProfilesApi } from '@fonti/api';
import {
  Alert,
  BackLinkAdmin,
  ButtonDirective,
  CategoryList,
  Chips,
  DescriptionList,
  EmptyState,
  Icon,
  PageHeader,
  Skeleton,
  Spinner,
  Switch,
  Toasts,
  count,
  plural,
} from '@fonti/components';
import { problem, schedule } from './words';

/** How often a profile with problems is read again, so that a fixed file shows without a reload. */
export const REREAD_MS = 3000;

/**
 * One profile: its scope, categories in order, area, campaign defaults and seed queries, and the
 * automatic approval switch; or the problems that stop it, with their JSON paths (L2-038, L2-048).
 */
@Component({
  selector: 'fn-profile-page',
  imports: [
    Alert,
    BackLinkAdmin,
    ButtonDirective,
    CategoryList,
    Chips,
    DescriptionList,
    EmptyState,
    Icon,
    PageHeader,
    Skeleton,
    Spinner,
    Switch,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './profile-page.html',
  styles: `
    fn-alert {
      display: block;
      margin-top: var(--space-6);
    }
    fn-alert ul {
      margin: var(--space-2) 0;
      padding-left: var(--space-5);
    }
  `,
})
export class ProfilePage {
  private readonly api = inject(ProfilesApi);
  private readonly toasts = inject(Toasts);

  /** From /profiles/:id. */
  readonly id = input.required<string>();

  /** The profile, null while it loads, or undefined when there is no such profile. */
  protected readonly details = signal<ProfileDetailsDto | null | undefined>(null);
  protected readonly failed = signal(false);
  protected readonly autoApprove = signal(false);
  protected readonly saving = signal(false);
  protected readonly saved = signal('');
  private request = 0;

  protected readonly subtitle = computed(() => {
    const d = this.details();
    return d ? `${d.id} · ${d.file}` : '\u00a0';
  });

  protected readonly problems = computed(() => (this.details()?.problems ?? []).map(problem));

  protected readonly scope = computed(() => {
    const p = this.details()?.profile;
    if (!p) return [];
    return [
      { label: 'Audience', value: p.audience },
      { label: 'Life stages', value: p.lifeStages.join(', ') },
      { label: 'Time zone', value: p.timeZone },
      ...(p.excludedPhrases.length ? [{ label: 'Excludes', value: p.excludedPhrases.join(', ') }] : []),
    ];
  });

  protected readonly defaults = computed(() => {
    const c = this.details()?.profile?.campaign;
    if (!c) return [];
    return [
      { label: 'Duration', value: `${c.durationHours} h` },
      { label: 'Requests a day', value: count(c.maxRequestsPerDay) },
      { label: 'Language model a day', value: `${count(c.maxTokensPerDay)} tokens` },
      { label: 'Source schedule', value: schedule(c.sourceIntervalHours) },
    ];
  });

  protected readonly queries = computed(() => [...new Set(this.details()?.profile?.seedQueries.map((q) => q.query) ?? [])]);

  constructor() {
    effect(() => {
      const id = this.id();
      untracked(() => void this.load(id));
    });

    // A file with problems is read again until it is fixed.
    const timer = setInterval(() => {
      if (this.details()?.problems.length) void this.load(this.id());
    }, REREAD_MS);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }

  protected tryAgain(): void {
    this.details.set(null);
    this.failed.set(false);
    void this.load(this.id());
  }

  protected async setAutoApprove(isOn: boolean): Promise<void> {
    const before = this.autoApprove();
    this.autoApprove.set(isOn);
    this.saving.set(true);
    this.saved.set('');
    try {
      const details = await this.api.setAutoApprove(this.id(), isOn);
      this.show(details);
      this.saved.set(
        details.profile?.autoApprove
          ? 'Saved. Sources that pass every rule are now approved.'
          : 'Saved. New candidates now wait for your review.',
      );
    } catch (problem) {
      this.autoApprove.set(before);
      const reason = problem instanceof ActionRefused ? problem.reason : null;
      this.toasts.show(`Couldn’t save it. ${reason ?? 'Fonti didn’t answer.'}`, 'danger');
    } finally {
      this.saving.set(false);
    }
  }

  private show(details: ProfileDetailsDto): void {
    this.details.set(details);
    this.autoApprove.set(details.profile?.autoApprove ?? false);
  }

  private async load(id: string): Promise<void> {
    const request = ++this.request;
    try {
      const details = await this.api.get(id);
      if (request !== this.request || this.saving()) return;
      this.failed.set(false);
      if (details) this.show(details);
      else this.details.set(undefined);
    } catch {
      if (request === this.request) this.failed.set(true);
    }
  }

  protected readonly plural = plural;
}
