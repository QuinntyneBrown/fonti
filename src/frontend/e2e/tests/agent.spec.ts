// Acceptance Test
// Traces to: L2-097, L2-091, L2-096
// Description: Settings shows the Claude Code agent: online with its version and path, offline with
// how to start it, or with Claude Code missing, and its recent jobs, which move from queued to
// running to succeeded or failed live as the hub says. The campaign and sources screens show a
// banner while it works, when a job fails and when it is offline.

import type { AgentJobDto, AgentStatusDto } from '@fonti/api';
import { NO_AGENT_JOBS, ONLINE_AGENT, expect, test } from '../fixtures/api';
import { RUNNING, details } from '../fixtures/campaigns';
import { AgentPage } from '../pages/agent.page';

const job = (id: string, extra: Partial<AgentJobDto> = {}): AgentJobDto => ({
  id,
  kind: 'search',
  status: 'queued',
  attempts: 0,
  queuedAt: '2026-12-17T15:52:00Z',
  startedAt: null,
  endedAt: null,
  summary: null,
  ...extra,
});
const page1 = (rows: AgentJobDto[]) => ({ total: rows.length, page: 1, pages: 1, rows });
const status = (extra: Partial<AgentStatusDto>): AgentStatusDto => ({ ...ONLINE_AGENT, ...extra });

test('settings show the agent online with Claude Code’s version and path, and need no API key', async ({
  page,
  api,
}) => {
  api.json('GET', '/api/agent/status', status({ currentJob: 'agent_0014', queued: 1, running: 1 }));
  const agent = new AgentPage(page);

  await agent.openSettings();

  await expect(agent.state).toHaveText('Online');
  await expect(agent.fact('Claude Code')).toHaveText(
    '2.1.353 (Claude Code) at /Users/owner/.local/bin/claude',
  );
  await expect(agent.fact('Running now')).toHaveText('agent_0014');
  await expect(agent.fact('Queued')).toHaveText('1');
  await expect(agent.fact('Running')).toHaveText('1');
  await expect(agent.section.getByRole('status')).toHaveCount(0);
  await expect(agent.section.getByText('No agent jobs yet')).toBeVisible();
});

test('settings say how to start an agent that is offline, and how to install a missing Claude Code', async ({
  page,
  api,
}) => {
  api.json(
    'GET',
    '/api/agent/status',
    status({ online: false, claudeFound: false, claudePath: null, claudeVersion: null }),
  );
  const agent = new AgentPage(page);
  await agent.openSettings();

  await expect(agent.state).toHaveText('Offline');
  await expect(
    agent.section.getByText(
      'The Claude Code agent is not running. Install it with node scripts/install.mjs.',
    ),
  ).toBeVisible();

  api.json(
    'GET',
    '/api/agent/status',
    status({ claudeFound: false, claudePath: null, claudeVersion: null }),
  );
  await page.reload();
  await expect(agent.state).toHaveText('Claude Code not found');
  await expect(
    agent.section.getByText('Install Claude Code and sign in once with claude.'),
  ).toBeVisible();
});

test('a job moves from queued to running to failed live, with its reason', async ({
  page,
  api,
}) => {
  api.json(
    'GET',
    '/api/agent/jobs',
    page1([
      job('agent_0012', {
        kind: 'ask',
        status: 'succeeded',
        startedAt: '2026-12-17T15:50:00Z',
        endedAt: '2026-12-17T15:50:18Z',
        summary: '{"events":true}',
      }),
    ]),
  );
  const agent = new AgentPage(page);
  await agent.openSettings();
  await expect(agent.job('agent_0012')).toContainText('Succeeded');
  await expect(agent.job('agent_0012')).toContainText('18 s');

  for (const [state, label] of [
    ['queued', 'Queued'],
    ['running', 'Running'],
  ] as const) {
    const now = job('agent_0013', {
      status: state,
      startedAt: state === 'running' ? '2026-12-17T15:52:01Z' : null,
    });
    api.json('GET', '/api/agent/jobs', page1([now]));
    await api.push('job', now);
    await expect(agent.job('agent_0013')).toContainText(label);
  }

  const failed = job('agent_0013', {
    status: 'failed',
    startedAt: '2026-12-17T15:52:01Z',
    endedAt: '2026-12-17T15:57:01Z',
    summary: 'Claude Code took longer than 300 seconds.',
  });
  api.json('GET', '/api/agent/jobs', page1([failed]));
  await api.push('job', failed);
  await expect(agent.job('agent_0013')).toContainText('Failed');
  await expect(agent.job('agent_0013')).toContainText('Claude Code took longer than 300 seconds.');
  await expect(agent.job('agent_0013')).toContainText('5 min');
});

test('the campaign screen shows a banner while Claude Code works, when a job fails and when the agent is offline', async ({
  page,
  api,
}) => {
  api.json('GET', '/api/campaigns/cmp_0003', details(RUNNING));
  api.json('GET', '/api/agent/status', status({ currentJob: 'agent_0014', queued: 1, running: 1 }));
  const agent = new AgentPage(page);

  await page.goto('/campaigns/cmp_0003');
  await expect(agent.banner).toContainText('Claude Code is working on 2 jobs');
  await expect(agent.banner).toContainText('Running agent_0014');
  await expect(agent.banner.getByRole('link', { name: 'See jobs' })).toHaveAttribute(
    'href',
    '/settings#agent',
  );

  api.json('GET', '/api/agent/status', status({}));
  await api.push(
    'job',
    job('agent_0014', { status: 'failed', summary: 'Claude Code took longer than 300 seconds.' }),
  );
  await expect(agent.banner.getByRole('alert')).toContainText('agent_0014 failed');
  await expect(agent.banner).toContainText('Claude Code took longer than 300 seconds.');
  await agent.banner.getByRole('button', { name: 'Dismiss' }).click();
  await expect(agent.banner).toBeEmpty();

  api.json('GET', '/api/agent/status', status({ online: false }));
  await api.push('job', job('agent_0015'));
  await expect(agent.banner).toContainText('The Claude Code agent is not running');
});

test('the sources screen shows the banner too, and nothing when the agent is idle', async ({
  page,
  api,
}) => {
  api.json('GET', '/api/agent/jobs', NO_AGENT_JOBS);
  const agent = new AgentPage(page);

  await page.goto('/sources');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Sources');
  await expect(agent.banner).toBeEmpty();

  api.json('GET', '/api/agent/status', status({ queued: 1 }));
  await api.push('job', job('agent_0016'));
  await expect(agent.banner).toContainText('Claude Code is working on 1 job');
});

// L2-098, L2-101
test('Tutti settings save the policy and show refusal without accepting a token', async ({
  page,
  api,
}) => {
  const settings = {
    agentQueue: 'tutti',
    tuttiAddress: 'https://tutti.local',
    tuttiFallback: 'here',
  };
  const saved = { ...status({}), ...settings, tuttiStatus: 'Refusing Fonti' };
  api.json('POST', '/api/agent/settings', saved);
  const agent = new AgentPage(page);
  await agent.openSettings();
  await agent.section.getByRole('radio', { name: 'Here', exact: true }).press('ArrowRight');
  await expect(agent.section.getByRole('radio', { name: 'Tutti', exact: true })).toBeChecked();
  await agent.section.getByRole('radio', { name: 'Run here instead' }).check();
  await agent.section.getByRole('button', { name: 'Save agent settings' }).click();
  await expect(agent.section).toContainText('Refusing Fonti');
  await expect(agent.section).toContainText('TUTTI_TOKEN');
  expect(api.sent('POST', '/api/agent/settings')[0].body).toEqual(settings);
  await expect(agent.section.locator('input[type=password]')).toHaveCount(0);
  for (const colorScheme of ['light', 'dark'] as const) {
    await page.emulateMedia({ colorScheme });
    await page.setViewportSize({ width: 320, height: 640 });
    await expect(agent.section.getByLabel('Tutti address')).toBeVisible();
    await expect
      .poll(() => page.evaluate(() => document.documentElement.scrollWidth))
      .toBeLessThanOrEqual(320);
  }
});

test('Tutti banners show execution location through fallback and completion', async ({
  page,
  api,
}) => {
  const agent = new AgentPage(page);
  await page.goto('/sources');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Sources');
  await api.push('job', { ...job('agent_0020'), destination: 'Tutti' });
  await expect(agent.banner).toContainText('Waiting for Tutti');
  await api.push('job', {
    ...job('agent_0020', { status: 'running' }),
    executor: 'Here',
    fellBack: true,
  });
  await expect(agent.banner).toContainText('Running agent_0020 · Here');
  await api.push('job', { ...job('agent_0021', { status: 'succeeded' }), executor: 'Tutti' });
  await expect(agent.banner).toContainText('agent_0021 succeeded · Tutti');
});
