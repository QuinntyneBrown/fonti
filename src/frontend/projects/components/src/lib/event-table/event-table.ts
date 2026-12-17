import { Component, input, computed } from '@angular/core';

export interface EventPreview {
  title: string;
  start: string;
  end?: string | null;
  venue?: string | null;
  area?: string | null;
  category?: string | null;
  price?: number | string | null;
}

@Component({
  selector: 'fn-event-table',
  templateUrl: './event-table.html',
  styleUrl: './event-table.scss',
})
export class EventTable {
  readonly events = input.required<readonly EventPreview[]>();
  protected readonly preview = computed(() => this.events().slice(0, 20));
}
