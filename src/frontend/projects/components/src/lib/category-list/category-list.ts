import { Component, input } from '@angular/core';

@Component({
  selector: 'fn-category-list',
  templateUrl: './category-list.html',
  styleUrl: './category-list.scss',
})
export class CategoryList {
  readonly items = input.required<readonly { name: string; description: string }[]>();
}
