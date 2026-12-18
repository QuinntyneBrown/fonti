import { expect, type Page } from '@playwright/test';
import type { FakeApi } from './api';
import { list as campaignList, details as campaignDetails, COMPLETE, RUNNING as CAMPAIGN_RUNNING, STOPPED } from './campaigns';
import { BUSY } from './dashboard';
import { FAILED, jobs, RUNNING as JOB_RUNNING, runDetails, SUCCEEDED } from './jobs';
import { BROKEN, BROKEN_LINE, GTA_LINE, profile, profiles, settings } from './profiles';
import { details as sourceDetails, LIBRARY, PEEL, SOURCES } from './sources';
import { fillTagged, tagId } from './tagged';
import { TAGS } from './tags';
import { BRAMPTON_DETAILS, DUPLICATES, QUEUE } from './troubleshoot';

/** A screen of the web interface, with the answers that fill it and the heading that shows it is ready. */
export interface Screen {
  name: string;
  path: string;
  ready: string;
  fill(api: FakeApi): void;
}

/** Opens the screen and waits until its heading shows. */
export async function openScreen(page: Page, screen: Screen): Promise<void> {
  await page.goto(screen.path);
  await expect(page.getByRole('heading', { name: screen.ready }).first()).toBeVisible();
}

/** Every screen, each filled as an owner with a busy catalog sees it. */
export const SCREENS: Screen[] = [
  { name: 'dashboard', path: '/', ready: 'Dashboard', fill: (api) => api.json('GET', '/api/dashboard', BUSY) },
  { name: 'sources', path: '/sources', ready: 'Sources', fill: (api) => api.json('GET', '/api/sources', SOURCES) },
  {
    name: 'source drawer',
    path: '/sources/src_0001',
    ready: 'Mississauga Library · events',
    fill: (api) => {
      api.json('GET', '/api/sources', SOURCES);
      api.json('GET', '/api/sources/src_0001', sourceDetails(LIBRARY));
    },
  },
  {
    name: 'troubleshoot',
    path: '/sources/troubleshoot',
    ready: 'Brampton Library · baby time',
    fill: (api) => {
      api.json('GET', '/api/sources/troubleshoot', QUEUE);
      api.json('GET', '/api/sources/src_0021', BRAMPTON_DETAILS);
    },
  },
  {
    name: 'compare',
    path: '/sources/compare?ids=src_0001,src_0004',
    ready: 'Compare sources',
    fill: (api) => {
      api.json('GET', '/api/sources/src_0001', sourceDetails(LIBRARY));
      api.json('GET', '/api/sources/src_0004', sourceDetails({ ...PEEL, visibility: 'private' }));
    },
  },
  {
    name: 'possible duplicates',
    path: '/sources/compare?tab=duplicates',
    ready: 'torontopubliclibrary.example',
    fill: (api) => api.json('GET', '/api/sources/duplicates', DUPLICATES),
  },
  { name: 'jobs', path: '/jobs', ready: 'Jobs', fill: (api) => api.json('GET', '/api/jobs', jobs([JOB_RUNNING, SUCCEEDED, FAILED])) },
  { name: 'run', path: '/jobs/run_4818', ready: 'Run run_4818', fill: (api) => api.json('GET', '/api/runs/run_4818', runDetails(FAILED)) },
  {
    name: 'campaigns',
    path: '/campaigns',
    ready: 'Campaigns',
    fill: (api) => api.json('GET', '/api/campaigns', campaignList([CAMPAIGN_RUNNING, STOPPED, COMPLETE])),
  },
  {
    name: 'campaign',
    path: '/campaigns/cmp_0003',
    ready: 'Pregnancy and the early years in the GTA',
    fill: (api) => api.json('GET', '/api/campaigns/cmp_0003', campaignDetails(CAMPAIGN_RUNNING)),
  },
  { name: 'find by tag', path: `/tags?has=${tagId('Prenatal')},${tagId('Toronto')}&not=${tagId('Online')}&match=any`, ready: 'Tagged with', fill: (api) => fillTagged(api) },
  {
    name: 'find by tag, a query that cannot be read',
    path: `/tags?has=${tagId('Prenatal')}&query=${encodeURIComponent('tags has all ("Prenatal", "Toronot") and not')}`,
    ready: 'Query',
    fill: (api) => fillTagged(api),
  },
  { name: 'manage tags', path: '/tags?tab=manage', ready: 'Tags', fill: (api) => api.json('GET', '/api/tags', TAGS) },
  { name: 'profiles', path: '/profiles', ready: 'Profiles', fill: (api) => api.json('GET', '/api/profiles', profiles(BROKEN_LINE, GTA_LINE)) },
  {
    name: 'profile',
    path: '/profiles/gta-pregnancy-early-years',
    ready: 'Pregnancy and the early years in the GTA',
    fill: (api) => api.json('GET', '/api/profiles/gta-pregnancy-early-years', profile()),
  },
  { name: 'broken profile', path: '/profiles/broken', ready: 'broken', fill: (api) => api.json('GET', '/api/profiles/broken', BROKEN) },
  { name: 'settings', path: '/settings', ready: 'Settings', fill: (api) => api.json('GET', '/api/settings', settings({ contact: null })) },
  { name: 'sign-in', path: '/sign-in', ready: 'Open Fonti from your terminal', fill: () => undefined },
  { name: 'page not found', path: '/no-such-page', ready: 'Page not found', fill: () => undefined },
];
