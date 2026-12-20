// Acceptance Test
// Traces to: L2-061, L2-024, L2-046
// Description: the Settings screen shows the contact, request limits, language model and data
// folder; with no contact it warns before any request; it saves, says when, and names each value
// the rules refuse.

import { expect, test } from '../fixtures/api';
import { settings } from '../fixtures/profiles';

test('settings show the contact, limits, language model and where Fonti keeps its data', async ({ page, api }) => {
  api.json('GET', '/api/settings', settings());

  await page.goto('/settings');

  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Settings');
  await expect(page.getByText('Saved in ~/.fonti/config.json on this computer')).toBeVisible();
  await expect(page.getByRole('textbox', { name: 'Contact (required)' })).toHaveValue('https://example.org/fonti');
  await expect(page.getByText('Every request says Fonti/0.1 (+https://example.org/fonti).')).toBeVisible();
  await expect(page.getByRole('spinbutton', { name: 'Time between requests to one site, in seconds' })).toHaveValue('1');
  await expect(page.getByRole('spinbutton', { name: 'Requests a day for each campaign' })).toHaveValue('20000');
  await expect(page.getByRole('combobox', { name: 'Model' })).toHaveValue('claude-sonnet-5-5');
  await expect(page.getByRole('textbox', { name: 'API key' })).toHaveCount(0);
  await expect(page.getByText('Fonti needs no API key.')).toBeVisible();
  await expect(page.getByRole('spinbutton', { name: 'Tokens a day' })).toHaveValue('2000000');
  await expect(page.getByText('127.0.0.1:4590 · this computer only')).toBeVisible();
  await expect(page.getByRole('alert')).toHaveCount(0);
});

test('with no contact, settings warn that Fonti makes no request until one is added', async ({ page, api }) => {
  api.json('GET', '/api/settings', settings({ contact: null }));

  await page.goto('/settings');

  await expect(page.getByText('Add a contact before Fonti makes any request')).toBeVisible();
  await expect(page.getByRole('textbox', { name: 'Contact (required)' })).toHaveValue('');
  await expect(page.getByText('Every request says Fonti/0.1 (+your contact).')).toBeVisible();
});

test('values the rules refuse are listed and shown at their fields, and nothing is saved', async ({ page, api }) => {
  api.json('GET', '/api/settings', settings());
  api.json(
    'POST',
    '/api/settings',
    {
      title: '2 things to fix',
      errors: {
        contact: 'Enter an email address or a web address, like you@example.com or https://example.com.',
        delay: 'Enter at least 1 second.',
      },
    },
    400,
  );
  await page.goto('/settings');

  await page.getByRole('textbox', { name: 'Contact (required)' }).fill('quinn');
  const delay = page.getByRole('spinbutton', { name: 'Time between requests to one site, in seconds' });
  await delay.fill('0.5');
  await page.getByRole('button', { name: 'Save settings' }).click();

  const summary = page.getByRole('alert').filter({ hasText: '2 things to fix' });
  await expect(summary).toBeFocused();
  await expect(summary.getByRole('link', { name: 'Time between requests to one site' })).toHaveAttribute('href', '#settings-delay');
  await expect(page.getByText('Enter at least 1 second.')).toBeVisible();
  await expect(delay).toHaveAttribute('aria-invalid', 'true');
  await expect(page.getByRole('textbox', { name: 'Contact (required)' })).toHaveAttribute('aria-invalid', 'true');
  expect(api.sent('POST', '/api/settings')[0].body).toMatchObject({ contact: 'quinn', delaySeconds: '0.5' });
});

test('saving shows Saving…, then when it was saved', async ({ page, api }) => {
  api.json('GET', '/api/settings', settings({ contact: null }));
  await page.goto('/settings');
  await page.getByRole('textbox', { name: 'Contact (required)' }).fill('you@example.com');
  await page.getByRole('combobox', { name: 'Model' }).selectOption('claude-opus-5-5');

  const release = api.hold('POST', '/api/settings', settings({ contact: 'you@example.com', model: 'claude-opus-5-5' }));
  await page.getByRole('button', { name: 'Save settings' }).click();
  await expect(page.getByRole('button', { name: 'Saving…' })).toBeDisabled();
  release();

  const saved = page.getByRole('status').filter({ hasText: 'New requests use these settings.' });
  await expect(saved).toHaveText(/Saved at \d{1,2}:\d{2} [ap]\.m\. New requests use these settings\./);
  await expect(page.getByText('Add a contact before Fonti makes any request')).toHaveCount(0);
  expect(api.sent('POST', '/api/settings')[0].body).toEqual({
    contact: 'you@example.com',
    delaySeconds: '1',
    maxRequestsPerDay: '20000',
    model: 'claude-opus-5-5',
    maxTokensPerDay: '2000000',
  });
});

test('settings that cannot be read say why and offer to try again', async ({ page, api }) => {
  api.json('GET', '/api/settings', { title: 'The settings in /home/owner/.fonti/config.json could not be read. Correct the file and try again.' }, 500);

  await page.goto('/settings');

  await expect(page.getByRole('heading', { name: 'Couldn’t read the settings.' })).toBeVisible();
  await expect(page.getByText('could not be read. Correct the file and try again.')).toBeVisible();
  api.json('GET', '/api/settings', settings());
  await page.getByRole('button', { name: 'Try again' }).click();
  await expect(page.getByRole('textbox', { name: 'Contact (required)' })).toHaveValue('https://example.org/fonti');
});
