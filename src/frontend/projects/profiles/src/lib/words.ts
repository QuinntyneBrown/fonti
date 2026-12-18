import { CampaignLineDto, ProfileLineDto } from '@fonti/api';
import { ProfileFact, count, dayRange, every, plural, timeLeft } from '@fonti/components';

/** A profile's last campaign in a few words, such as "Running · 22 h left" or "Plan complete · Dec 1–4". */
export function lastCampaign(c: CampaignLineDto | null): string {
  if (!c) return 'None yet';
  switch (c.status) {
    case 'running':
      return c.endsAt ? `Running · ${timeLeft(c.endsAt)} left` : 'Running';
    case 'waiting':
      return 'Waiting for tomorrow’s budget';
    case 'stopping':
      return 'Stopping';
    case 'stopped':
      return `Stopped · ${dayRange(c.startedAt, c.endedAt ?? c.startedAt)}`;
    default:
      return `${c.ended ?? 'Finished'} · ${dayRange(c.startedAt, c.endedAt ?? c.startedAt)}`;
  }
}

/** Whether its last campaign is still going. */
export function running(c: CampaignLineDto | null): boolean {
  return c?.status === 'running' || c?.status === 'waiting' || c?.status === 'stopping';
}

/** The facts on a profile's card; a file with problems shows only where it is. */
export function facts(line: ProfileLineDto): ProfileFact[] {
  if (line.problems) {
    return [
      { label: 'ID', value: line.id, mono: true },
      { label: 'File', value: line.file, mono: true },
    ];
  }
  return [
    { label: 'ID', value: line.id, mono: true },
    { label: 'Sources', value: `${count(line.sources)} · ${count(line.approved)} approved` },
    { label: 'Automatic approval', value: line.autoApprove ? 'On' : 'Off' },
    { label: 'Area', value: plural(line.municipalities, 'municipality', 'municipalities') },
    { label: 'Categories', value: count(line.categories) },
    { label: 'Last campaign', value: lastCampaign(line.lastCampaign) },
  ];
}

/** How often its approved sources run, such as "Once a day" or "Every 6 h". */
export function schedule(hours: number): string {
  return hours === 24 ? 'Once a day' : every(hours * 60);
}

/** A problem split into its JSON path and what is wrong, such as "$.categories[3].name" and "is missing." */
export function problem(text: string): { path: string; rest: string } {
  const space = text.indexOf(' ');
  return text.startsWith('$') && space > 0 ? { path: text.slice(0, space), rest: text.slice(space + 1) } : { path: '', rest: text };
}
