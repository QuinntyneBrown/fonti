// Acceptance Test
// Traces to: L2-056, L2-044, L2-045, L2-046
// Description: the Campaigns screen lists campaigns with their progress and starts one for a profile
// and 1 to 720 hours; a campaign's page shows its progress, coverage by category and municipality,
// the step it is on and the day's budget, and stops and resumes it.

import { expect, test } from '../fixtures/api';
import { COMPLETE, GTA, RUNNING, STOPPED, campaign, details, list } from '../fixtures/campaigns';
import { CampaignsPage } from '../pages/campaigns.page';

test('the Campaigns screen lists the running campaign and the earlier ones with their progress', async ({ page, api }) => {
  api.json('GET', '/api/campaigns', list([RUNNING, STOPPED, COMPLETE]));
  const screen = new CampaignsPage(page);

  await screen.open();

  await expect(screen.heading).toHaveText('Campaigns');
  await expect(screen.subtitle).toHaveText('1 running · 3 in all');
  const running = page.getByRole('region', { name: 'Running' });
  await expect(running.getByRole('link', { name: 'Pregnancy and the early years in the GTA' })).toHaveAttribute('href', '/campaigns/cmp_0003');
  await expect(running).toContainText('412 of 1,184');
  await expect(running).toContainText('Now: Prenatal classes and workshops · Brampton');
  await expect(running).toContainText('22 h left');
  const earlier = page.getByRole('region', { name: 'Earlier' });
  await expect(earlier.getByRole('link', { name: 'Pregnancy and the early years in the GTA · campaign 2' })).toBeVisible();
  await expect(earlier).toContainText('stopped by you after 31 h');
  await expect(earlier).toContainText('Plan complete');
  await expect(earlier).toContainText('finished in 66 h of 72');
});

test('the start dialog follows the profile: its first municipalities and whether sources are approved', async ({ page, api }) => {
  api.json('GET', '/api/campaigns', list([], [{ ...GTA, autoApprove: false, firstMunicipalities: ['Toronto', 'Mississauga'] }]));
  const screen = new CampaignsPage(page);
  await screen.open();
  await page.getByRole('button', { name: 'Start a campaign' }).first().click();
  const dialog = screen.dialog('Start a campaign');
  await expect(dialog).toContainText('Toronto and Mississauga first. Every source it finds waits for you to approve it.');
  await expect(dialog).not.toContainText('pass every rule');
});

test('starting a campaign asks for 1 to 720 hours, then opens it', async ({ page, api }) => {
  api.json('GET', '/api/campaigns', list([]));
  const screen = new CampaignsPage(page);
  await screen.open();
  await expect(page.getByRole('heading', { name: 'No campaigns yet' })).toBeVisible();

  await page.getByRole('button', { name: 'Start a campaign' }).first().click();
  const dialog = screen.dialog('Start a campaign');
  await expect(dialog.getByRole('combobox', { name: 'Profile' })).toHaveValue(GTA.id);
  const hours = dialog.getByRole('spinbutton', { name: 'Run for, in hours' });
  await expect(hours).toHaveValue('72');
  await expect(dialog).toContainText('Plan: 8 categories × 25 municipalities × 4–6 queries = 1,184 steps, Mississauga and Toronto first.');

  await hours.fill('800');
  await dialog.getByRole('button', { name: 'Start campaign' }).click();
  await expect(dialog.getByText('Choose from 1 hour to 30 days (720 hours).')).toBeVisible();
  await expect(hours).toHaveAttribute('aria-invalid', 'true');
  expect(api.sent('POST', '/api/campaigns')).toHaveLength(0);

  const started = campaign('cmp_0004', { stepsDone: 0, candidatesFound: 0, approvedByRule: 0, awaitingReview: 0, workingAdapters: 0, eventsWritten: 0, startedAt: new Date().toISOString() });
  api.json('POST', '/api/campaigns', details(started), 201);
  api.json('GET', '/api/campaigns/cmp_0004', details(started));
  await hours.fill('48');
  await dialog.getByRole('button', { name: 'Start campaign' }).click();

  await expect(page).toHaveURL(/\/campaigns\/cmp_0004$/);
  await expect(screen.heading).toHaveText('Pregnancy and the early years in the GTA');
  expect(api.sent('POST', '/api/campaigns')[0].body).toEqual({ profile: GTA.id, hours: 48 });
});

test('a profile with a running campaign is refused, and the dialog opens the running one', async ({ page, api }) => {
  api.json('GET', '/api/campaigns', list([RUNNING]));
  api.json('POST', '/api/campaigns', { title: 'A campaign for this profile is already running.', campaignId: 'cmp_0003' }, 409);
  const screen = new CampaignsPage(page);
  await screen.open();

  await page.getByRole('button', { name: 'Start a campaign' }).click();
  const dialog = screen.dialog('Start a campaign');
  await dialog.getByRole('button', { name: 'Start campaign' }).click();

  await expect(dialog.getByRole('alert')).toContainText('A campaign for this profile is already running. Stop it first, or let it finish.');
  await expect(dialog.getByRole('link', { name: 'Open the running campaign' })).toHaveAttribute('href', '/campaigns/cmp_0003');
});

test('a campaign shows its progress, coverage by category and municipality, the step it is on and the day’s budget', async ({ page, api }) => {
  api.json('GET', '/api/campaigns/cmp_0003', details(RUNNING));
  const screen = new CampaignsPage(page);

  await screen.open('/campaigns/cmp_0003');

  await expect(screen.subtitle).toContainText('Campaign 3 · started ');
  await expect(screen.subtitle).toContainText('22 h left');
  await expect(screen.stat('Plan steps')).toHaveText('412');
  await expect(page.getByText('of 1,184 · 34.8%')).toBeVisible();
  await expect(screen.stat('Candidates found')).toHaveText('233');
  await expect(page.getByText('96 approved by rule · 21 to review')).toBeVisible();
  await expect(screen.stat('Working adapters')).toHaveText('89');
  await expect(screen.stat('Events written')).toHaveText('9,412');
  await expect(screen.cell('Prenatal classes and workshops', 'Toronto')).toContainText('140 events');
  await expect(screen.cell('Prenatal classes and workshops', 'Brampton')).toContainText('Searching now');
  await expect(screen.cell('Prenatal classes and workshops', 'Caledon')).toContainText('Not yet');
  await expect(screen.cell('Baby shows and fairs', 'Mississauga')).toHaveAttribute('data-cov', 'low');
  await expect(page.getByText('Prenatal classes and workshops in Brampton · query 2 of 4: “prenatal classes Brampton”')).toBeVisible();
  await expect(page.getByRole('progressbar', { name: 'Requests used today' })).toHaveAttribute('aria-valuenow', '66');
  await expect(page.getByText('13,208 of 20,000')).toBeVisible();
  await expect(page.getByRole('link', { name: 'Review them' })).toHaveAttribute('href', '/sources?tab=review');
});

test('Stop asks first and stops at the next checkpoint; Resume carries on from there', async ({ page, api }) => {
  api.json('GET', '/api/campaigns/cmp_0003', details(RUNNING));
  const screen = new CampaignsPage(page);
  await screen.open('/campaigns/cmp_0003');

  await page.getByRole('button', { name: 'Stop' }).click();
  const dialog = screen.dialog('Stop this campaign?');
  await expect(dialog).toContainText('It stops at its next checkpoint, within 30 seconds, with step 412 saved. Resume carries on from there.');
  api.fail('POST', '/api/campaigns/cmp_0003/stop');
  await dialog.getByRole('button', { name: 'Stop campaign' }).click();
  await expect(dialog.getByRole('alert')).toContainText('Couldn’t stop it.');

  const stopping = details({ ...RUNNING, status: 'stopping' });
  api.json('POST', '/api/campaigns/cmp_0003/stop', stopping, 202);
  api.json('GET', '/api/campaigns/cmp_0003', stopping);
  await dialog.getByRole('button', { name: 'Try again' }).click();
  await expect(dialog).toBeHidden();
  await expect(page.getByText('Stopping at its next checkpoint…')).toBeVisible();

  const stopped = details({ ...RUNNING, status: 'stopped', endedAt: new Date().toISOString(), endsAt: null, now: null });
  api.json('GET', '/api/campaigns/cmp_0003', stopped);
  await api.push('campaign', {});
  await expect(page.getByText('Stopped at step 412.')).toBeVisible();

  api.json('POST', '/api/campaigns/cmp_0003/resume', details(RUNNING));
  api.json('GET', '/api/campaigns/cmp_0003', details(RUNNING));
  await page.getByRole('button', { name: 'Resume' }).click();
  await expect(screen.toast('Campaign 3 resumed at step 413. Nothing is repeated.')).toBeVisible();
  await expect(page.getByRole('button', { name: 'Stop' })).toBeVisible();
});

test('waiting for tomorrow’s budget shows on the campaign, and says so when it starts waiting', async ({ page, api }) => {
  api.json('GET', '/api/campaigns/cmp_0003', details(RUNNING));
  const screen = new CampaignsPage(page);
  await screen.open('/campaigns/cmp_0003');
  await expect(screen.stat('Plan steps')).toHaveText('412');

  const midnight = new Date();
  midnight.setHours(24, 0, 0, 0);
  api.json('GET', '/api/campaigns/cmp_0003', details({ ...RUNNING, status: 'waiting' }, { requestsToday: 20000, waitingUntil: midnight.toISOString() }));
  await api.push('campaign', {});

  await expect(page.getByText('Waiting for tomorrow’s budget', { exact: true })).toBeVisible();
  await expect(page.getByText('Today’s 20,000 requests are used. The campaign resumes at midnight.')).toBeVisible();
  await expect(screen.toast('Campaign 3 used today’s 20,000 requests. It waits until midnight.')).toBeVisible();
});

test('a campaign that stops by itself says why, and its toast resumes it', async ({ page, api }) => {
  api.json('GET', '/api/campaigns', list([RUNNING]));
  const screen = new CampaignsPage(page);
  await screen.open();
  await expect(page.getByRole('region', { name: 'Running' })).toBeVisible();

  const problem = 'Fonti has no key for the language model.';
  const stopped = { ...RUNNING, status: 'stopped' as const, problem, endsAt: null, endedAt: new Date().toISOString() };
  api.json('GET', '/api/campaigns', list([stopped]));
  await api.push('campaign', {});
  const toast = page.getByRole('status').filter({ hasText: 'Campaign 3 stopped: Fonti has no key for the language model. Its state is saved; resume when it’s fixed.' });
  await expect(toast).toBeVisible();
  await expect(page.getByRole('region', { name: 'Earlier' })).toContainText('stopped after 50 h');

  api.json('POST', '/api/campaigns/cmp_0003/resume', details(RUNNING));
  await toast.getByRole('button', { name: 'Resume' }).click();
  await expect(screen.toast('Campaign 3 resumed at step 413. Nothing is repeated.')).toBeVisible();
  expect(api.sent('POST', '/api/campaigns/cmp_0003/resume')).toHaveLength(1);

  api.json('GET', '/api/campaigns/cmp_0003', details(stopped));
  await screen.open('/campaigns/cmp_0003');
  await expect(page.getByRole('main').getByText(problem)).toBeVisible();
  await expect(page.getByText('Stopped at step 412.')).toBeVisible();
  await expect(screen.subtitle).not.toContainText('by you');
});

test('a finished campaign says why, and offers another', async ({ page, api }) => {
  api.json('GET', '/api/campaigns/cmp_0001', details(COMPLETE));
  api.json('GET', '/api/campaigns', list([COMPLETE]));
  const screen = new CampaignsPage(page);

  await screen.open('/campaigns/cmp_0001');

  await expect(page.getByText('Plan complete.', { exact: true })).toBeVisible();
  await expect(screen.subtitle).toContainText('plan finished after 66 h of 72');
  await expect(screen.cell('Prenatal classes and workshops', 'Brampton')).toContainText('0 events');
  await page.getByRole('button', { name: 'Start another' }).click();
  await expect(screen.dialog('Start a campaign')).toBeVisible();
});

test('the screens say when they could not load, and when a campaign does not exist', async ({ page, api }) => {
  api.fail('GET', '/api/campaigns');
  const screen = new CampaignsPage(page);
  await screen.open();
  await expect(page.getByRole('heading', { name: 'Couldn’t load the campaigns.' })).toBeVisible();
  api.json('GET', '/api/campaigns', list([RUNNING]));
  await page.getByRole('button', { name: 'Try again' }).click();
  await expect(page.getByRole('region', { name: 'Running' })).toBeVisible();

  api.json('GET', '/api/campaigns/cmp_9999', { title: 'No campaign with that ID.' }, 404);
  await screen.open('/campaigns/cmp_9999');
  await expect(page.getByRole('heading', { name: 'No campaign with that ID' })).toBeVisible();
});

test('a campaign whose time is up is announced politely (L2-059)', async ({ page, api }) => {
  api.json('GET', '/api/campaigns', list([RUNNING]));
  const screen = new CampaignsPage(page);
  await screen.open();
  await expect(page.getByRole('region', { name: 'Running' })).toBeVisible();

  api.json('GET', '/api/campaigns', list([{ ...RUNNING, status: 'finished', ended: 'Time is up', endsAt: null, endedAt: new Date().toISOString() }]));
  await api.push('campaign', {});

  await expect(page.getByRole('status').filter({ hasText: 'Campaign 3 ended: Time is up.' })).toHaveAttribute('aria-live', 'polite');
});
