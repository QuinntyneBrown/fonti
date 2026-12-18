import { type Locator, type Page } from '@playwright/test';

/** The query editor of Find by tag (L2-081), found the way a person finds it. */
export class TagQueryPage {
  /** In the tag picker: opens the editor. */
  readonly editAsQuery: Locator;
  readonly editor: Locator;
  readonly backToTags: Locator;
  /** What is wrong with the query, and where. */
  readonly problem: Locator;

  constructor(page: Page) {
    this.editAsQuery = page.getByRole('button', { name: 'Edit as query' });
    this.editor = page.getByRole('textbox', { name: 'Query' });
    this.backToTags = page.getByRole('button', { name: 'Back to tags' });
    this.problem = page.getByRole('region', { name: 'Query' }).getByRole('alert');
  }
}
