import { ChangeDetectionStrategy, Component, computed, effect, inject, signal, untracked } from '@angular/core';
import { Router } from '@angular/router';
import { CampaignProgressDto, DashboardApi, DashboardDto, LiveUpdates, RunLineDto } from '@fonti/api';
import {
  AttentionItem,
  ButtonDirective,
  ButtonLinkDirective,
  CampaignCard,
  EmptyState,
  Icon,
  PageHeader,
  RunList,
  RunRow,
  Skeleton,
  SourceAttention,
  Stat,
  StatRow,
} from '@fonti/components';
import { clockTime, count, dayAndTime, duration, longDate, plural, timeSpan, whichDay } from './format';

const statuses: Record<RunLineDto['result'], [string, RunRow['tone']]> = {
  queued: ['Queued', 'quiet'],
  running: ['Running', 'quiet'],
  succeeded: ['Succeeded', 'good'],
  nothingNew: ['Nothing new', 'good'],
  failed: ['Failed', 'bad'],
  cancelled: ['Cancelled', 'quiet'],
};

/**
 * Sources by state, jobs, campaign progress, events written today, the last 10 runs and what needs
 * the owner (L2-053). It reloads when the live stream says something changed (L2-057).
 */
@Component({
  selector: 'fn-dashboard-page',
  imports: [
    ButtonDirective,
    ButtonLinkDirective,
    CampaignCard,
    EmptyState,
    Icon,
    PageHeader,
    RunList,
    Skeleton,
    SourceAttention,
    StatRow,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './dashboard-page.html',
})
export class DashboardPage {
  private readonly api = inject(DashboardApi);
  private readonly live = inject(LiveUpdates);
  private readonly router = inject(Router);

  protected readonly dashboard = signal<DashboardDto | null>(null);
  protected readonly failed = signal(false);

  protected readonly subtitle = computed(() => {
    const d = this.dashboard();
    if (!d) return '\u00a0';
    const running = [
      d.campaigns.length ? plural(d.campaigns.length, 'campaign running', 'campaigns running') : '',
      d.jobsRunning ? plural(d.jobsRunning, 'job running', 'jobs running') : '',
      d.jobsQueued ? `${count(d.jobsQueued)} queued` : '',
    ].filter(Boolean);
    return `${longDate(d.today)} · ${running.length ? running.join(' · ') : 'nothing running'}`;
  });

  protected readonly stats = computed<Stat[]>(() => {
    const d = this.dashboard();
    if (!d) return [];
    const campaignEvents = d.campaigns.reduce((sum, c) => sum + c.eventsWritten, 0);
    return [
      {
        label: 'Sources',
        value: count(d.sources.total),
        detail: `${count(d.sources.approved)} approved · ${count(d.sources.awaitingReview)} to review`,
      },
      {
        label: 'Need attention',
        value: count(d.sources.needAttention),
        level: d.sources.needAttention ? 'bad' : undefined,
        detail: d.sources.needAttention ? 'See them' : 'None',
        href: d.sources.needAttention ? '/sources?filter=attention' : undefined,
      },
      { label: 'Jobs', value: count(d.jobsRunning), detail: `running · ${count(d.jobsQueued)} queued` },
      {
        label: 'Events written today',
        value: count(d.eventsToday),
        detail: d.campaigns.length ? `${count(campaignEvents)} this campaign` : undefined,
      },
    ];
  });

  protected readonly needsYou = computed<AttentionItem[]>(() => {
    const sources = this.dashboard()?.sources;
    if (!sources) return [];
    const items: AttentionItem[] = [];
    if (sources.needAttention) {
      items.push({
        id: 'attention',
        name: sources.needAttention === 1 ? '1 source needs attention' : `${count(sources.needAttention)} sources need attention`,
        href: '/sources?filter=attention',
        reason: 'Batch runs skip them until you clear them',
        action: 'Open',
      });
    }
    if (sources.awaitingReview) {
      items.push({
        id: 'review',
        name: `${plural(sources.awaitingReview, 'source', 'sources')} awaiting review`,
        href: '/sources?filter=review',
        reason: 'Found by discovery or a campaign; not approved by rule',
        action: 'Review',
      });
    }
    return items;
  });

  protected readonly runs = computed<RunRow[]>(() => (this.dashboard()?.lastRuns ?? []).map((run) => this.row(run)));

  constructor() {
    // The first run loads the dashboard; each later one is a change the live stream reported.
    effect(() => {
      this.live.sources();
      this.live.jobs();
      this.live.campaigns();
      untracked(() => void this.load());
    });
  }

  protected async load(): Promise<void> {
    try {
      this.dashboard.set(await this.api.get());
      this.failed.set(false);
    } catch {
      this.failed.set(true);
    }
  }

  protected retry(): void {
    this.dashboard.set(null);
    this.failed.set(false);
    void this.load();
  }

  protected open(item: AttentionItem): void {
    void this.router.navigateByUrl(item.href);
  }

  protected window(campaign: CampaignProgressDto): string {
    const left = duration(timeSpan(campaign.timeLeft));
    return `Started ${dayAndTime(campaign.startedAt)} · ends ${dayAndTime(campaign.endsAt)} · ${left} left`;
  }

  protected summary(campaign: CampaignProgressDto): string {
    return [
      campaign.now ? `Now: ${campaign.now}` : '',
      plural(campaign.candidatesFound, 'candidate', 'candidates'),
      `${count(campaign.approvedByRule)} approved by rule`,
      `${count(campaign.awaitingReview)} awaiting review`,
      `${plural(campaign.eventsWritten, 'event', 'events')} written`,
    ]
      .filter(Boolean)
      .join(' · ');
  }

  private row(run: RunLineDto): RunRow {
    const [status, tone] = statuses[run.result];
    const active = run.result === 'running' || run.result === 'queued';
    const ended = run.endedAt ? new Date(run.endedAt).getTime() : Date.now();
    return {
      id: run.id,
      name: run.name,
      href: `/jobs/${run.id}`,
      detail: run.sourceId ? `${run.id} · ${run.sourceId}` : run.id,
      icon: run.kind === 'discovery' ? 'search' : run.kind === 'import' ? 'download' : 'jobs',
      status,
      tone,
      when: clockTime(run.startedAt),
      whenDetail: active ? `Started ${duration(Date.now() - new Date(run.startedAt).getTime())} ago` : whichDay(run.startedAt),
      took: duration(ended - new Date(run.startedAt).getTime()),
      events: active ? null : run.count,
      leftOut: active ? null : run.leftOut,
      reason: run.error ?? undefined,
      action: 'Open',
    };
  }
}
