import { Component, input } from '@angular/core';

@Component({
  selector: 'fn-description-list',
  templateUrl: './description-list.html',
  styleUrl: './description-list.scss',
})
export class DescriptionList {
  readonly columns = input<1 | 2 | 3>(1);
  readonly items = input.required<readonly { label: string; value: string | number }[]>();
}
