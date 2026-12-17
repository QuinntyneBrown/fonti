import { Component, input } from '@angular/core';

@Component({
  selector: 'fn-left-out-list',
  templateUrl: './left-out-list.html',
  styleUrl: './left-out-list.scss',
})
export class LeftOutList {
  readonly items = input.required<readonly { reason: string; count: number }[]>();
}
