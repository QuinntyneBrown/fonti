import { ChangeDetectionStrategy, Component, DestroyRef, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { CampaignDetailsDto, CampaignRefused, CampaignsApi, LiveUpdates, ProfileChoiceDto, AgentActivity } from '@fonti/api';
import {
  Alert,
  BackLinkAdmin,
  ButtonDirective,
  CAMPAIGN_STATES,
  CoverageGrid,
  CoverageRow,
  EmptyState,
  Icon,
  PageHeader,
  ProgressBar,
  Skeleton,
  SourceStatus,
  Stat,
  StatRow,
  Toasts,
  ago,
  clockTime,
  count,
  dayAndTime,
  dayRange,
  timeLeft,
  AgentBanner,
} from '@fonti/components';
import { CampaignToasts } from './campaign-toasts';
import { StartCampaign } from './start-campaign';
import { StopCampaign } from './stop-campaign';
import { active, named, ran, state } from './words';

/**
 * One campaign: its progress, its coverage by category and municipality, the step it is on and the
 * day's budget; Stop and Resume, or Start another once it has finished (L2-056, L2-044, L2-045, L2-046).
 */
@Component({
  selector: 'fn-campaign-page',
  imports: [
    AgentBanner,
    Alert,
    BackLinkAdmin,
    ButtonDirective,
    CoverageGrid,
    EmptyState,
    Icon,
    PageHeader,
    ProgressBar,
    Skeleton,
    SourceStatus,
    StartCampaign,
    StatRow,
    StopCampaign,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './campaign-page.html',
  styles: `
    .camp-state,
    fn-alert {
      display: block;
      margin-top: var(--space-4);
    }
    .box > * + * {
      margin-top: var(--space-4);
    }
  `,
})
export class CampaignPage {
  private readonly api = inject(CampaignsApi);
  private readonly live = inject(LiveUpdates);
  /** The Claude Code agent's jobs, for the live job banner (L2-097). */
  protected readonly agent = inject(AgentActivity);
  private readonly toasts = inject(Toasts);
  private readonly campaignToasts = inject(CampaignToasts);

  /** From /campaigns/:id. */
  readonly id = input.required<string>();

  /** The campaign, null while it loads, or undefined when there is no such campaign. */
  protected readonly campaign = signal<CampaignDetailsDto | null | undefined>(null);
  protected readonly failed = signal(false);
  protected readonly stopping = signal(false);
  protected readonly resuming = signal(false);
  protected readonly starting = signal(false);
  protected readonly profiles = signal<readonly ProfileChoiceDto[]>([]);
  private request = 0;

  protected readonly state = computed(() => {
    const line = this.campaign()?.line;
    return line ? state(line) : null;
  });

  protected readonly label = computed(() => {
    const s = this.state();
    return s ? CAMPAIGN_STATES[s] : '';
  });

  protected readonly subtitle = computed(() => {
    const line = this.campaign()?.line;
    if (!line) return '\u00a0';
    const name = named(line);
    if (active(line) && line.endsAt) {
      const started = Date.now() - new Date(line.startedAt).getTime() < 3_600_000
        ? `started ${ago(line.startedAt).toLowerCase()}`
        : `started ${dayAndTime(line.startedAt)}`;
      return `${name} · ${started} · ends ${dayAndTime(line.endsAt)} · ${timeLeft(line.endsAt)} left`;
    }
    if (line.status === 'stopped') {
      const by = line.problem ? 'stopped' : 'stopped by you';
      return `${name} · started ${dayAndTime(line.startedAt)} · ${by} ${line.endedAt ? dayAndTime(line.endedAt) : ''}`.trim();
    }
    const days = dayRange(line.startedAt, line.endedAt ?? line.startedAt);
    return line.ended === 'Plan complete'
      ? `${name} · ${days} · plan finished after ${ran(line)} of ${line.durationHours}`
      : `${name} · ${days} · time was up after ${line.durationHours} h`;
  });

  protected readonly stats = computed<Stat[]>(() => {
    const line = this.campaign()?.line;
    if (!line) return [];
    const percent = line.steps ? Math.round((1000 * line.stepsDone) / line.steps) / 10 : 0;
    return [
      { label: 'Plan steps', value: count(line.stepsDone), detail: `of ${count(line.steps)} · ${percent.toFixed(percent === 100 ? 0 : 1)}%` },
      {
        label: 'Candidates found',
        value: count(line.candidatesFound),
        detail: `${count(line.approvedByRule)} approved by rule · ${count(line.awaitingReview)} to review`,
      },
      { label: 'Working adapters', value: count(line.workingAdapters), detail: 'tested against a fixture' },
      { label: 'Events written', value: count(line.eventsWritten), detail: 'in Oggio’s format' },
    ];
  });

  protected readonly coverage = computed<CoverageRow[]>(() =>
    (this.campaign()?.coverage ?? []).map((row) => ({
      category: row.category,
      cells: row.cells.map((cell) =>
        cell ? { sources: cell.sources, events: cell.events, state: cell.now ? 'now' : cell.sources ? 'ok' : 'low' } : null,
      ),
    })),
  );

  protected readonly requests = computed(() => {
    const c = this.campaign();
    return c?.maxRequestsPerDay ? Math.min(100, Math.round((100 * c.requestsToday) / c.maxRequestsPerDay)) : 0;
  });

  protected readonly tokens = computed(() => {
    const c = this.campaign();
    return c?.maxTokensPerDay ? Math.min(100, Math.round((100 * c.tokensToday) / c.maxTokensPerDay)) : 0;
  });

  /** What it used up while it waits for tomorrow's budget, and when it carries on. */
  protected readonly waiting = computed(() => {
    const c = this.campaign();
    if (!c || c.line.status !== 'waiting') return '';
    const used = c.requestsToday >= c.maxRequestsPerDay
      ? `Today’s ${count(c.maxRequestsPerDay)} requests are used.`
      : 'Today’s language model budget is used.';
    const at = c.waitingUntil && new Date(c.waitingUntil);
    const when = !at || (at.getHours() === 0 && at.getMinutes() === 0) ? 'at midnight' : `at ${clockTime(c.waitingUntil!)}`;
    return `${used} The campaign resumes ${when}. Sources keep their own schedules.`;
  });

  protected readonly municipalitiesWord = computed(() => count(this.campaign()?.municipalities.length ?? 0));

  constructor() {
    inject(DestroyRef).onDestroy(this.agent.watch());
    effect(() => {
      const id = this.id();
      this.live.campaigns();
      untracked(() => void this.load(id));
    });
  }

  protected tryAgain(): void {
    this.campaign.set(null);
    this.failed.set(false);
    void this.load(this.id());
  }

  protected stopped(campaign: CampaignDetailsDto): void {
    this.show(campaign);
  }

  protected async resume(): Promise<void> {
    const line = this.campaign()?.line;
    if (!line) return;
    this.resuming.set(true);
    try {
      const campaign = await this.api.resume(line.id);
      this.show(campaign);
      this.toasts.show(`${named(line)} resumed at step ${count(line.stepsDone + 1)}. Nothing is repeated.`, 'info');
    } catch (problem) {
      const reason = problem instanceof CampaignRefused ? problem.reason : null;
      this.toasts.show(`Couldn’t resume it. ${reason ?? 'Fonti didn’t answer.'}`, 'danger');
    } finally {
      this.resuming.set(false);
    }
  }

  protected async startAnother(): Promise<void> {
    try {
      this.profiles.set((await this.api.list()).profiles);
      this.starting.set(true);
    } catch {
      this.toasts.show('Couldn’t load the profiles. Fonti didn’t answer.', 'danger');
    }
  }

  private show(campaign: CampaignDetailsDto): void {
    this.campaign.set(campaign);
    this.campaignToasts.saw([campaign.line], campaign);
  }

  private async load(id: string): Promise<void> {
    const request = ++this.request;
    try {
      const campaign = await this.api.get(id);
      if (request !== this.request) return;
      this.failed.set(false);
      if (campaign) this.show(campaign);
      else this.campaign.set(undefined);
    } catch {
      if (request === this.request) this.failed.set(true);
    }
  }

  protected readonly count = count;
}
