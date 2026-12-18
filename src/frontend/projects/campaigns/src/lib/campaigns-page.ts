import { ChangeDetectionStrategy, Component, computed, effect, inject, signal, untracked } from '@angular/core';
import { CampaignListDto, CampaignsApi, LiveUpdates } from '@fonti/api';
import { ButtonDirective, CampaignCard, EmptyState, Icon, PageHeader, Skeleton } from '@fonti/components';
import { CampaignToasts } from './campaign-toasts';
import { StartCampaign } from './start-campaign';
import { active, state, summary, window } from './words';

/** Every campaign, the running ones first, with their progress; and Start a campaign (L2-056, L2-045). */
@Component({
  selector: 'fn-campaigns-page',
  imports: [ButtonDirective, CampaignCard, EmptyState, Icon, PageHeader, Skeleton, StartCampaign],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './campaigns-page.html',
})
export class CampaignsPage {
  private readonly api = inject(CampaignsApi);
  private readonly live = inject(LiveUpdates);
  private readonly campaignToasts = inject(CampaignToasts);

  /** The campaigns, or null while they load. */
  protected readonly list = signal<CampaignListDto | null>(null);
  protected readonly failed = signal(false);
  protected readonly starting = signal(false);
  private request = 0;

  protected readonly running = computed(() => (this.list()?.campaigns ?? []).filter(active));
  protected readonly earlier = computed(() => (this.list()?.campaigns ?? []).filter((c) => !active(c)));
  protected readonly subtitle = computed(() => {
    const all = this.list()?.campaigns;
    if (!all) return '\u00a0';
    return all.length ? `${this.running().length} running · ${all.length} in all` : 'None yet';
  });

  constructor() {
    effect(() => {
      this.live.campaigns();
      untracked(() => void this.load());
    });
  }

  protected tryAgain(): void {
    this.failed.set(false);
    this.list.set(null);
    void this.load();
  }

  private async load(): Promise<void> {
    const request = ++this.request;
    try {
      const list = await this.api.list();
      if (request !== this.request) return;
      this.list.set(list);
      this.failed.set(false);
      this.campaignToasts.saw(list.campaigns);
    } catch {
      if (request === this.request) this.failed.set(true);
    }
  }

  protected readonly state = state;
  protected readonly summary = summary;
  protected readonly window = window;
}
