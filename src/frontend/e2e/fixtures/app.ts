import { existsSync, readFileSync } from 'node:fs';
import { extname, join, normalize } from 'node:path';
import type { BrowserContext } from '@playwright/test';

/** Nothing listens here. Every request to it is answered from the build output. */
export const APP_ORIGIN = 'http://fonti.localhost';

const DIST = join(__dirname, '../../dist/fonti/browser');

const CONTENT_TYPES: Record<string, string> = {
  '.css': 'text/css',
  '.html': 'text/html',
  '.ico': 'image/x-icon',
  '.js': 'text/javascript',
  '.json': 'application/json',
  '.png': 'image/png',
  '.svg': 'image/svg+xml',
  '.webmanifest': 'application/manifest+json',
  '.woff2': 'font/woff2',
};

/**
 * The Content Security Policy fonti serve sends with every page (SecurityHeaders.Policy in Fonti.Api),
 * so that a test fails as the real page would if the app needed inline script or style (L2-052).
 */
export function policy(nonce: string): string {
  return (
    `default-src 'self'; script-src 'self'; style-src 'self' 'nonce-${nonce}'; connect-src 'self'; img-src 'self' data:; font-src 'self'; ` +
    "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'"
  );
}

let pages = 0;

const files = new Map<string, Buffer | null>();

function read(path: string): Buffer | null {
  let body = files.get(path);
  if (body === undefined) {
    const file = normalize(join(DIST, path));
    body = file.startsWith(DIST) && existsSync(file) ? readFileSync(file) : null;
    files.set(path, body);
  }
  return body;
}

/**
 * Serves the built app to the browser without a web server, so tests need no port and cannot reach
 * a backend. Anything else the page asks for is blocked and reported through `blocked`.
 */
export async function serveApp(context: BrowserContext, blocked: string[]): Promise<void> {
  await context.route('**/*', async (route) => {
    const request = route.request();
    const url = new URL(request.url());
    if (url.origin !== APP_ORIGIN || request.method() !== 'GET') {
      blocked.push(`${request.method()} ${request.url()}`);
      await route.abort();
      return;
    }

    // As fonti serve does: a path without an extension is a client-side route.
    const path = extname(url.pathname) ? decodeURIComponent(url.pathname) : '/index.html';
    const body = read(path);
    if (body === null) {
      blocked.push(`GET ${url.pathname} (not in the build)`);
      await route.fulfill({ status: 404 });
      return;
    }
    if (path === '/index.html') {
      // As fonti serve does: each page gets its own nonce for Angular's style elements.
      const nonce = `e2e${++pages}`;
      await route.fulfill({
        body: body.toString('utf8').replaceAll('FONTI_CSP_NONCE', nonce),
        contentType: CONTENT_TYPES['.html'],
        headers: { 'Content-Security-Policy': policy(nonce) },
      });
      return;
    }
    await route.fulfill({ body, contentType: CONTENT_TYPES[extname(path)] });
  });
}
