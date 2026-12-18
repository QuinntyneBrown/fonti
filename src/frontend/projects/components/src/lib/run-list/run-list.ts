import { Component, input, output } from '@angular/core';
import { Icon, IconName } from '../icon/icon';
import { SourceStatus } from '../source-status/source-status';

/** One run in a list: a job, a discovery or an import, as the dashboard and the jobs screen show it. */
export interface RunRow {
  id: string;
  /** The source's name, or what the run was for. */
  name: string;
  href: string;
  /** Such as "run_4822 · src_0006". */
  detail: string;
  icon?: IconName;
  status: string;
  tone: 'good' | 'bad' | 'quiet';
  /** When it started, such as "10:40 a.m.". */
  when: string;
  /** Such as "Today" or "Started 2 min ago". */
  whenDetail?: string;
  took?: string;
  events?: number | null;
  leftOut?: number | null;
  /** Why it failed, shown under the row. */
  reason?: string;
  action: 'Open' | 'Cancel';
}

let nextId = 0;

/** Runs, newest first, with what each wrote and left out. "Open" goes to the run; "Cancel" is emitted. */
@Component({
  selector: 'fn-run-list',
  imports: [Icon, SourceStatus],
  templateUrl: './run-list.html',
  styleUrl: './run-list.scss',
})
export class RunList {
  readonly heading = input('Runs');
  readonly rows = input.required<readonly RunRow[]>();
  readonly actionSelected = output<RunRow>();
  protected readonly headingId = `fn-run-list-${nextId++}`;
}
