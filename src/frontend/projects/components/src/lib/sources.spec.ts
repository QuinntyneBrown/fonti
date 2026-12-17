// L2-053, L2-055, L2-059
import { render } from '../testing';
import { SourceList, SourceAttention, SourcePanel } from '../public-api';
const rows = [
  {
    id: 'a',
    name: 'Bay',
    href: '/bay',
    address: 'bay.example',
    status: 'Failed',
    tone: 'bad',
    reason: 'No items',
    events: 0,
    action: 'Retry',
  },
  {
    id: 'b',
    name: 'Hill',
    href: '/hill',
    address: 'hill.example',
    status: 'Running',
    tone: 'quiet',
    action: 'Running',
    disabled: true,
  },
];
it('emits search, filter and action intent and preserves unknown health', async () => {
  const { root, instance, fixture } = await render(SourceList, {
    rows,
    filters: [{ label: 'Failed', count: 1 }],
  });
  const actions: string[] = [];
  instance.actionSelected.subscribe((row) => actions.push(row.id));
  const search = root.querySelector<HTMLInputElement>('input[type=search]')!;
  search.value = 'bay';
  search.dispatchEvent(new Event('input'));
  root.querySelector<HTMLButtonElement>('.src-tabs button')!.click();
  root.querySelectorAll<HTMLButtonElement>('.src-go').forEach((b) => b.click());
  await fixture.whenStable();
  expect(actions).toEqual(['a']);
  expect(instance.query()).toBe('bay');
  expect(instance.filter()).toBe('Failed');
  expect(root.querySelector('.src-tabs [aria-pressed=true]')).toBeTruthy();
  expect(root.querySelector('.src-reason')?.textContent).toContain('No items');
  expect(root.querySelector('.src-live b')?.textContent).toContain('0');
  expect(root.querySelector('.src-health b')?.textContent).toContain('—');
});
it('selects just the current page without dropping prior selections', async () => {
  const { root, instance, fixture } = await render(SourceList, {
    rows,
    selectable: true,
    selection: ['other', 'a'],
  });
  const all = root.querySelector<HTMLInputElement>('.src-heads input')!;
  expect(all.indeterminate).toBe(true);
  all.click();
  await fixture.whenStable();
  expect(instance.selection()).toEqual(['other', 'a', 'b']);
  all.click();
  await fixture.whenStable();
  expect(instance.selection()).toEqual(['other']);
});
it('limits the attention list, emits the selected row and handles empty data', async () => {
  const items = Array.from({ length: 6 }, (_, i) => ({ ...rows[0], id: String(i) }));
  const { root, instance, update } = await render(SourceAttention, { items });
  expect(root.querySelectorAll('li')).toHaveLength(5);
  const actions: string[] = [];
  instance.actionSelected.subscribe((item) => actions.push(item.id));
  root.querySelector<HTMLButtonElement>('.src-action')!.click();
  expect(actions).toEqual(['0']);
  expect(root.textContent).toContain('View all');
  await update({ items: [] });
  expect(root.textContent).toContain('Nothing right now');
});
it('keeps selected collections ordered, excludes drafts and caps choices at five', async () => {
  const items = Array.from({ length: 7 }, (_, i) => ({
    name: 'List ' + i,
    id: String(i),
    detail: 'Events',
    disabled: i === 6,
  }));
  const { root, instance, fixture } = await render(SourcePanel, { items, selection: ['0', '1'] });
  expect(root.querySelector<HTMLInputElement>('[aria-label="Use List 6"]')!.disabled).toBe(true);
  root.querySelector<HTMLButtonElement>('[aria-label="Move List 1 up"]')!.click();
  await fixture.whenStable();
  expect(instance.selection()).toEqual(['1', '0']);
  for (let i = 2; i < 5; i++) {
    root.querySelector<HTMLInputElement>('[aria-label="Use List ' + i + '"]')!.click();
    await fixture.whenStable();
  }
  expect(root.querySelector<HTMLInputElement>('[aria-label="Use List 5"]')!.disabled).toBe(true);
  const range = root.querySelector<HTMLInputElement>('[type=range]')!;
  range.value = '12';
  range.dispatchEvent(new Event('input'));
  expect(instance.limit()).toBe(12);
});

it('keeps compact row labels separate from their values', async () => {
  const { root } = await render(SourceList, { rows });
  expect(root.querySelector('.src-live')?.textContent).toMatch(/0\s+upcoming events/);
  expect(root.querySelector('.src-health')?.textContent).toMatch(/—\s+healthy/);
});
