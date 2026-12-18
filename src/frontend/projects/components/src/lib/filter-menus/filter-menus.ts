import { Component, computed, input, output } from '@angular/core';

/** One menu: its name, what it has chosen ('' for All) and what it offers. */
export interface FilterMenu {
  key: string;
  label: string;
  value: string;
  options: readonly { value: string; label: string }[];
}

/**
 * A row of filter menus beside a list's search, such as Type, Topic and Category (L2-054, L2-055).
 * Each says its name and what is chosen, "All" until something is; "Clear filters" shows once any is.
 */
@Component({
  selector: 'fn-filter-menus',
  templateUrl: './filter-menus.html',
  styleUrl: './filter-menus.scss',
})
export class FilterMenus {
  readonly menus = input.required<readonly FilterMenu[]>();
  /** A menu's choice, with its key; '' means All. */
  readonly menuChange = output<{ key: string; value: string }>();
  readonly cleared = output<void>();
  protected readonly chosen = computed(() => this.menus().some((m) => m.value !== ''));
}
