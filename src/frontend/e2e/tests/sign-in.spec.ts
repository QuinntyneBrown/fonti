// Acceptance Test
// Traces to: L2-052, L2-051
// Description: the one-time link from fonti serve signs this browser in and opens the dashboard; a
// used link, a missing one and a stopped Fonti each say what to do; a browser that is not signed in
// is sent to sign in.

import { SIGNED_IN, expect, test } from '../fixtures/api';
import { ShellPage } from '../pages/shell.page';
import { SignInPage } from '../pages/sign-in.page';

test('the link signs this browser in and opens the dashboard', async ({ page, api }) => {
  const signIn = new SignInPage(page);
  api.json('POST', '/api/session', null, 204);

  await signIn.open('one-time-token');

  await expect(new ShellPage(page).heading).toHaveText('Dashboard');
  await expect(page).toHaveURL('/');
  expect(api.sent('POST', '/api/session').map((r) => r.body)).toEqual([{ token: 'one-time-token' }]);
});

test('while it signs in, it says so', async ({ page, api }) => {
  const signIn = new SignInPage(page);
  const release = api.hold('POST', '/api/session', null, 204);

  await signIn.open('one-time-token');

  await expect(signIn.heading).toHaveText('Signing you in…');
  await expect(page.getByRole('status')).toContainText('Signing in');
  release();
  await expect(new ShellPage(page).heading).toHaveText('Dashboard');
});

test('a used link says to run fonti serve again', async ({ page, api }) => {
  const signIn = new SignInPage(page);
  api.json('POST', '/api/session', { title: 'This link was already used', status: 410 }, 410);

  await signIn.open('used-token');

  await expect(signIn.heading).toHaveText('This link was already used');
  await expect(page.getByText('stop Fonti with Ctrl+C and run fonti serve to get a new link')).toBeVisible();
  await expect(signIn.goToFonti).toHaveAttribute('href', '/');
});

test('without a link it shows what fonti serve prints', async ({ page }) => {
  const signIn = new SignInPage(page);

  await signIn.open();

  await expect(signIn.heading).toHaveText('Open Fonti from your terminal');
  await expect(signIn.printedLink).toContainText('Open this link to sign in: http://fonti.localhost/sign-in?token=…');
  await expect(page).toHaveTitle('Sign in · Fonti');
});

test('when Fonti does not answer, it can try again', async ({ page, api }) => {
  const signIn = new SignInPage(page);
  api.fail('POST', '/api/session');
  await signIn.open('one-time-token');
  await expect(signIn.heading).toHaveText('Couldn’t sign you in');

  api.json('POST', '/api/session', null, 204);
  await signIn.tryAgain.click();

  await expect(new ShellPage(page).heading).toHaveText('Dashboard');
});

test('a browser that is not signed in is sent to sign in', async ({ page, api }) => {
  api.json('GET', '/api/session', { title: 'Open the link that fonti serve printed to sign in.', status: 401 }, 401);

  await page.goto('/sources');

  await expect(new SignInPage(page).heading).toHaveText('Open Fonti from your terminal');
  await expect(page).toHaveURL('/sign-in');
});

test('the sign-in page asks nothing of the API until it has a link', async ({ page, api }) => {
  await new SignInPage(page).open();

  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  expect(api.sent('GET', '/api/session')).toEqual([]);
  expect(SIGNED_IN.address).toBe('127.0.0.1:4590');
});
