import { Component, input } from '@angular/core';

export interface ListItem {
  title: string;
  detail?: string;
  meta?: string;
  href?: string;
}

@Component({
  selector: 'fn-list',
  templateUrl: './list.html',
  styleUrl: './list.scss',
})
export class List {
  readonly items = input<readonly ListItem[]>([]);
}
