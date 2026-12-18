import { type Locator, type Page } from '@playwright/test';
import { TagsPage } from './tags.page';

/** Manage tags with a row's Merge and Delete actions and their two dialogs (L2-082), found the way a person finds them. */
export class TagRemovalPage extends TagsPage {
  /** The Merge tags dialog, its selector, and the sentence that says what will change. */
  readonly mergeDialog: Locator;
  readonly mergeInto: Locator;
  readonly effect: Locator;
  /** The pills a dialog shows: the tag that goes and, for a merge, the tag that stays. */
  readonly pills: Locator;

  constructor(private readonly screen: Page) {
    super(screen);
    this.mergeDialog = this.dialog('Merge tags');
    this.mergeInto = this.mergeDialog.getByRole('combobox', { name: 'Merge into' });
    this.effect = screen.getByRole('dialog').locator('.tag-effect');
    this.pills = screen.getByRole('dialog').locator('.tag-merge .tag-pill, .tag-doomed .tag-pill');
  }

  merge(name: string): Locator {
    return this.screen.getByRole('button', { name: `Merge ${name} into another tag` });
  }

  delete(name: string): Locator {
    return this.screen.getByRole('button', { name: `Delete ${name}`, exact: true });
  }

  deleteDialog(name: string): Locator {
    return this.dialog(`Delete ‘${name}’?`);
  }

  /** The link on a row's pill, where the focus goes when the row above it is removed. */
  find(name: string): Locator {
    return this.screen.getByRole('link', { name: `Find records tagged ${name}`, exact: true });
  }

  /** A button of the dialog that is open. */
  button(name: string): Locator {
    return this.screen.getByRole('dialog').getByRole('button', { name, exact: true });
  }
}
