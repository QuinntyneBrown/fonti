import type { Locator, Page } from '@playwright/test';

/** The application shell: the side rail from 768 px, and below it the header and the bottom bar (L2-058). */
export class ShellPage {
  readonly heading: Locator;
  readonly rail: Locator;
  readonly header: Locator;
  readonly bottomBar: Locator;
  readonly more: Locator;

  constructor(private readonly page: Page) {
    this.heading = page.getByRole('heading', { level: 1 });
    this.rail = page.getByRole('complementary');
    this.header = page.getByRole('banner');
    this.bottomBar = page.getByRole('navigation', { name: 'Fonti' }).filter({ has: page.getByText('More', { exact: true }) });
    this.more = this.bottomBar.getByText('More', { exact: true });
  }

  async open(path: string): Promise<void> {
    await this.page.goto(path);
  }

  /** A link in the navigation that is showing. */
  link(name: string): Locator {
    return this.page.getByRole('navigation', { name: 'Fonti' }).getByRole('link', { name }).locator('visible=true');
  }
}
