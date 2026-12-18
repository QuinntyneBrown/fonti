// Acceptance Test
// Traces to: slice 01 (issue #9) — the workspace builds and serves each feature library's lazy route.
// Description: every feature library is reachable through the application shell. Screen behaviour
// is specified by L2-051 to L2-059 and tested in the slices that build each screen.

import { expect, test } from '../fixtures/api';
import { ShellPage } from '../pages/shell.page';

const screens = [
  { path: '/', heading: 'Dashboard' },
  { path: '/sources', heading: 'Sources' },
  { path: '/jobs', heading: 'Jobs' },
  { path: '/campaigns', heading: 'Campaigns' },
  { path: '/tags', heading: 'Tags' },
  { path: '/profiles', heading: 'Profiles' },
  { path: '/settings', heading: 'Settings' },
];

for (const screen of screens) {
  test(`${screen.path} loads the ${screen.heading} library`, async ({ page }) => {
    const shell = new ShellPage(page);

    await shell.open(screen.path);

    await expect(shell.heading).toHaveText(screen.heading);
    await expect(page).toHaveTitle(`${screen.heading} · Fonti`);
  });
}
