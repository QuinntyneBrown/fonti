import { Component, input, computed, model } from '@angular/core';

@Component({
  selector: 'fn-pagination',

  templateUrl: './pagination.html',
  styleUrl: './pagination.scss',
})
export class Pagination {
  readonly page = model(1);
  readonly pages = input.required<number>();
  protected readonly current = computed(() => Math.max(1, Math.min(this.page(), this.pages())));
  protected readonly numbers = computed(() => {
    const first = Math.max(1, Math.min(this.current() - 1, this.pages() - 2));
    return Array.from({ length: Math.min(3, this.pages()) }, (_, i) => first + i);
  });
}
