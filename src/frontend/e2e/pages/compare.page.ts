import { type Locator, type Page } from '@playwright/test';

/** The Compare sources screen and its possible duplicates, found the way a person finds them. */
export class ComparePage {
  readonly heading: Locator;
  readonly table: Locator;

  constructor(private readonly page: Page) {
    this.heading = page.getByRole('heading', { level: 1 });
    this.table = page.getByRole('table', { name: 'Sources side by side' });
  }

  async open(query = ''): Promise<void> {
    await this.page.goto(`/sources/compare${query}`);
  }

  tab(name: string): Locator {
    return this.page.getByRole('tab', { name, exact: true });
  }

  /** The cells of a row, such as "Score", after its heading. */
  row(label: string): Locator {
    return this.table.getByRole('row').filter({ has: this.page.getByRole('rowheader', { name: label, exact: true }) });
  }

  cells(label: string): Locator {
    return this.row(label).getByRole('cell');
  }

  /** A set of possible duplicates, by its domain. */
  set(domain: string): Locator {
    return this.page.getByRole('region', { name: domain, exact: true });
  }

  /** A dialog that asks before an action, such as "Keep … ?". */
  confirm(name: string): Locator {
    return this.page.getByRole('alertdialog', { name, exact: true });
  }

  toast(text: string | RegExp): Locator {
    return this.page.getByRole('status').getByText(text);
  }
}
