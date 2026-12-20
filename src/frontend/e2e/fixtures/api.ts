import type { AgentJobPageDto, AgentStatusDto, CampaignListDto, DashboardDto, JobPageDto, ProfileListDto, SettingsDto, SourceOverviewDto, SourcePageDto, TaggedPageDto } from '@fonti/api';
import { test as base, expect, type Page, type Route, type WebSocketRoute } from '@playwright/test';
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

/** The Claude Code agent online, with Claude Code found and nothing to do. */
export const ONLINE_AGENT: AgentStatusDto = {
  online: true,
  lastSeen: '2026-12-17T15:52:00Z',
  claudeFound: true,
  claudePath: '/Users/owner/.local/bin/claude',
  claudeVersion: '2.1.353 (Claude Code)',
  currentJob: null,
  queued: 0,
  running: 0,
};

/** No agent job yet. */
export const NO_AGENT_JOBS: AgentJobPageDto = { total: 0, page: 1, pages: 1, rows: [] };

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
    this.json('GET', '/api/agent/status', ONLINE_AGENT);
    this.json('GET', '/api/agent/jobs', NO_AGENT_JOBS);
  }

  async install(): Promise<void> {
    await this.page.routeWebSocket('**/api/hub', (socket) => this.connect(socket));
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

  /** Tells the page through /api/hub, as Fonti does when a source, job or campaign changes; `stopping` as fonti serve does when it stops. */
  async push(type: string, data: unknown): Promise<void> {
    await expect.poll(() => this.hubs.filter((h) => h.open).length, { message: 'No page is connected to /api/hub' }).toBeGreaterThan(0);
    const message = type === 'stopping' ? { type: 1, target: 'stopping', arguments: [] } : type === 'job' && data && typeof data === 'object' && 'id' in data
      ? { type: 1, target: 'job', arguments: [data] }
      : { type: 1, target: 'changed', arguments: [type] };
    for (const hub of this.hubs.filter((h) => h.open)) hub.socket.send(JSON.stringify(message) + RS);
  }

  /** Drops /api/hub, as a stopped `fonti serve` does. */
  async disconnect(): Promise<void> {
    await expect.poll(() => this.hubs.filter((h) => h.open).length, { message: 'No page is connected to /api/hub' }).toBeGreaterThan(0);
    for (const hub of this.hubs.filter((h) => h.open)) {
      hub.open = false;
      await hub.socket.close({ code: 1006 });
    }
  }

  private readonly hubs: { socket: WebSocketRoute; open: boolean }[] = [];

  /** Answers SignalR's handshake and its pings, as the hub does, so no server is needed. */
  private connect(socket: WebSocketRoute): void {
    const hub = { socket, open: false };
    this.hubs.push(hub);
    socket.onMessage((text) => {
      for (const frame of String(text).split(RS).filter(Boolean)) {
        const message = JSON.parse(frame) as { protocol?: string; type?: number };
        if (message.protocol) {
          socket.send('{}' + RS);
          hub.open = true;
        } else if (message.type === 6) {
          socket.send(JSON.stringify({ type: 6 }) + RS);
        }
      }
    });
    socket.onClose(() => (hub.open = false));
  }
}

/** Ends each SignalR message. */
const RS = '\u001e';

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
