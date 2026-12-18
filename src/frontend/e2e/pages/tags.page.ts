import { type Locator, type Page } from '@playwright/test';

/** The Tags screen: its heading, its two tabs, the Manage tags list and the tag dialog, found the way a person finds them. */
export class TagsPage {
  readonly heading: Locator;
  readonly subtitle: Locator;
  readonly newTag: Locator;
  readonly table: Locator;
  readonly search: Locator;
  readonly sort: Locator;
  /** The pill the tag dialog previews. */
  readonly preview: Locator;

  constructor(private readonly page: Page) {
    this.heading = page.getByRole('heading', { level: 1 });
    this.subtitle = this.heading.locator('xpath=following-sibling::p[1]');
    this.newTag = page.getByRole('main').getByRole('button', { name: 'New tag' }).first();
    this.table = page.getByRole('table', { name: 'Tags' });
    this.search = page.getByRole('searchbox', { name: 'Find a tag' });
    this.sort = page.getByRole('combobox', { name: 'Sort' });
    this.preview = page.getByRole('dialog').locator('.tag-preview .tag-pill');
  }

  async open(path = '/tags?tab=manage'): Promise<void> {
    await this.page.goto(path);
  }

  tab(name: string): Locator {
    return this.page.getByRole('tab', { name, exact: true });
  }

  /** The tags listed, top to bottom. */
  get names(): Locator {
    return this.table.locator('.tag-pill');
  }

  /** The row of the tag with that name. */
  row(name: string): Locator {
    return this.table.getByRole('row').filter({ has: this.page.locator('.tag-pill').getByText(name, { exact: true }) });
  }

  edit(name: string): Locator {
    return this.page.getByRole('button', { name: `Rename or edit ${name}` });
  }

  dialog(name: string): Locator {
    return this.page.getByRole('dialog', { name, exact: true });
  }

  toast(text: string): Locator {
    return this.page.getByRole('status').getByText(text);
  }
}
