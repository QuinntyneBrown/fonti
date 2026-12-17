import { Component, input } from '@angular/core';

export interface LogLine {
  time: string;
  message: string;
  level?: 'info' | 'warn' | 'error';
}

@Component({ selector: 'fn-run-log', templateUrl: './run-log.html', styleUrl: './run-log.scss' })
export class RunLog {
  readonly lines = input.required<readonly LogLine[]>();
}
