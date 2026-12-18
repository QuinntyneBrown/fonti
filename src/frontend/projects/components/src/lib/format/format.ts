/** Words for dates, times, durations and counts as the mocks write them, in this browser's time zone. */

const time = new Intl.DateTimeFormat('en-CA', { hour: 'numeric', minute: '2-digit' });
const weekday = new Intl.DateTimeFormat('en-US', { weekday: 'short' });
const monthDay = new Intl.DateTimeFormat('en-US', { month: 'short', day: 'numeric' });

/** Such as "Thu Dec 17, 2026", for a local date such as "2026-12-17". */
export function longDate(day: string): string {
  const [y, m, d] = day.split('-').map(Number);
  const date = new Date(y, m - 1, d);
  return `${weekday.format(date)} ${monthDay.format(date)}, ${y}`;
}

/** Such as "Mon Dec 15, 9:00 a.m.". */
export function dayAndTime(at: string): string {
  const date = new Date(at);
  return `${weekday.format(date)} ${monthDay.format(date)}, ${time.format(date)}`;
}

/** Such as "May 2", or "May 2, 2025" for a day of another year. */
export function shortDate(at: string, now = new Date()): string {
  const date = new Date(at);
  return date.getFullYear() === now.getFullYear() ? monthDay.format(date) : `${monthDay.format(date)}, ${date.getFullYear()}`;
}

/** The days something ran, such as "Dec 15–17", "Dec 30–Jan 2" or "Dec 15". */
export function dayRange(from: string, to: string): string {
  const [a, b] = [new Date(from), new Date(to)];
  if (a.toDateString() === b.toDateString()) return monthDay.format(a);
  const end = a.getMonth() === b.getMonth() && a.getFullYear() === b.getFullYear() ? String(b.getDate()) : monthDay.format(b);
  return `${monthDay.format(a)}–${end}`;
}

/** Hours left, rounded up, such as "22 h", or minutes in the last hour, such as "40 min". */
export function timeLeft(until: string, now = new Date()): string {
  const minutes = Math.max(0, Math.ceil((new Date(until).getTime() - now.getTime()) / 60_000));
  return minutes < 60 ? `${minutes} min` : `${Math.ceil(minutes / 60)} h`;
}

/** Such as "10:41 a.m.". */
export function clockTime(at: string): string {
  return time.format(new Date(at));
}

/** "Today", "Yesterday" or a date such as "Dec 15". */
export function whichDay(at: string, now = new Date()): string {
  const date = new Date(at);
  const start = (d: Date) => new Date(d.getFullYear(), d.getMonth(), d.getDate()).getTime();
  const days = Math.round((start(now) - start(date)) / 86_400_000);
  return days === 0 ? 'Today' : days === 1 ? 'Yesterday' : monthDay.format(date);
}

/** Such as "38 s", "1 min 50 s", "2 h 5 min" or "3 d 4 h". */
export function duration(milliseconds: number): string {
  const seconds = Math.max(0, Math.round(milliseconds / 1000));
  if (seconds < 60) return `${seconds} s`;
  const minutes = Math.floor(seconds / 60);
  if (minutes < 60) return seconds % 60 ? `${minutes} min ${seconds % 60} s` : `${minutes} min`;
  const hours = Math.floor(minutes / 60);
  if (hours < 24) return minutes % 60 ? `${hours} h ${minutes % 60} min` : `${hours} h`;
  return hours % 24 ? `${Math.floor(hours / 24)} d ${hours % 24} h` : `${Math.floor(hours / 24)} d`;
}

/** Milliseconds in a .NET TimeSpan, such as "22:00:00" or "2.04:00:00". */
export function timeSpan(value: string): number {
  const [dayPart, rest] = value.includes('.') && value.indexOf('.') < value.indexOf(':') ? value.split(/\.(.*)/s) : ['0', value];
  const [h, m, s] = rest.split(':').map(Number);
  return (((Number(dayPart) * 24 + h) * 60 + m) * 60 + s) * 1000;
}

/** Such as "1,284". */
export function count(value: number): string {
  return value.toLocaleString('en-CA');
}

/** "1 source" or "7 sources". */
export function plural(value: number, one: string, many: string): string {
  return `${count(value)} ${value === 1 ? one : many}`;
}

/** Such as "Today, 10:41 a.m.", "Yesterday, 10:39 a.m." or "Dec 15, 10:40 a.m.". */
export function dayTime(at: string, now = new Date()): string {
  return `${whichDay(at, now)}, ${clockTime(at)}`;
}

/** Such as "Dec 15, 2:31 p.m.". */
export function dateTime(at: string): string {
  return `${monthDay.format(new Date(at))}, ${time.format(new Date(at))}`;
}

/** How long ago, such as "25 min ago", "2 h ago", "Yesterday" or "Dec 15". */
export function ago(at: string, now = new Date()): string {
  const minutes = Math.floor((now.getTime() - new Date(at).getTime()) / 60_000);
  if (minutes < 1) return 'Just now';
  if (minutes < 60) return `${minutes} min ago`;
  if (minutes < 24 * 60 && whichDay(at, now) === 'Today') return `${Math.floor(minutes / 60)} h ago`;
  return whichDay(at, now);
}

/** How long until, such as "in 21 h" or "in 15 min". */
export function until(at: string, now = new Date()): string {
  const milliseconds = new Date(at).getTime() - now.getTime();
  return milliseconds <= 0 ? 'now' : `in ${duration(milliseconds).replace(/ \d+ (s|min)$/, '')}`;
}

/** An interval in minutes in words, such as "Every 15 min", "Hourly", "Every 6 h" or "Daily". */
export function every(minutes: number): string {
  if (minutes === 60) return 'Hourly';
  if (minutes === 1440) return 'Daily';
  if (minutes === 10080) return 'Weekly';
  if (minutes % 1440 === 0) return `Every ${minutes / 1440} days`;
  if (minutes % 60 === 0) return `Every ${minutes / 60} h`;
  return `Every ${duration(minutes * 60_000)}`;
}

const logClock = new Intl.DateTimeFormat('en-CA', { hour: 'numeric', minute: '2-digit', second: '2-digit', hour12: true });

/** A log line's time, such as "10:41:12", as a run's log shows it. */
export function logTime(at: string): string {
  return logClock
    .formatToParts(new Date(at))
    .filter((part) => part.type === 'hour' || part.type === 'minute' || part.type === 'second' || (part.type === 'literal' && part.value === ':'))
    .map((part) => part.value)
    .join('');
}
