// Acceptance Test
// Traces to: L2-059, L2-058
// Description: every screen passes an automated WCAG 2.2 AA check in the light and the dark theme,
// follows the system's colour scheme and reduced motion setting, can be used by keyboard alone with
// a visible focus indicator, and does not scroll sideways at any width from 320 px.

import AxeBuilder from '@axe-core/playwright';
import { expect, test } from '../fixtures/api';
import { SCREENS, openScreen as open } from '../fixtures/screens';

const WCAG_22_AA = ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'];

for (const screen of SCREENS) {
  test(`the ${screen.name} screen has no accessibility violations in either theme and fits 320 px`, async ({ page, api }) => {
    screen.fill(api);
    await page.emulateMedia({ colorScheme: 'light', reducedMotion: 'reduce' });
    await open(page, screen);

    for (const colorScheme of ['light', 'dark'] as const) {
      await page.emulateMedia({ colorScheme, reducedMotion: 'reduce' });
      await expect.poll(() => page.evaluate(() => getComputedStyle(document.documentElement).colorScheme)).toContain(colorScheme);
      const { violations } = await new AxeBuilder({ page }).withTags(WCAG_22_AA).analyze();
      expect(violations.map((v) => `${colorScheme} ${v.id}: ${v.help} (${v.nodes.map((n) => n.target.join(' ')).join(', ')})`)).toEqual([]);
    }

    await page.setViewportSize({ width: 320, height: 640 });
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(320);
  });
}

test('with reduced motion nothing on the page animates', async ({ page, api }) => {
  SCREENS[0].fill(api);
  await page.emulateMedia({ reducedMotion: 'reduce' });

  await open(page, SCREENS[0]);

  const moving = await page.evaluate(() =>
    [...document.querySelectorAll('*')]
      .map((element) => getComputedStyle(element))
      .filter((style) => parseFloat(style.animationDuration) > 0.01 || parseFloat(style.transitionDuration) > 0.01).length,
  );
  expect(moving).toBe(0);
});

test('the keyboard reaches every action on the sources screen in order, each with a visible focus indicator', async ({ page, api }) => {
  SCREENS[1].fill(api);
  await open(page, SCREENS[1]);
  const reached: string[] = [];

  // Every control on the way is checked, up to the pages' Next, which comes last.
  for (let i = 0; i < 150 && !reached.some((name) => name.startsWith('Next')); i++) {
    await page.keyboard.press('Tab');
    const focused = await page.evaluate(() => {
      const element = document.activeElement as HTMLElement | null;
      if (!element || element === document.body) {
        return null;
      }
      const style = getComputedStyle(element);
      const ring = (style.outlineStyle !== 'none' && parseFloat(style.outlineWidth) > 0) || style.boxShadow !== 'none';
      return { name: (element.getAttribute('aria-label') ?? element.textContent ?? '').trim().slice(0, 40), ring };
    });
    if (focused) {
      expect(focused.ring, `${focused.name} has no visible focus indicator`).toBe(true);
      reached.push(focused.name);
    }
  }

  expect(reached[0]).toBe('Skip to content');
  for (const action of ['Dashboard', 'Settings', 'Start a campaign', 'Search sources', 'Mississauga Library · events', 'Next']) {
    expect(reached.some((name) => name.includes(action)), `${action} is never reached`).toBe(true);
  }
});
