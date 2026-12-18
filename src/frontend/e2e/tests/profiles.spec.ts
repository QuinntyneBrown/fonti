// Acceptance Test
// Traces to: L2-038, L2-048
// Description: the Profiles screen lists each profile with its scope, sources and last campaign;
// a profile's page shows its scope, categories, area, seed queries and campaign defaults, or the
// problems that stop it with their JSON paths, and turns automatic approval on or off.

import { expect, test } from '../fixtures/api';
import { BROKEN, BROKEN_LINE, GTA_LINE, profile, profiles } from '../fixtures/profiles';

test('the Profiles screen lists each profile with its sources, approval and last campaign', async ({ page, api }) => {
  api.json('GET', '/api/profiles', profiles(BROKEN_LINE, GTA_LINE));

  await page.goto('/profiles');

  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Profiles');
  await expect(page.getByText('2 profiles · read from ~/.fonti/profiles')).toBeVisible();
  const gta = page.getByRole('article').filter({ hasText: 'Pregnancy and the early years in the GTA' });
  await expect(gta.getByRole('link', { name: 'Pregnancy and the early years in the GTA' })).toHaveAttribute('href', '/profiles/gta-pregnancy-early-years');
  await expect(gta).toContainText('Campaign running');
  await expect(gta).toContainText('148 · 89 approved');
  await expect(gta).toContainText('25 municipalities');
  await expect(gta).toContainText('Running · 22 h left');
  const broken = page.getByRole('article').filter({ hasText: 'broken' });
  await expect(broken).toContainText('2 problems');
  await expect(broken.getByRole('link', { name: 'broken' })).toHaveAttribute('href', '/profiles/broken');
});

test('a profile shows its scope, categories, area, seed queries and campaign defaults', async ({ page, api }) => {
  api.json('GET', '/api/profiles/gta-pregnancy-early-years', profile());

  await page.goto('/profiles/gta-pregnancy-early-years');

  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Pregnancy and the early years in the GTA');
  await expect(page.getByText('gta-pregnancy-early-years · profiles/gta-pregnancy-early-years.json')).toBeVisible();
  await expect(page.getByText('America/Toronto')).toBeVisible();
  await expect(page.getByRole('listitem').filter({ hasText: 'Prenatal classes and workshops' })).toContainText('infant care and feeding');
  await expect(page.getByText('4 municipalities, searched in this order.')).toBeVisible();
  await expect(page.getByRole('listitem').filter({ hasText: 'breastfeeding clinic {municipality}' })).toBeVisible();
  await expect(page.getByText('2,000,000 tokens')).toBeVisible();
  await expect(page.getByText('Once a day')).toBeVisible();
  await expect(page.getByRole('switch', { name: 'Approve sources that pass every rule' })).toBeChecked();
});

test('a broken profile shows its problems with their JSON paths', async ({ page, api }) => {
  api.json('GET', '/api/profiles/broken', BROKEN);

  await page.goto('/profiles/broken');

  const alert = page.getByRole('alert');
  await expect(alert).toContainText('This profile has 2 problems, so nothing can run for it');
  await expect(alert.locator('code').first()).toHaveText('$.categories[3].name');
  await expect(alert).toContainText('is missing. Every category needs a name.');
  await expect(alert.locator('code').nth(1)).toHaveText('$.campaign.maxRequestsPerDay');
  await expect(page.getByRole('switch')).toHaveCount(0);
});

test('turning automatic approval off saves it and says new candidates wait for review', async ({ page, api }) => {
  api.json('GET', '/api/profiles/gta-pregnancy-early-years', profile());
  await page.goto('/profiles/gta-pregnancy-early-years');
  const toggle = page.getByRole('switch', { name: 'Approve sources that pass every rule' });
  await expect(toggle).toBeChecked();

  const release = api.hold('POST', '/api/profiles/gta-pregnancy-early-years/auto-approve', profile({ autoApprove: false }));
  await toggle.click();
  await expect(page.getByText('Saving…')).toBeVisible();
  await expect(toggle).toBeDisabled();

  release();
  await expect(page.getByText('Saved. New candidates now wait for your review.')).toBeVisible();
  await expect(toggle).not.toBeChecked();
  expect(api.sent('POST', '/api/profiles/gta-pregnancy-early-years/auto-approve')[0].body).toEqual({ isOn: false });
});

test('a switch that couldn’t be saved goes back and says so', async ({ page, api }) => {
  api.json('GET', '/api/profiles/gta-pregnancy-early-years', profile());
  api.fail('POST', '/api/profiles/gta-pregnancy-early-years/auto-approve');
  await page.goto('/profiles/gta-pregnancy-early-years');
  const toggle = page.getByRole('switch', { name: 'Approve sources that pass every rule' });

  await toggle.click();

  await expect(page.getByRole('status').getByText('Couldn’t save it. Fonti didn’t answer.')).toBeVisible();
  await expect(toggle).toBeChecked();
});

test('the Profiles screens say when they are empty, could not load, or have no such profile', async ({ page, api }) => {
  api.json('GET', '/api/profiles', profiles());
  await page.goto('/profiles');
  await expect(page.getByRole('heading', { name: 'No profiles yet' })).toBeVisible();
  await expect(page.getByText('~/.fonti/profiles/<profile-id>.json')).toBeVisible();

  api.fail('GET', '/api/profiles');
  await page.goto('/profiles');
  await expect(page.getByRole('heading', { name: 'Couldn’t read the profiles.' })).toBeVisible();

  api.json('GET', '/api/profiles/nothing', { title: 'No profile with that ID.' }, 404);
  await page.goto('/profiles/nothing');
  await expect(page.getByRole('heading', { name: 'No profile with that ID' })).toBeVisible();
});
