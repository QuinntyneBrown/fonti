/** Words for dates, times and durations as the mocks write them, in this browser's time zone. */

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
