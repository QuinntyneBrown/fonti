import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core';
import {
  AgentActivity,
  AgentApi,
  AgentSettingsDto,
  AgentJobDto,
  AgentJobPageDto,
  LiveUpdates,
} from '@fonti/api';
import {
  Alert,
  ButtonDirective,
  TextFieldDirective,
  Badge,
  EmptyState,
  Pagination,
  Table,
  clockTime,
  duration,
} from '@fonti/components';

const STATUS: Record<
  AgentJobDto['status'],
  { label: string; tone: 'success' | 'danger' | 'info' | '' }
> = {
  queued: { label: 'Queued', tone: '' },
  running: { label: 'Running', tone: 'info' },
  succeeded: { label: 'Succeeded', tone: 'success' },
  failed: { label: 'Failed', tone: 'danger' },
};

/**
 * The Claude Code agent on the Settings screen (L2-097): whether it is online, what it found of
 * Claude Code and what it is running, and its recent jobs, which change live as the hub says (L2-091).
 */
@Component({
  selector: 'fn-agent-section',
  imports: [Alert, ButtonDirective, TextFieldDirective, Badge, EmptyState, Pagination, Table],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section id="agent" class="agent" aria-labelledby="agent-title">
      <div class="agent__head">
        <h2 id="agent-title">Agent</h2>
        @if (status()) {
          <fn-badge [tone]="state().tone">{{ state().label }}</fn-badge>
        }
      </div>
      @if (status(); as s) {
        <form class="routing" (submit)="$event.preventDefault(); save()">
          <fieldset [disabled]="saving()">
            <legend>Run agent jobs</legend>
            <label
              ><input
                type="radio"
                name="queue"
                [checked]="form().agentQueue === 'here'"
                (change)="edit({ agentQueue: 'here' })"
              />
              Here</label
            >
            <label
              ><input
                type="radio"
                name="queue"
                [checked]="form().agentQueue === 'tutti'"
                (change)="edit({ agentQueue: 'tutti' })"
              />
              Tutti</label
            >
          </fieldset>
          @if (form().agentQueue === 'tutti') {
            <label for="tutti-address">Tutti address</label>
            <input
              fnTextField
              id="tutti-address"
              type="url"
              required
              #address
              [value]="form().tuttiAddress"
              [readOnly]="saving()"
              (input)="edit({ tuttiAddress: address.value })"
            />
            @if (s.tuttiStatus && s.tuttiAddress === form().tuttiAddress) {
              <p aria-live="polite">
                Tutti ·
                <fn-badge [tone]="s.tuttiStatus === 'Online' ? 'success' : 'danger'">{{
                  s.tuttiStatus
                }}</fn-badge>
              </p>
            }
            <p class="text-muted">
              Set <code>TUTTI_TOKEN</code> in the environment that runs Fonti. Only use an address
              you trust with your token and job data.
            </p>
            <fieldset [disabled]="saving()">
              <legend>When Tutti is unavailable</legend>
              <label
                ><input
                  type="radio"
                  name="policy"
                  [checked]="form().tuttiFallback === 'wait'"
                  (change)="edit({ tuttiFallback: 'wait' })"
                />
                Wait for Tutti</label
              >
              <label
                ><input
                  type="radio"
                  name="policy"
                  [checked]="form().tuttiFallback === 'here'"
                  (change)="edit({ tuttiFallback: 'here' })"
                />
                Run here instead</label
              >
            </fieldset>
          } @else {
            <p class="text-muted">
              The installed Claude Code agent runs jobs here with your sign-in. It needs no API key.
            </p>
          }
          <div class="form-actions">
            <button fnButton type="submit" variant="accent" [disabled]="saving()">
              {{ saving() ? 'Saving…' : 'Save agent settings' }}
            </button>
          </div>
          @if (feedback()) {
            <p role="status">{{ feedback() }}</p>
          }
        </form>
        <h3>Local agent</h3>
        @if (!s.online && s.agentQueue !== 'tutti') {
          <fn-alert
            tone="warning"
            heading="The Claude Code agent is not running. Install it with node scripts/install.mjs."
          >
            <p>Campaigns pause at their next checkpoint until it is back.</p>
          </fn-alert>
        } @else if (!s.claudeFound && s.agentQueue !== 'tutti') {
          <fn-alert tone="warning" heading="Install Claude Code and sign in once with claude.">
            <p>Until then each job fails. fonti agent finds it without a restart of Fonti.</p>
          </fn-alert>
        }
        <dl class="facts agent__facts">
          <div>
            <dt>Last seen</dt>
            <dd>{{ s.lastSeen ? 'At ' + time(s.lastSeen) : 'Never' }}</dd>
          </div>
          <div>
            <dt>Claude Code</dt>
            <dd>
              @if (s.online && s.claudeFound) {
                {{ s.claudeVersion }} at <span class="mono">{{ s.claudePath }}</span>
              } @else if (s.online) {
                Not found
              } @else {
                Unknown while the agent is offline
              }
            </dd>
          </div>
          <div>
            <dt>Queued</dt>
            <dd>{{ s.queued }}</dd>
          </div>
          <div>
            <dt>Running</dt>
            <dd>{{ s.running }}</dd>
          </div>
          <div>
            <dt>Running now</dt>
            <dd class="mono">{{ s.currentJob ?? 'None' }}</dd>
          </div>
        </dl>
      } @else if (unread()) {
        <fn-alert tone="danger" heading="Couldn’t read the agent’s status."
          ><p>Fonti didn’t answer. It tries again in a few seconds.</p></fn-alert
        >
      }
      <h3>Recent jobs</h3>
      @if (jobs(); as page) {
        @if (page.total === 0) {
          <fn-empty-state icon="clock" heading="No agent jobs yet" compact>
            <p>
              A campaign or discovery queues them. Each one shows here as it is queued, runs and
              ends.
            </p>
          </fn-empty-state>
        } @else {
          <fn-table caption="Recent agent jobs, newest first">
            <thead>
              <tr>
                <th scope="col">ID</th>
                <th scope="col">Kind</th>
                <th scope="col">Status</th>
                <th scope="col">Ran on</th>
                <th scope="col">Queued</th>
                <th scope="col">Took</th>
                <th scope="col">Summary</th>
              </tr>
            </thead>
            <tbody>
              @for (job of page.rows; track job.id) {
                <tr>
                  <td class="mono">{{ job.id }}</td>
                  <td>{{ job.kind === 'search' ? 'Search' : 'Ask' }}</td>
                  <td>
                    <fn-badge [tone]="label(job).tone">{{ label(job).label }}</fn-badge>
                  </td>
                  <td>{{ job.executor ?? '—' }}</td>
                  <td>{{ time(job.queuedAt) }}</td>
                  <td>{{ took(job) }}</td>
                  <td [class.text-danger]="job.status === 'failed'">{{ job.summary ?? '—' }}</td>
                </tr>
              }
            </tbody>
          </fn-table>
          @if (page.pages > 1) {
            <fn-pagination [pages]="page.pages" [(page)]="pageNumber" />
          }
        }
      }
    </section>
  `,
  styles: `
    .agent {
      margin-top: var(--space-8);
      display: grid;
      gap: var(--space-4);
      max-width: 60rem;
    }
    .agent__head {
      display: flex;
      align-items: center;
      gap: var(--space-3);
    }
    .routing,
    .routing fieldset {
      display: grid;
      gap: var(--space-3);
      min-width: 0;
    }
    .routing fieldset {
      background: var(--color-bg-surface-raised);
      border: 0;
      padding: var(--space-4);
    }
    .routing label {
      cursor: pointer;
    }
    .agent__facts {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(10rem, 1fr));
      gap: var(--space-4);
    }
    td.mono {
      white-space: nowrap;
    }
  `,
})
export class AgentSection {
  private readonly api = inject(AgentApi);
  private readonly live = inject(LiveUpdates);
  private readonly activity = inject(AgentActivity);

  protected readonly status = this.activity.status;
  private readonly draft = signal<AgentSettingsDto | null>(null);
  protected readonly saving = signal(false);
  protected readonly feedback = signal('');
  protected readonly form = computed<AgentSettingsDto>(
    () =>
      this.draft() ?? {
        agentQueue: this.status()?.agentQueue ?? 'here',
        tuttiAddress: this.status()?.tuttiAddress ?? 'https://tutti.local',
        tuttiFallback: this.status()?.tuttiFallback ?? 'wait',
      },
  );

  protected edit(change: Partial<AgentSettingsDto>): void {
    this.draft.set({ ...this.form(), ...change });
    this.feedback.set('');
  }

  protected async save(): Promise<void> {
    if (this.saving()) return;
    this.saving.set(true);
    try {
      const saved = await this.api.saveSettings(this.form());
      this.status.set(saved);
      this.draft.set(null);
      this.feedback.set(
        saved.agentQueue === 'tutti'
          ? 'Saved. New jobs run on Tutti.'
          : 'Saved. New jobs run here.',
      );
    } catch {
      this.feedback.set('Could not save agent settings. Check the HTTPS address and try again.');
    } finally {
      this.saving.set(false);
    }
  }

  protected readonly jobs = signal<AgentJobPageDto | null>(null);
  protected readonly unread = signal(false);
  protected readonly pageNumber = signal(1);

  protected readonly state = computed(() => {
    const s = this.status();
    if (!s?.online) return { label: 'Offline', tone: '' as const };
    if (!s.claudeFound) return { label: 'Claude Code not found', tone: 'danger' as const };
    return { label: 'Online', tone: 'success' as const };
  });

  constructor() {
    inject(DestroyRef).onDestroy(this.activity.watch());
    effect(() => {
      this.live.agentJobs();
      const page = this.pageNumber();
      untracked(() => void this.load(page));
    });
  }

  protected label(job: AgentJobDto) {
    return STATUS[job.status];
  }

  protected time(at: string): string {
    return clockTime(at);
  }

  protected took(job: AgentJobDto): string {
    return job.startedAt && job.endedAt
      ? duration(new Date(job.endedAt).getTime() - new Date(job.startedAt).getTime())
      : '—';
  }

  private async load(page: number): Promise<void> {
    try {
      this.jobs.set(await this.api.jobs(page));
      this.unread.set(false);
    } catch {
      this.unread.set(true);
    }
  }
}
