import { Component, input } from '@angular/core';

@Component({
  selector: 'fn-sample-list',
  templateUrl: './sample-list.html',
  styleUrl: './sample-list.scss',
})
export class SampleList {
  readonly items = input.required<readonly { title: string; detail?: string }[]>();
}
