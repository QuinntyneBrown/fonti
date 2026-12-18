import { type Locator, type Page } from '@playwright/test';

/** The Campaigns screen and a campaign's page, found the way a person finds them. */
export class CampaignsPage {
  readonly heading: Locator;
  readonly subtitle: Locator;
  readonly coverage: Locator;

  constructor(private readonly page: Page) {
    this.heading = page.getByRole('heading', { level: 1 });
    this.subtitle = this.heading.locator('xpath=following-sibling::p[1]');
    this.coverage = page.getByRole('region', { name: 'Coverage by category and municipality' });
  }

  async open(path = '/campaigns'): Promise<void> {
    await this.page.goto(path);
  }

  dialog(name: string): Locator {
    return this.page.getByRole('dialog', { name, exact: true });
  }

  /** A stat on a campaign's page, such as "Plan steps". */
  stat(label: string): Locator {
    return this.page.getByText(label, { exact: true }).locator('xpath=following-sibling::*[1]');
  }

  /** A cell of the coverage grid. */
  cell(category: string, municipality: string): Locator {
    const index = ['Mississauga', 'Toronto', 'Brampton', 'Caledon'].indexOf(municipality);
    return this.coverage.getByRole('row').filter({ has: this.page.getByRole('rowheader', { name: category }) }).getByRole('cell').nth(index);
  }

  toast(text: string): Locator {
    return this.page.getByRole('status').getByText(text);
  }
}
