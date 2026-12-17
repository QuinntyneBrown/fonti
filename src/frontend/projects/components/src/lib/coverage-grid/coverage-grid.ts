import { Component, input } from '@angular/core';
import { DecimalPipe } from '@angular/common';
export interface CoverageCell {
  sources: number;
  events: number;
  state: 'low' | 'ok' | 'now';
}
export interface CoverageRow {
  category: string;
  cells: readonly (CoverageCell | null)[];
}

@Component({
  selector: 'fn-coverage-grid',
  imports: [DecimalPipe],
  templateUrl: './coverage-grid.html',
  styleUrl: './coverage-grid.scss',
})
export class CoverageGrid {
  readonly municipalities = input.required<readonly string[]>();
  readonly rows = input.required<readonly CoverageRow[]>();
}
