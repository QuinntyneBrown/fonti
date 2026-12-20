import type { Locator, Page } from '@playwright/test';

/** The Agent section of the Settings screen, and the live job banner (L2-097). */
export class AgentPage {
  readonly section: Locator;
  readonly jobs: Locator;
  readonly banner: Locator;
  /** The pill beside the heading: Online, Offline or Claude Code not found. */
  readonly state: Locator;

  constructor(private readonly page: Page) {
    this.section = page.getByRole('region', { name: 'Agent', exact: true });
    this.jobs = page
      .getByRole('region', { name: 'Recent agent jobs, newest first' })
      .getByRole('row');
    this.banner = page.locator('fn-agent-banner');
    this.state = this.section.locator('.agent__head fn-badge');
  }

  async openSettings(): Promise<void> {
    await this.page.goto('/settings');
  }

  /** The section's facts, by their term: Last seen, Claude Code, Queued, Running and Running now. */
  fact(term: string): Locator {
    return this.section
      .locator('dl > div')
      .filter({ has: this.page.getByRole('term').filter({ hasText: new RegExp(`^${term}$`) }) })
      .getByRole('definition');
  }

  job(id: string): Locator {
    return this.jobs.filter({ hasText: id });
  }
}
