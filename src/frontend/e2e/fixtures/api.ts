import type { CampaignListDto, DashboardDto, JobPageDto, ProfileListDto, SettingsDto, SourceOverviewDto, SourcePageDto, TaggedPageDto } from '@fonti/api';
import { test as base, type Page, type Route } from '@playwright/test';
import { serveApp } from './app';

type Handler = (route: Route) => Promise<void> | void;

/** What GET /api/session answers once the browser is signed in. */
export const SIGNED_IN = { address: '127.0.0.1:4590', version: '0.1.0' };

/** What GET /api/dashboard answers when nothing has been set up: no sources, runs or campaigns. */
export const EMPTY_DASHBOARD: DashboardDto = {
  today: '2026-12-17',
  sources: { total: 0, approved: 0, awaitingReview: 0, rejected: 0, retired: 0, needAttention: 0 },
  jobsRunning: 0,
  jobsQueued: 0,
  eventsToday: 0,
  campaigns: [],
  lastRuns: [],
};

/** What GET /api/sources answers when the catalog is empty. */
export const NO_SOURCES: SourcePageDto = {
  counts: { all: 0, approved: 0, attention: 0, review: 0, rejected: 0, retired: 0 },
  matching: 0,
  page: 1,
  pages: 1,
  rows: [],
  needAttention: [],
  choices: { types: [], topics: [], categories: [], tags: [], collections: [] },
  plainSearch: false,
  filterCounts: null,
};

/** What GET /api/sources/overview answers when the catalog is empty (L2-073). */
export const EMPTY_OVERVIEW: SourceOverviewDto = {
  total: 0,
  working: 0,
  failing: 0,
  awaitingReview: 0,
  neverRun: 0,
  public: 0,
  private: 0,
  unknownVisibility: 0,
  scoreBands: [0, 0, 0, 0, 0],
  unscored: 0,
  changes: null,
};

/** What GET /api/tagged answers when the catalog holds no source, run or campaign (L2-079). */
export const NOTHING_TAGGED: TaggedPageDto = { sources: 0, jobs: 0, campaigns: 0, matching: 0, empty: true, page: 1, pages: 1, rows: [] };

/** A request the app sent to the fake API. */
export const NO_JOBS: JobPageDto = {
  counts: { all: 0, running: 0, queued: 0, succeeded: 0, failed: 0, cancelled: 0 },
  eventsToday: 0,
  matching: 0,
  page: 1,
  pages: 1,
  rows: [],
  queued: [],
  topics: [],
};

/** No campaigns yet, and no profile to start one for. */
export const NO_CAMPAIGNS: CampaignListDto = { campaigns: [], profiles: [] };

/** No profile in the folder. */
export const NO_PROFILES: ProfileListDto = { folder: '~/.fonti/profiles', profiles: [] };

/** The settings at first run, with a contact. */
export const DEFAULT_SETTINGS: SettingsDto = {
  contact: 'https://example.org/fonti',
  delaySeconds: 1,
  maxRequestsPerDay: 20000,
  model: 'claude-sonnet-5-5',
  models: ['claude-sonnet-5-5', 'claude-opus-5-5', 'claude-haiku-5-5'],
  modelKeyEnv: 'ANTHROPIC_API_KEY',
  maxTokensPerDay: 2000000,
  userAgent: 'Fonti/0.1',
  file: '~/.fonti/config.json',
  dataFolder: '~/.fonti',
  address: '127.0.0.1:4590',
};

/** What Fonti answers when it refuses a request: a status and why, in `title`, with anything more it says, such as a `position`. */
export class Refused {
  constructor(
    readonly title: string,
    readonly status = 400,
    readonly more: Record<string, unknown> = {},
  ) {}
}

export interface SentRequest {
  query: URLSearchParams;
  body: unknown;
}

/**
 * A faked Fonti API. Any request a test has not faked fails it, so no test reaches a real backend.
 * Paths are matched without their query; read the query from `sent`.
 */
export class FakeApi {
  private readonly handlers = new Map<string, Handler>();
  private readonly requests = new Map<string, SentRequest[]>();
  readonly unexpected: string[] = [];

  constructor(private readonly page: Page) {
    // Signed in, as after opening the link fonti serve printed. A test of signing in changes it.
    this.json('GET', '/api/session', SIGNED_IN);
    this.json('GET', '/api/dashboard', EMPTY_DASHBOARD);
    this.json('GET', '/api/sources', NO_SOURCES);
    this.json('GET', '/api/sources/overview', EMPTY_OVERVIEW);
    this.json('GET', '/api/views', []);
    this.json('GET', '/api/collections', []);
    this.json('GET', '/api/jobs', NO_JOBS);
    this.json('GET', '/api/campaigns', NO_CAMPAIGNS);
    this.json('GET', '/api/tags', []);
    this.json('GET', '/api/tagged', NOTHING_TAGGED);
    this.json('GET', '/api/profiles', NO_PROFILES);
    this.json('GET', '/api/settings', DEFAULT_SETTINGS);
  }

  async install(): Promise<void> {
    await this.page.addInitScript(fakeEventSource);
    await this.page.route('**/api/**', async (route) => {
      const request = route.request();
      const url = new URL(request.url());
      const key = `${request.method()} ${url.pathname}`;
      const handler = this.handlers.get(key);
      if (!handler) {
        this.unexpected.push(key);
        await route.fulfill({ status: 501, json: { title: `Not faked: ${key}` } });
        return;
      }
      const text = request.postData();
      let body: unknown = text;
      try {
        body = text === null ? undefined : JSON.parse(text);
      } catch {
        // Not JSON: keep the text.
      }
      this.requests.set(key, [...(this.requests.get(key) ?? []), { query: url.searchParams, body }]);
      await handler(route);
    });
  }

  /** Answers `method path` with JSON, now and every time it is asked again. */
  json(method: string, path: string, body: unknown, status = 200): void {
    this.handlers.set(`${method} ${path}`, (route) => route.fulfill({ status, json: body }));
  }

  /** Answers `method path` with what `body` makes of the request's query and of what it sent, as a search or a change does. A `Refused` is answered as Fonti refuses. */
  answer(method: string, path: string, body: (query: URLSearchParams, sent: unknown) => unknown): void {
    this.handlers.set(`${method} ${path}`, (route) => {
      const made = body(new URL(route.request().url()).searchParams, route.request().postDataJSON());
      return made instanceof Refused ? route.fulfill({ status: made.status, json: { title: made.title, ...made.more } }) : route.fulfill({ json: made });
    });
  }

  /** Answers `method path` as fonti serve does when it has stopped: the request fails. */
  fail(method: string, path: string): void {
    this.handlers.set(`${method} ${path}`, (route) => route.abort('connectionrefused'));
  }

  /** Like `json`, but each answer waits until the test calls the function it returns. Use it to see a loading state. */
  hold(method: string, path: string, body: unknown, status = 200): () => void {
    let release!: () => void;
    const released = new Promise<void>((resolve) => (release = resolve));
    this.handlers.set(`${method} ${path}`, async (route) => {
      await released;
      await route.fulfill({ status, json: body });
    });
    return release;
  }

  /** What the app sent to `method path`, oldest first. Wait for it with `expect.poll(() => api.sent(...))`. */
  sent(method: string, path: string): SentRequest[] {
    return this.requests.get(`${method} ${path}`) ?? [];
  }

  /** Sends a server-sent event on /api/stream, as Fonti does when a source, job or campaign changes. */
  async push(type: string, data: unknown): Promise<void> {
    await this.page.waitForFunction(() => (window as unknown as FakeWindow).__fontiStreams?.some((s) => s.readyState === 1));
    await this.page.evaluate(([type, data]) => (window as unknown as FakeWindow).__fontiPush(type, data), [type, JSON.stringify(data)] as const);
  }

  /** Breaks /api/stream, as a stopped `fonti serve` does. */
  async disconnect(): Promise<void> {
    await this.page.evaluate(() => (window as unknown as FakeWindow).__fontiDisconnect());
  }
}

interface FakeStream {
  readyState: number;
}

interface FakeWindow {
  __fontiStreams?: FakeStream[];
  __fontiPush(type: string, data: string): void;
  __fontiDisconnect(): void;
}

/**
 * Runs in the page before the app. A response can only be sent whole, so /api/stream is answered by
 * this stand-in for EventSource, which the test drives with push and disconnect. Other addresses
 * use the real EventSource, and so reach the fake API, which fails the test.
 */
function fakeEventSource(): void {
  const Real = window.EventSource;
  const streams: (EventTarget & { readyState: number; onopen?: unknown; onmessage?: unknown; onerror?: unknown })[] = [];
  const fire = (stream: (typeof streams)[number], event: Event) => {
    stream.dispatchEvent(event);
    const handler = (stream as unknown as Record<string, unknown>)[`on${event.type}`];
    if (typeof handler === 'function') handler.call(stream, event);
  };

  class FakeEventSource extends EventTarget {
    static readonly CONNECTING = 0;
    static readonly OPEN = 1;
    static readonly CLOSED = 2;
    readyState = 0;
    readonly withCredentials = false;
    onopen: unknown = null;
    onmessage: unknown = null;
    onerror: unknown = null;

    constructor(readonly url: string) {
      super();
      streams.push(this);
      // Not setTimeout, which page.clock stops: the stream opens whether or not the test moves the clock.
      queueMicrotask(() => {
        if (this.readyState === 0) {
          this.readyState = 1;
          fire(this, new Event('open'));
        }
      });
    }

    close(): void {
      this.readyState = 2;
    }
  }

  const Stand = function (this: unknown, url: string | URL, init?: EventSourceInit) {
    const address = new URL(url, location.href);
    return address.origin === location.origin && address.pathname === '/api/stream'
      ? new FakeEventSource(address.href)
      : new Real(url, init);
  } as unknown as typeof EventSource;
  Object.assign(Stand, { CONNECTING: 0, OPEN: 1, CLOSED: 2 });
  window.EventSource = Stand;

  Object.assign(window, {
    __fontiStreams: streams,
    __fontiPush: (type: string, data: string) =>
      streams.filter((s) => s.readyState === 1).forEach((s) => fire(s, new MessageEvent(type, { data }))),
    __fontiDisconnect: () =>
      streams.filter((s) => s.readyState !== 2).forEach((s) => {
        s.readyState = 2;
        fire(s, new Event('error'));
      }),
  });
}

/**
 * Every test gets the built app and the fake API, whether or not it asks for them.
 *
 * Each worker opens and closes one page before its first test. A browser's first page can take
 * seconds on a busy CI runner, and that belongs to starting the worker, not to whichever test
 * happens to run first in it.
 */
export const test = base.extend<{ api: FakeApi }, { warm: void }>({
  warm: [
    async ({ browser }, use) => {
      const page = await browser.newPage();
      await page.close();
      await use();
    },
    { scope: 'worker', auto: true },
  ],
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
