import { type Locator, type Page } from '@playwright/test';

/** The Troubleshoot screen, found the way a person finds it. */
export class TroubleshootPage {
  readonly heading: Locator;
  /** The list of sources to troubleshoot. */
  readonly queue: Locator;
  /** The one source shown, headed by its name. */
  readonly current: Locator;
  readonly position: Locator;
  readonly runs: Locator;
  readonly changed: Locator;
  readonly tried: Locator;
  readonly note: Locator;

  constructor(private readonly page: Page) {
    this.heading = page.getByRole('heading', { level: 1 });
    this.queue = page.getByRole('navigation', { name: 'Sources to troubleshoot' });
    this.current = page.getByRole('region', { name: 'The source shown' });
    this.position = this.current.getByText(/^\d+ of \d+$/);
    this.runs = this.current.getByRole('region', { name: 'Last 10 runs' });
    this.changed = this.current.getByRole('table', { name: 'What changed since the last good run' });
    this.tried = this.current.getByRole('region', { name: 'What you’ve tried' });
    this.note = this.tried.getByRole('textbox', { name: 'What you tried' });
  }

  async open(): Promise<void> {
    await this.page.goto('/sources/troubleshoot');
  }

  /** The source's name, as the heading of what is shown. */
  shown(name: string): Locator {
    return this.current.getByRole('heading', { level: 2, name, exact: true });
  }

  item(name: string): Locator {
    return this.queue.getByRole('listitem').filter({ hasText: name });
  }

  action(name: string): Locator {
    return this.current.getByRole('button', { name, exact: true });
  }

  dialog(name: string): Locator {
    return this.page.getByRole('dialog', { name, exact: true });
  }

  toast(text: string | RegExp): Locator {
    return this.page.getByRole('status').getByText(text);
  }
}
