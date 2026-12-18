// Acceptance Test
// Traces to: L2-058, L2-051
// Description: from 768 px navigation is a side rail with the wordmark, the six sections, the
// appearance switch and the address Fonti listens on, and from 1200 px the rail widens and the content
// keeps its maximum width; below 768 px a header shows the wordmark and the
// connection flag, and a bottom bar holds Dashboard, Sources, Jobs, Campaigns and More.

import { expect, test } from '../fixtures/api';
import { ShellPage } from '../pages/shell.page';

test.describe('from 768 px', () => {
  test.use({ viewport: { width: 1024, height: 768 } });

  test('navigation is a side rail and the bottom bar is hidden', async ({ page }) => {
    const shell = new ShellPage(page);

    await shell.open('/jobs');

    await expect(shell.rail).toBeVisible();
    await expect(shell.bottomBar).toBeHidden();
    await expect(shell.header).toBeHidden();
    for (const section of ['Dashboard', 'Sources', 'Jobs', 'Campaigns', 'Tags', 'Profiles', 'Settings']) {
      await expect(shell.link(section)).toBeVisible();
    }
    await expect(shell.link('Jobs')).toHaveAttribute('aria-current', 'page');
    await expect(shell.rail.getByRole('radiogroup', { name: 'Appearance' })).toBeVisible();
    await expect(shell.rail).toContainText('127.0.0.1:4590');
    await expect(shell.rail).toContainText('Fonti 0.1.0');
  });

  test('a link in the rail opens its page without loading the application again', async ({ page }) => {
    const shell = new ShellPage(page);
    await shell.open('/');
    await page.evaluate(() => ((window as unknown as { loadedOnce: boolean }).loadedOnce = true));

    await shell.link('Campaigns').click();

    await expect(shell.heading).toHaveText('Campaigns');
    await expect(page).toHaveURL('/campaigns');
    expect(await page.evaluate(() => (window as unknown as { loadedOnce?: boolean }).loadedOnce)).toBe(true);
  });
});

test('from 1200 px the rail widens and the content keeps its maximum width', async ({ page }) => {
  const shell = new ShellPage(page);
  const widths = async (width: number) => {
    await page.setViewportSize({ width, height: 900 });
    await shell.open('/');
    await expect(shell.heading).toHaveText('Dashboard');
    return {
      rail: (await shell.rail.boundingBox())!.width,
      content: (await page.getByRole('main').boundingBox())!.width,
    };
  };

  const md = await widths(1024);
  const xl = await widths(1280);
  const wide = await widths(1920);

  expect(xl.rail).toBeGreaterThan(md.rail);
  expect(wide.content).toBe(1280);
});

test.describe('below 768 px', () => {
  test.use({ viewport: { width: 375, height: 740 } });

  test('a header and a bottom bar replace the rail', async ({ page }) => {
    const shell = new ShellPage(page);

    await shell.open('/sources');

    await expect(shell.rail).toBeHidden();
    await expect(shell.header.getByRole('img', { name: 'Fonti' })).toBeVisible();
    await expect(shell.header).toContainText('127.0.0.1:4590');
    for (const section of ['Dashboard', 'Sources', 'Jobs', 'Campaigns']) {
      await expect(shell.bottomBar.getByRole('link', { name: section })).toBeVisible();
    }
    await expect(shell.more).toBeVisible();
  });

  test('More holds Tags, Profiles, Settings and the appearance switch, and closes after a choice', async ({ page }) => {
    const shell = new ShellPage(page);
    await shell.open('/');

    await shell.more.click();
    await expect(shell.bottomBar.getByRole('radiogroup', { name: 'Appearance' })).toBeVisible();
    await expect(shell.bottomBar.getByRole('link', { name: 'Tags' })).toBeVisible();
    await shell.bottomBar.getByRole('link', { name: 'Profiles' }).click();

    await expect(shell.heading).toHaveText('Profiles');
    await expect(shell.bottomBar.getByRole('link', { name: 'Settings' })).toBeHidden();
  });

  test('the page does not scroll sideways at 320 px', async ({ page }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    const shell = new ShellPage(page);

    await shell.open('/campaigns');

    await expect(shell.heading).toHaveText('Campaigns');
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(320);
  });
});

test('the appearance chosen is kept on the next visit', async ({ page }) => {
  const shell = new ShellPage(page);
  await shell.open('/');

  await shell.rail.getByRole('radio', { name: 'Dark' }).check();
  await shell.open('/settings');

  await expect(shell.rail.getByRole('radio', { name: 'Dark' })).toBeChecked();
});
