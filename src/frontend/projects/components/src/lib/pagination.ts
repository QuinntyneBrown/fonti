import { Component, input, computed, model } from '@angular/core';

@Component({
  selector: 'fn-pagination',
  styles: '.pagination{flex-wrap:wrap}',
  template: `@if (pages() > 1) {
    <nav aria-label="Pagination">
      <ul class="pagination">
        <li>
          <button
            type="button"
            [disabled]="current() === 1"
            [attr.aria-disabled]="current() === 1"
            (click)="page.set(current() - 1)"
          >
            Previous
          </button>
        </li>
        @for (number of numbers(); track number) {
          <li>
            <button
              type="button"
              [attr.aria-label]="'Page ' + number"
              [attr.aria-current]="number === current() ? 'page' : null"
              (click)="page.set(number)"
            >
              {{ number }}
            </button>
          </li>
        }
        <li>
          <button
            type="button"
            [disabled]="current() === pages()"
            [attr.aria-disabled]="current() === pages()"
            (click)="page.set(current() + 1)"
          >
            Next
          </button>
        </li>
      </ul>
    </nav>
  }`,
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
