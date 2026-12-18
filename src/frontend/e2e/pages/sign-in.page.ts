import type { Locator, Page } from '@playwright/test';

/** The sign-in page that the link from fonti serve opens (L2-052). */
export class SignInPage {
  readonly heading: Locator;
  readonly goToFonti: Locator;
  readonly tryAgain: Locator;
  readonly printedLink: Locator;

  constructor(private readonly page: Page) {
    this.heading = page.getByRole('heading', { level: 1 });
    this.goToFonti = page.getByRole('link', { name: 'Go to Fonti' });
    this.tryAgain = page.getByRole('button', { name: 'Try again' });
    this.printedLink = page.locator('pre');
  }

  async open(token?: string): Promise<void> {
    await this.page.goto(token === undefined ? '/sign-in' : `/sign-in?token=${token}`);
  }
}
