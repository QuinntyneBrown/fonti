import { test as base, type Page, type Route } from '@playwright/test';
import { serveApp } from './app';

type Handler = (route: Route) => Promise<void> | void;

/** A faked Fonti API. Any request a test has not faked fails it, so no test reaches a real backend. */
export class FakeApi {
  private readonly handlers = new Map<string, Handler>();
  readonly unexpected: string[] = [];

  constructor(private readonly page: Page) {}

  async install(): Promise<void> {
    await this.page.route('**/api/**', async (route) => {
      const url = new URL(route.request().url());
      const key = `${route.request().method()} ${url.pathname}`;
      const handler = this.handlers.get(key);
      if (handler) {
        await handler(route);
        return;
      }
      this.unexpected.push(key);
      await route.fulfill({ status: 501, json: { title: `Not faked: ${key}` } });
    });
  }

  json(method: string, path: string, body: unknown, status = 200): void {
    this.handlers.set(`${method} ${path}`, (route) => route.fulfill({ status, json: body }));
  }
}

/** Every test gets the built app and the fake API, whether or not it asks for them. */
export const test = base.extend<{ api: FakeApi }>({
  api: [
    async ({ context, page }, use) => {
      const api = new FakeApi(page);
      await serveApp(context, api.unexpected);
      await api.install();
      await use(api);
      if (api.unexpected.length > 0) {
        throw new Error(`Requests the test did not fake: ${api.unexpected.join(', ')}`);
      }
    },
    { auto: true },
  ],
});

export { expect } from '@playwright/test';
