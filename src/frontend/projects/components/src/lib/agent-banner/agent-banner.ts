import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Alert } from '../alert/alert';

/** A job that failed, as the banner tells it. */
export interface AgentBannerFailure {
  id: string;
  executor?: 'Here' | 'Tutti' | null;
  destination?: 'Here' | 'Tutti';
  fellBack?: boolean;
  status?: string;
  /** Why it failed. */
  summary: string | null;
}

/**
 * The live job banner (L2-097): the agent is offline, a job failed, or Claude Code is working on jobs,
 * in that order of importance, with a link to the agent's jobs in Settings. Nothing when all is quiet.
 */
@Component({
  selector: 'fn-agent-banner',
  imports: [Alert, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @switch (shown()) {
      @case ('location') {
        <fn-alert
          banner
          [tone]="latest()?.status === 'succeeded' ? 'success' : 'info'"
          [heading]="location()"
          [dismissible]="latest()?.status === 'succeeded'"
          (dismissed)="dismissed.emit()"
        >
          @if (latest()?.fellBack) {
            <p>Tutti was unavailable. The local agent took this job.</p>
          }
          <p><a [routerLink]="link()" fragment="agent">See jobs</a></p>
        </fn-alert>
      }
      @case ('offline') {
        <fn-alert banner tone="warning" heading="The Claude Code agent is not running">
          <p>
            Install it with <code>node scripts/install.mjs</code>. Campaigns pause at their next
            checkpoint until it is back.
          </p>
          <p><a [routerLink]="link()" fragment="agent">See the agent</a></p>
        </fn-alert>
      }
      @case ('failed') {
        <fn-alert
          banner
          dismissible
          tone="danger"
          [heading]="
            failure()!.id + ' failed' + (failure()?.executor ? ' · ' + failure()?.executor : '')
          "
          (dismissed)="dismissed.emit()"
        >
          <p>{{ failure()!.summary || 'Claude Code gave no answer.' }}</p>
          <p><a [routerLink]="link()" fragment="agent">See jobs</a></p>
        </fn-alert>
      }
      @case ('working') {
        <fn-alert banner tone="info" [heading]="working()">
          @if (current()) {
            <p>Running {{ current() }} · Here</p>
          }
          <p><a [routerLink]="link()" fragment="agent">See jobs</a></p>
        </fn-alert>
      }
    }
  `,
  styles: `
    :host {
      display: block;
    }
    fn-alert {
      display: flex;
      margin-bottom: var(--space-4);
    }
  `,
})
export class AgentBanner {
  /** False when the agent's last heartbeat is too old; null before it is known. */
  readonly online = input<boolean | null>(null);
  readonly queued = input(0);
  readonly running = input(0);
  /** The ID of the job running now, such as agent_0014. */
  readonly current = input<string | null>(null);
  readonly latest = input<AgentBannerFailure | null>(null);
  readonly failure = input<AgentBannerFailure | null>(null);
  /** Where the agent's jobs are: the Settings screen. */
  readonly link = input('/settings');
  readonly dismissed = output<void>();

  protected readonly location = computed(() => {
    const job = this.latest();
    if (!job) return '';
    if (job.status === 'queued' && job.destination === 'Tutti')
      return `Waiting for Tutti · ${job.id}`;
    if (job.status === 'queued' && job.fellBack) return `Waiting for the local agent · ${job.id}`;
    if (job.status === 'running' && job.executor) return `Running ${job.id} · ${job.executor}`;
    if (job.status === 'succeeded' && job.executor) return `${job.id} succeeded · ${job.executor}`;
    return '';
  });

  protected readonly shown = computed(() => {
    if (this.failure()?.executor) return 'failed';
    if (this.location()) return 'location';
    if (this.online() === false) return 'offline';
    if (this.failure()) return 'failed';
    if (this.queued() + this.running() > 0) return 'working';
    return null;
  });

  protected readonly working = computed(() => {
    const jobs = this.queued() + this.running();
    return `Claude Code is working on ${jobs} ${jobs === 1 ? 'job' : 'jobs'}`;
  });
}
