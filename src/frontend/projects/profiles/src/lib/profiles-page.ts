import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { ProfileListDto, ProfilesApi } from '@fonti/api';
import { ButtonDirective, EmptyState, Icon, PageHeader, ProfileCard, Skeleton, plural } from '@fonti/components';
import { facts, running } from './words';

/** Every profile in the profiles folder, with its scope, sources and last campaign (L2-038). */
@Component({
  selector: 'fn-profiles-page',
  imports: [ButtonDirective, EmptyState, Icon, PageHeader, ProfileCard, Skeleton],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @let l = list();
    <fn-page-header heading="Profiles" [subtitle]="subtitle()" />
    @if (failed()) {
      <fn-empty-state heading="Couldn’t read the profiles." icon="alert" error>
        <p class="text-muted">Fonti reads them from the profiles folder. Check that the folder exists and try again.</p>
        <button fnButton (click)="tryAgain()"><fn-icon name="refresh" />Try again</button>
      </fn-empty-state>
    } @else if (!l) {
      <p class="sr-only" role="status">Loading the profiles…</p>
      <fn-skeleton shape="row" />
      <fn-skeleton shape="row" />
    } @else if (!l.profiles.length) {
      <fn-empty-state heading="No profiles yet" icon="profiles">
        <p class="text-muted">
          A profile is a JSON file in the profiles folder that sets what a topic covers, where, and for whom. Add one,
          then come back.
        </p>
        <p class="mono">{{ l.folder }}/&lt;profile-id&gt;.json</p>
      </fn-empty-state>
    } @else {
      <div class="camp-list">
        @for (p of l.profiles; track p.id) {
          <fn-profile-card
            [heading]="p.name ?? p.id"
            [href]="'/profiles/' + p.id"
            [status]="p.problems ? plural(p.problems, 'problem', 'problems') : running(p.lastCampaign) ? 'Campaign running' : ''"
            [tone]="p.problems ? 'bad' : 'good'"
            [description]="p.problems ? 'This file has problems, so nothing can run for it. Open it to see them.' : (p.description ?? '')"
            [facts]="facts(p)"
          />
        }
      </div>
    }
  `,
})
export class ProfilesPage {
  private readonly api = inject(ProfilesApi);

  /** The profiles, or null while they load. */
  protected readonly list = signal<ProfileListDto | null>(null);
  protected readonly failed = signal(false);

  constructor() {
    void this.load();
  }

  protected subtitle(): string {
    const l = this.list();
    if (!l) return '\u00a0';
    return l.profiles.length ? `${plural(l.profiles.length, 'profile', 'profiles')} · read from ${l.folder}` : 'None yet';
  }

  protected tryAgain(): void {
    this.failed.set(false);
    void this.load();
  }

  private async load(): Promise<void> {
    try {
      this.list.set(await this.api.list());
    } catch {
      this.failed.set(true);
    }
  }

  protected readonly facts = facts;
  protected readonly plural = plural;
  protected readonly running = running;
}
