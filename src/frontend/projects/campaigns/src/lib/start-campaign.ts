import { ChangeDetectionStrategy, Component, computed, effect, inject, input, model, signal, untracked } from '@angular/core';
import { Router } from '@angular/router';
import { CampaignRefused, CampaignsApi, ProfileChoiceDto } from '@fonti/api';
import { Alert, ButtonDirective, ButtonLinkDirective, Dialog, FormField, SelectDirective, TextFieldDirective, count } from '@fonti/components';

/** The hours a campaign may run for (L2-056). */
export const HOURS_RULE = 'Choose from 1 hour to 30 days (720 hours).';

/** Starts a campaign for a profile, for 1 to 720 hours, then opens it (L2-056, L2-044). */
@Component({
  selector: 'fn-start-campaign',
  imports: [Alert, ButtonDirective, ButtonLinkDirective, Dialog, FormField, SelectDirective, TextFieldDirective],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fn-dialog [(open)]="open" heading="Start a campaign">
      @if (refused(); as refused) {
        <fn-alert tone="danger">
          <p>
            @if (refused.campaignId) {
              A campaign for this profile is already running. Stop it first, or let it finish.
            } @else {
              <b>Couldn’t start it.</b> {{ refused.reason ?? 'Fonti didn’t answer. Try again.' }}
            }
          </p>
          @if (refused.campaignId) {
            <a actions fnButton variant="primary" [href]="'/campaigns/' + refused.campaignId" (click)="open.set(false)">
              Open the running campaign
            </a>
          }
        </fn-alert>
      }
      <div class="stack">
        <fn-form-field controlId="campaign-profile" label="Profile">
          <select fnSelect [value]="profileId()" (change)="pick($event)">
            @for (profile of profiles(); track profile.id) {
              <option [value]="profile.id">{{ profile.name }}</option>
            }
          </select>
        </fn-form-field>
        <fn-form-field controlId="campaign-hours" label="Run for, in hours" [help]="help()" [error]="invalid() ? rule : ''">
          <input
            fnTextField
            class="hours"
            type="number"
            min="1"
            max="720"
            inputmode="numeric"
            [value]="hours()"
            (input)="typed($event)"
          />
        </fn-form-field>
        @if (profile()) {
          <p class="box box--quiet">
            Plan: {{ plan() }}, {{ first() }} first. {{ approval() }}
          </p>
        }
      </div>
      <button footer fnButton [disabled]="busy()" (click)="open.set(false)">Cancel</button>
      <button footer fnButton variant="accent" [busy]="busy()" [disabled]="!profile()" (click)="start()">
        {{ busy() ? 'Starting…' : 'Start campaign' }}
      </button>
    </fn-dialog>
  `,
  styles: `
    .hours {
      max-width: 8rem;
    }
  `,
})
export class StartCampaign {
  private readonly api = inject(CampaignsApi);
  private readonly router = inject(Router);

  readonly profiles = input.required<readonly ProfileChoiceDto[]>();
  /** The profile to start with, such as the one a finished campaign ran for. */
  readonly initialProfile = input<string | null>(null);
  readonly open = model(false);

  protected readonly rule = HOURS_RULE;
  protected readonly profileId = signal('');
  protected readonly hours = signal('72');
  protected readonly invalid = signal(false);
  protected readonly busy = signal(false);
  protected readonly refused = signal<CampaignRefused | null>(null);

  protected readonly profile = computed(() => this.profiles().find((p) => p.id === this.profileId()) ?? null);
  protected readonly help = computed(() => {
    const requests = this.profile()?.maxRequestsPerDay;
    return `1 to 720 hours. It stops sooner if its plan is done.${requests ? ` Up to ${count(requests)} requests a day.` : ''}`;
  });
  protected readonly plan = computed(() => {
    const p = this.profile();
    if (!p) return '';
    const queries = p.fewestQueries === p.mostQueries ? String(p.mostQueries) : `${p.fewestQueries}–${p.mostQueries}`;
    return `${p.categories} categories × ${p.municipalities} municipalities × ${queries} ${p.mostQueries === 1 ? 'query' : 'queries'} = ${count(p.steps)} steps`;
  });

  protected readonly first = computed(() => this.profile()?.firstMunicipalities.join(' and ') ?? '');
  protected readonly approval = computed(() =>
    this.profile()?.autoApprove
      ? 'Sources that pass every rule are approved and start running; the rest wait for you.'
      : 'Every source it finds waits for you to approve it.',
  );

  constructor() {
    effect(() => {
      if (!this.open()) return;
      untracked(() => {
        const profiles = this.profiles();
        const first = profiles.find((p) => p.id === this.initialProfile()) ?? profiles[0];
        this.profileId.set(first?.id ?? '');
        this.hours.set(String(first?.durationHours ?? 72));
        this.invalid.set(false);
        this.refused.set(null);
      });
    });
  }

  protected pick(event: Event): void {
    const id = (event.target as HTMLSelectElement).value;
    this.profileId.set(id);
    this.hours.set(String(this.profile()?.durationHours ?? this.hours()));
  }

  protected typed(event: Event): void {
    this.hours.set((event.target as HTMLInputElement).value);
    this.invalid.set(false);
  }

  protected async start(): Promise<void> {
    const hours = Number(this.hours());
    if (!Number.isInteger(hours) || hours < 1 || hours > 720) {
      this.invalid.set(true);
      return;
    }

    this.busy.set(true);
    this.refused.set(null);
    try {
      const started = await this.api.start(this.profileId(), hours);
      this.open.set(false);
      await this.router.navigateByUrl(`/campaigns/${started.line.id}`);
    } catch (problem) {
      const refused = problem instanceof CampaignRefused ? problem : new CampaignRefused(null);
      if (refused.reason === HOURS_RULE) this.invalid.set(true);
      else this.refused.set(refused);
    } finally {
      this.busy.set(false);
    }
  }
}
