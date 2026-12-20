import type { CampaignDetailsDto, CampaignLineDto, CampaignListDto, ProfileChoiceDto } from '@fonti/api';

const hoursAgo = (hours: number) => new Date(Date.now() - hours * 3_600_000).toISOString();
const hoursFromNow = (hours: number) => new Date(Date.now() + hours * 3_600_000).toISOString();

export const GTA: ProfileChoiceDto = {
  id: 'gta-pregnancy-early-years',
  name: 'Pregnancy and the early years in the GTA',
  durationHours: 72,
  maxRequestsPerDay: 20000,
  categories: 8,
  municipalities: 25,
  fewestQueries: 4,
  mostQueries: 6,
  steps: 1184,
  autoApprove: true,
  firstMunicipalities: ['Mississauga', 'Toronto'],
};

/** A campaign, running unless the test changes it. */
export function campaign(id: string, extra: Partial<CampaignLineDto> = {}): CampaignLineDto {
  return {
    id,
    number: Number(id.slice(4)),
    profileId: GTA.id,
    name: GTA.name,
    status: 'running',
    ended: null,
    problem: null,
    startedAt: hoursAgo(50),
    endsAt: hoursFromNow(22),
    endedAt: null,
    durationHours: 72,
    ranMinutes: 50 * 60,
    stepsDone: 412,
    steps: 1184,
    now: 'Prenatal classes and workshops · Brampton',
    candidatesFound: 233,
    approvedByRule: 96,
    awaitingReview: 21,
    workingAdapters: 89,
    jobsRun: 120,
    eventsWritten: 9412,
    ...extra,
  };
}

export const RUNNING = campaign('cmp_0003');
export const STOPPED = campaign('cmp_0002', {
  status: 'stopped',
  startedAt: hoursAgo(200),
  endsAt: null,
  endedAt: hoursAgo(169),
  ranMinutes: 31 * 60,
  stepsDone: 261,
  now: null,
});
export const COMPLETE = campaign('cmp_0001', {
  status: 'finished',
  ended: 'Plan complete',
  startedAt: hoursAgo(400),
  endsAt: null,
  endedAt: hoursAgo(334),
  ranMinutes: 66 * 60,
  stepsDone: 1184,
  now: null,
});

export function list(campaigns: CampaignLineDto[], profiles: ProfileChoiceDto[] = [GTA]): CampaignListDto {
  return { campaigns, profiles };
}

export function details(line: CampaignLineDto, extra: Partial<CampaignDetailsDto> = {}): CampaignDetailsDto {
  const active = line.status === 'running' || line.status === 'waiting' || line.status === 'stopping';
  return {
    line,
    municipalities: ['Mississauga', 'Toronto', 'Brampton', 'Caledon'],
    coverage: [
      {
        id: 'prenatal',
        category: 'Prenatal classes and workshops',
        cells: [{ sources: 4, events: 61, now: false }, { sources: 9, events: 140, now: false }, { sources: 1, events: 0, now: active }, null],
      },
      {
        id: 'baby-shows',
        category: 'Baby shows and fairs',
        cells: [{ sources: 0, events: 0, now: false }, { sources: 1, events: 2, now: false }, null, null],
      },
    ],
    step: active ? { category: 'Prenatal classes and workshops', municipality: 'Brampton', query: 'prenatal classes Brampton', number: 2, of: 4 } : null,
    requestsToday: 13208,
    maxRequestsPerDay: 20000,
    tokensToday: 610000,
    maxTokensPerDay: 1000000,
    waitingUntil: null,
    ...extra,
  };
}
