import { type Locator, type Page } from '@playwright/test';

/** Edit tags beside a result of Find by tag, and the editor it opens, found the way a person finds them. */
export class TagEditor {
  /** The editor that is open. */
  readonly dialog: Locator;
  readonly title: Locator;
  /** The record's tags, in the order they were assigned. */
  readonly held: Locator;
  readonly box: Locator;
  /** What the list offers: tags, then Create tag. */
  readonly options: Locator;
  readonly tryAgain: Locator;
  /** The line above the list that says a record left the result. */
  readonly notice: Locator;

  constructor(private readonly page: Page) {
    this.dialog = page.getByRole('dialog', { name: /^Edit tags for / });
    this.title = this.dialog.locator('.tag-editor__title');
    this.held = this.dialog.getByRole('list', { name: 'Tags on this record' }).getByRole('listitem');
    this.box = this.dialog.getByRole('combobox', { name: 'Find or create a tag' });
    this.options = this.dialog.getByRole('listbox', { name: 'Tags to add' }).getByRole('option');
    this.tryAgain = this.dialog.getByRole('button', { name: 'Try again' });
    this.notice = page.locator('.rec-notice');
  }

  /** Edit tags in a row of the list. */
  trigger(row: Locator): Locator {
    return row.getByRole('button', { name: /^Edit tags for / });
  }

  option(name: string | RegExp): Locator {
    return this.dialog.getByRole('option', { name });
  }

  remove(tag: string): Locator {
    return this.dialog.getByRole('button', { name: new RegExp(`^Remove ${tag} from `) });
  }
}
