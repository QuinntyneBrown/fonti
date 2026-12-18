import { type Locator, type Page } from '@playwright/test';

/** The Jobs screen and a run's page, found the way a person finds them. */
export class JobsPage {
  readonly heading: Locator;
  readonly subtitle: Locator;
  readonly list: Locator;
  readonly search: Locator;

  constructor(private readonly page: Page) {
    this.heading = page.getByRole('heading', { level: 1 });
    this.subtitle = this.heading.locator('xpath=following-sibling::p[1]');
    this.list = page.getByRole('region', { name: 'Runs, newest first' });
    this.search = page.getByRole('searchbox', { name: 'Search runs by source' });
  }

  async open(path = '/jobs'): Promise<void> {
    await this.page.goto(path);
  }

  dialog(name: string): Locator {
    return this.page.getByRole('dialog', { name, exact: true });
  }

  /** A result tab, such as "Failed". */
  tab(label: string): Locator {
    return this.page.getByRole('group', { name: 'Result' }).getByRole('button', { name: new RegExp(`^${label} `) });
  }

  /** A filter menu beside the search, such as "Type". */
  menu(name: string): Locator {
    return this.page.getByRole('group', { name: 'Filters' }).getByRole('combobox', { name });
  }

  rows(): Locator {
    return this.list.getByRole('article');
  }

  row(name: string): Locator {
    return this.rows().filter({ has: this.page.getByRole('link', { name, exact: true }) });
  }

  /** A stat on a run's page, such as "Events written". */
  stat(label: string): Locator {
    return this.page.getByText(label, { exact: true }).locator('xpath=following-sibling::*[1]');
  }

  /** A detail on a run's page, such as "Run ID". */
  fact(label: string): Locator {
    return this.page.getByRole('term').filter({ hasText: new RegExp(`^${label}$`) }).locator('xpath=following-sibling::dd[1]');
  }

  toast(text: string): Locator {
    return this.page.getByRole('status').getByText(text);
  }
}
