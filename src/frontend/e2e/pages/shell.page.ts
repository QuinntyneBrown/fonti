import type { Locator, Page } from '@playwright/test';

/** The application shell: one lazy route per feature library. */
export class ShellPage {
  readonly heading: Locator;

  constructor(private readonly page: Page) {
    this.heading = page.getByRole('heading', { level: 1 });
  }

  async open(path: string): Promise<void> {
    await this.page.goto(path);
  }
}
