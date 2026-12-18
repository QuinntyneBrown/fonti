import type { ProfileDetailsDto, ProfileDto, ProfileLineDto, ProfileListDto, SettingsDto } from '@fonti/api';
import { DEFAULT_SETTINGS } from './api';
import { campaign } from './campaigns';

export const GTA_PROFILE: ProfileDto = {
  id: 'gta-pregnancy-early-years',
  name: 'Pregnancy and the early years in the GTA',
  description: 'Events and activities for people who are pregnant and new parents, through the child’s third birthday, across the GTA.',
  area: { name: 'Greater Toronto Area', municipalities: ['Mississauga', 'Toronto', 'Brampton', 'Caledon'] },
  audience: 'People who are pregnant and new parents; mothers first, partners welcome',
  lifeStages: ['Pregnancy', 'birth and newborn', 'first year', 'toddlers to the third birthday'],
  categories: [
    { id: 'prenatal', name: 'Prenatal classes and workshops', description: 'Prenatal classes, birth preparation, infant care and feeding workshops', examples: [] },
    { id: 'health', name: 'Health care', description: 'Scheduled clinics only: breastfeeding, immunization, prenatal and postnatal drop-ins', examples: [] },
  ],
  seedQueries: [
    { query: 'prenatal classes {municipality}', category: 'prenatal', organisation: 'hospital' },
    { query: 'breastfeeding clinic {municipality}', category: 'health', organisation: 'public health' },
  ],
  excludedPhrases: ['Ages 4 and up', 'professional training'],
  timeZone: 'America/Toronto',
  oldestAge: 3,
  autoApprove: true,
  campaign: { durationHours: 72, maxRequestsPerDay: 20000, maxTokensPerDay: 2000000, sourceIntervalHours: 24 },
};

export const GTA_LINE: ProfileLineDto = {
  id: GTA_PROFILE.id,
  file: 'profiles/gta-pregnancy-early-years.json',
  name: GTA_PROFILE.name,
  description: GTA_PROFILE.description,
  problems: 0,
  autoApprove: true,
  municipalities: 25,
  categories: 8,
  sources: 148,
  approved: 89,
  lastCampaign: campaign('cmp_0003'),
};

export const BROKEN_LINE: ProfileLineDto = {
  id: 'broken',
  file: 'profiles/broken.json',
  name: null,
  description: null,
  problems: 2,
  autoApprove: false,
  municipalities: 0,
  categories: 0,
  sources: 0,
  approved: 0,
  lastCampaign: null,
};

export function profiles(...lines: ProfileLineDto[]): ProfileListDto {
  return { folder: '~/.fonti/profiles', profiles: lines };
}

export function profile(extra: Partial<ProfileDto> = {}): ProfileDetailsDto {
  return {
    id: GTA_PROFILE.id,
    file: GTA_LINE.file,
    profile: { ...GTA_PROFILE, ...extra },
    problems: [],
    sources: 148,
    approved: 89,
    lastCampaign: null,
  };
}

export const BROKEN: ProfileDetailsDto = {
  id: 'broken',
  file: 'profiles/broken.json',
  profile: null,
  problems: ['$.categories[3].name is missing. Every category needs a name.', '$.campaign.maxRequestsPerDay is 150000. The most is 100000.'],
  sources: 0,
  approved: 0,
  lastCampaign: null,
};

export function settings(extra: Partial<SettingsDto> = {}): SettingsDto {
  return { ...DEFAULT_SETTINGS, ...extra };
}
