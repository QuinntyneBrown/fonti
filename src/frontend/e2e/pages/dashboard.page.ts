import { type Locator, type Page } from '@playwright/test';

/** The dashboard, found the way a person finds it: by headings, names and text. */
export class DashboardPage {
  readonly heading: Locator;
  readonly subtitle: Locator;
  readonly lastRuns: Locator;
  readonly needsYou: Locator;
  readonly campaign: Locator;

  constructor(private readonly page: Page) {
    this.heading = page.getByRole('heading', { level: 1 });
    this.subtitle = this.heading.locator('xpath=following-sibling::p[1]');
    this.lastRuns = page.getByRole('region', { name: 'Last runs' });
    this.needsYou = page.getByRole('region', { name: 'Needs you' });
    this.campaign = page.getByRole('region', { name: /^Campaigns?$/ });
  }

  async open(): Promise<void> {
    await this.page.goto('/');
  }

  /** A count by its label, such as "Sources". */
  stat(label: string): Locator {
    return this.page.getByRole('main').getByText(label, { exact: true }).locator('xpath=..');
  }

  /** Each run in Last runs, newest first. */
  runs(): Locator {
    return this.lastRuns.getByRole('article');
  }
}
