import { type Locator, type Page } from '@playwright/test';

/** The Tags screen: its heading, its two tabs, Find by tag, the Manage tags list and the tag dialog, found the way a person finds them. */
export class TagsPage {
  readonly heading: Locator;
  readonly subtitle: Locator;
  readonly newTag: Locator;
  readonly table: Locator;
  readonly search: Locator;
  readonly sort: Locator;
  /** The pill the tag dialog previews. */
  readonly preview: Locator;
  /** Find by tag: the box that tags are typed in, and the list it offers. */
  readonly picker: Locator;
  readonly offered: Locator;
  /** The search read as a query. */
  readonly query: Locator;
  readonly text: Locator;
  /** The result in words. */
  readonly summary: Locator;
  readonly records: Locator;

  constructor(private readonly page: Page) {
    this.heading = page.getByRole('heading', { level: 1 });
    this.subtitle = this.heading.locator('xpath=following-sibling::p[1]');
    this.newTag = page.getByRole('main').getByRole('button', { name: 'New tag' }).first();
    this.table = page.getByRole('table', { name: 'Tags' });
    this.search = page.getByRole('searchbox', { name: 'Find a tag' });
    this.sort = page.getByRole('combobox', { name: 'Sort' });
    this.preview = page.getByRole('dialog').locator('.tag-preview .tag-pill');
    this.picker = page.getByRole('combobox', { name: 'Add a tag to the search' });
    this.offered = page.getByRole('grid', { name: 'Matching tags' }).getByRole('row');
    this.query = page.locator('.tag-query p');
    this.text = page.getByRole('searchbox', { name: 'Search titles and tags' });
    this.summary = page.locator('.rec-summary');
    this.records = page.getByRole('list', { name: 'Records' });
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

  /** The titles of the records listed, top to bottom. */
  get titles(): Locator {
    return this.records.locator('.rec-row__title');
  }

  /** The row of the record with that ID, such as src_0002. */
  record(id: string): Locator {
    return this.records.locator(`> li:has(a[href$="/${id}"])`);
  }

  /** The switch of a record type, such as Sources, with its number. */
  kind(name: string): Locator {
    return this.page.getByRole('group', { name: 'Record types' }).getByRole('button', { name });
  }

  /** How many sources, jobs and campaigns match, as the three switches show them. */
  get kinds(): Locator {
    return this.page.getByRole('group', { name: 'Record types' }).getByRole('button');
  }

  popular(name: string): Locator {
    return this.page.getByRole('button', { name: new RegExp(`^Add ${name}, used on`) });
  }

  /** Types in Tagged with and adds the highlighted tag: as one the record must have, or one to leave out. */
  async choose(text: string, leaveOut = false): Promise<void> {
    await this.picker.fill(text);
    await this.picker.press(leaveOut ? 'Shift+Enter' : 'Enter');
  }

  dialog(name: string): Locator {
    return this.page.getByRole('dialog', { name, exact: true });
  }

  toast(text: string): Locator {
    return this.page.getByRole('status').getByText(text);
  }
}
