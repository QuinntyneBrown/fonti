import { Component, input } from '@angular/core';

@Component({
  selector: 'fn-table',
  templateUrl: './table.html',
  styleUrl: './table.scss',
})
export class Table {
  readonly caption = input.required<string>();
}
