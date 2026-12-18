import type { TagColour, TagDto } from '@fonti/api';

/** Noon on a day of this year, so that the list shows it as a month and a day. */
const on = (month: number, day: number) => new Date(new Date().getFullYear(), month - 1, day, 12).toISOString();

/** A tag the owner made, unused unless the test says how much it is used. */
export function tag(id: string, name: string, colour: TagColour, extra: Partial<TagDto> = {}): TagDto {
  return { id, name, colour, description: null, createdBy: 'owner', createdAt: on(5, 2), sources: 0, jobs: 0, campaigns: 0, ...extra };
}

export const TORONTO = tag('tag_0001', 'Toronto', 'sky', { description: 'Within the City of Toronto.', sources: 4, jobs: 3, campaigns: 1 });
export const PRENATAL = tag('tag_0002', 'Prenatal', 'plum', { description: 'Classes and care before birth.', createdAt: on(5, 4), sources: 3, jobs: 3, campaigns: 1 });
export const EARLYON = tag('tag_0003', 'EarlyON', 'spring', { createdAt: on(5, 20), sources: 2 });
export const WEEKEND = tag('tag_0004', 'Weekend', 'slate', { description: 'Saturdays and Sundays.', createdAt: on(6, 3) });
/** From before Fonti kept when a tag was made. */
export const BILINGUAL = tag('tag_0005', 'bilingual', 'amber', { createdAt: null });

/** What GET /api/tags answers for a catalog with five tags, two of them unused. */
export const TAGS: TagDto[] = [BILINGUAL, EARLYON, PRENATAL, TORONTO, WEEKEND];
