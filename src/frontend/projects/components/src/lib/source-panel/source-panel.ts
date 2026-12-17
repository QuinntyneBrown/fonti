import { Component, input, computed, model } from '@angular/core';

let nextId = 0;
export interface CollectionChoice {
  id: string;
  name: string;
  href?: string;
  detail: string;
  disabled?: boolean;
}

@Component({
  selector: 'fn-source-panel',
  templateUrl: './source-panel.html',
  styleUrl: './source-panel.scss',
})
export class SourcePanel {
  readonly items = input.required<readonly CollectionChoice[]>();
  readonly selection = model<readonly string[]>([]);
  readonly combine = model<'mix' | 'sequence'>('mix');
  readonly limit = model(20);
  readonly preview = input<readonly string[]>([]);
  protected readonly orderPreview = computed(() => this.preview().slice(0, this.limit()));
  protected readonly id = 'fn-collection-' + nextId++;
  protected readonly options = [
    { value: 'mix', label: 'Mix them', detail: 'One from each in turn' },
    { value: 'sequence', label: 'One after another', detail: 'All of the first, then the next' },
  ] as const;
  protected readonly chosen = computed(() =>
    [...new Set(this.selection())]
      .filter((id) => this.items().some((item) => item.id === id && !item.disabled))
      .slice(0, 5),
  );
  protected readonly ordered = computed(() => {
    const selected = this.chosen();
    const items = this.items();
    return [
      ...selected.map((id) => items.find((item) => item.id === id)!),
      ...items.filter((item) => !selected.includes(item.id)),
    ];
  });
  protected toggle(id: string) {
    const ids = this.chosen();
    this.selection.set(ids.includes(id) ? ids.filter((value) => value !== id) : [...ids, id]);
  }
  protected move(i: number, direction: number) {
    const ids = [...this.chosen()];
    const j = i + direction;
    [ids[i], ids[j]] = [ids[j], ids[i]];
    this.selection.set(ids);
  }
}
