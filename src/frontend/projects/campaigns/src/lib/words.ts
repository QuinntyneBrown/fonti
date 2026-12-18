import { CampaignLineDto } from '@fonti/api';
import { CampaignState, count, dayAndTime, dayRange, plural, timeLeft } from '@fonti/components';

/** Whether it is still going: running, waiting for tomorrow's budget or stopping. */
export function active(line: CampaignLineDto): boolean {
  return line.status === 'running' || line.status === 'waiting' || line.status === 'stopping';
}

/** The state its card and its page show. */
export function state(line: CampaignLineDto): CampaignState {
  switch (line.status) {
    case 'finished':
      return line.ended === 'Plan complete' ? 'complete' : 'timeUp';
    default:
      return line.status;
  }
}

/** How long it ran, not counting stops: "31 h", or "40 min" in its first hour. */
export function ran(line: CampaignLineDto): string {
  return line.ranMinutes < 60 ? `${line.ranMinutes} min` : `${Math.round(line.ranMinutes / 60)} h`;
}

/** The first sentence of a problem, ending in a full stop, for a toast. */
export function firstSentence(text: string): string {
  const first = text.split(/(?<=[.!?])\s/)[0].trim();
  return /[.!?]$/.test(first) ? first : `${first}.`;
}

/** When it ran, as its card says: "Started … · ends … · 22 h left", or "Dec 10–11 · stopped by you after 31 h". */
export function window(line: CampaignLineDto): string {
  if (active(line) && line.endsAt) {
    return `Started ${dayAndTime(line.startedAt)} · ends ${dayAndTime(line.endsAt)} · ${timeLeft(line.endsAt)} left`;
  }

  const days = dayRange(line.startedAt, line.endedAt ?? line.startedAt);
  if (line.status === 'stopped') return `${days} · stopped ${line.problem ? '' : 'by you '}after ${ran(line)}`;
  if (line.ended === 'Plan complete') return `${days} · finished in ${ran(line)} of ${line.durationHours}`;
  return `${days} · ran its ${line.durationHours} h`;
}

/** What it has found, and the step it is on while it runs. */
export function summary(line: CampaignLineDto): string {
  return [
    active(line) && line.now ? `Now: ${line.now}` : '',
    plural(line.candidatesFound, 'candidate', 'candidates'),
    `${count(line.approvedByRule)} approved by rule`,
    `${count(line.awaitingReview)} awaiting review`,
    `${plural(line.eventsWritten, 'event', 'events')} written`,
  ]
    .filter(Boolean)
    .join(' · ');
}

/** "Campaign 3". */
export function named(line: CampaignLineDto): string {
  return `Campaign ${line.number}`;
}
