import { Component, input } from '@angular/core';

export interface Stat {
  label: string;
  value: number | string;
  detail?: string;
  level?: 'bad' | 'good';
}

@Component({ selector: 'fn-stat-row', templateUrl: './stat-row.html', styleUrl: './stat-row.scss' })
export class StatRow {
  readonly items = input.required<readonly Stat[]>();
}
