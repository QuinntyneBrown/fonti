import { type Locator, type Page } from '@playwright/test';

/** The Sources screen and its drawer, found the way a person finds them. */
export class SourcesPage {
  readonly heading: Locator;
  readonly subtitle: Locator;
  readonly list: Locator;
  readonly search: Locator;
  readonly needsYou: Locator;
  readonly drawer: Locator;
  readonly pages: Locator;

  constructor(private readonly page: Page) {
    this.heading = page.getByRole('heading', { level: 1 });
    this.subtitle = this.heading.locator('xpath=following-sibling::p[1]');
    this.list = page.getByRole('region', { name: 'All sources' });
    this.search = page.getByRole('searchbox', { name: 'Search sources by name or address' });
    this.needsYou = page.getByRole('region', { name: 'Needs you' });
    this.drawer = page.getByRole('dialog').first();
    this.pages = page.getByRole('navigation', { name: 'Pages' });
  }

  async open(path = '/sources'): Promise<void> {
    await this.page.goto(path);
  }

  /** A dialog over the drawer, such as "Approve this source?". */
  dialog(name: string): Locator {
    return this.page.getByRole('dialog', { name, exact: true });
  }

  /** A tab, such as "Awaiting review". */
  tab(label: string): Locator {
    return this.page.getByRole('group', { name: 'Status' }).getByRole('button', { name: new RegExp(`^${label} `) });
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

  /** A fact in the drawer, such as "Type". */
  fact(label: string): Locator {
    return this.drawer.getByRole('term').filter({ hasText: new RegExp(`^${label}$`) }).locator('xpath=following-sibling::dd[1]');
  }
}
