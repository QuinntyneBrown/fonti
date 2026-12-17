// L2-051, L2-057, L2-058, L2-059
import { AppShell, AuthPage, AdminLogo, FontiLogo } from '../public-api';
import { render } from '../testing';
it('presents all six destinations in the rail, four and More on phones', async () => {
  const { root, update } = await render(AppShell, {
    active: 'profiles',
    reviewCount: 3,
    address: '127.0.0.1:4590',
    version: '1.2',
  });
  expect(root.querySelectorAll('.side-nav a')).toHaveLength(6);
  expect(root.querySelectorAll('.bottom-nav ul > li')).toHaveLength(5);
  expect(root.querySelector('summary')?.getAttribute('aria-current')).toBe('page');
  expect(root.querySelector('.adm-navmore a[aria-current=page]')?.textContent).toContain(
    'Profiles',
  );
  expect(root.querySelector('.side-nav .badge')?.textContent).toContain('3');
  expect(root.querySelector('.server-line .conn__address')?.textContent).toBe('127.0.0.1:4590');
  expect(root.querySelector('.app__top .conn')?.textContent).toMatch(/Live at\s+127\.0\.0\.1:4590/);
  expect(root.querySelector('a.skip-link')?.getAttribute('href')).toBe('#main');
  expect(root.querySelector('main#main')).toBeTruthy();
  await update({ live: false, active: 'jobs' });
  expect(root.querySelector('.app__top')?.textContent).toContain('Reconnecting');
  expect(root.querySelector('.app__top .conn__address')).toBeNull();
  expect(root.querySelector('.server-line code')?.textContent).toBe('127.0.0.1:4590');
  expect(root.querySelector('summary')?.hasAttribute('aria-current')).toBe(false);
});
it('keeps appearance choices in sync and lets the system resume control', async () => {
  const { root, fixture, instance } = await render(AppShell, { address: 'localhost' });
  root.querySelector<HTMLInputElement>('input[value=dark]')!.click();
  await fixture.whenStable();
  expect(instance.theme()).toBe('dark');
  expect(root.querySelectorAll('input[value=dark]:checked')).toHaveLength(2);
  expect(root.querySelector('.app')!.getAttribute('data-theme')).toBe('dark');
  root.querySelector<HTMLInputElement>('.adm-navmore input[value=system]')!.click();
  await fixture.whenStable();
  expect(root.querySelector('.app')!.hasAttribute('data-theme')).toBe(false);
});
it('labels local sign-in and the separate admin wordmark', async () => {
  const { root } = await render(AuthPage, { heading: 'Sign in', address: 'localhost' });
  expect(root.querySelector('.adm-entry h1')?.textContent).toContain('Sign in');
  expect(root.querySelector('.adm-logo .adm-flag')?.textContent).toContain('Local');
  expect(root.querySelector('.wordmark')?.getAttribute('aria-label')).toBe('Fonti');
  expect(root.querySelector('footer')?.textContent).toContain('localhost');
  const admin = await render(AdminLogo);
  expect(admin.root.querySelector('.adm-flag')?.textContent).toBe('Admin');
});
it('draws the mark and the wordmark in each lockup of the design', async () => {
  const { root, update } = await render(FontiLogo);
  expect(root.querySelector('.mark')?.getAttribute('viewBox')).toBe('0 0 32 32');
  expect(root.querySelectorAll('.mark__streams, .mark__record')).toHaveLength(2);
  expect(root.querySelector('.wordmark__text')?.textContent).toBe('font\u0131');
  expect(root.querySelector('.wordmark__text')?.getAttribute('aria-hidden')).toBe('true');
  await update({ layout: 'stacked', mono: true, flag: null });
  expect(root.querySelector('.wordmark')?.className).toContain('wordmark--stacked');
  expect(root.querySelector('.wordmark')?.className).toContain('wordmark--mono');
  expect(root.querySelector('.adm-flag')).toBeNull();
});
