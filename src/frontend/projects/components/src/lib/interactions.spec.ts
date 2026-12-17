// L2-055, L2-058, L2-059, L2-060
import { Component } from '@angular/core';
import { render } from '../testing';
import { Menu, Tabs, Tab, Dialog, Tooltip, Pagination } from '../public-api';
function key(node: Element, key: string) {
  node.dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true }));
}
@Component({
  imports: [Tabs, Tab, Tooltip],
  template: `
    <fn-tabs label="Jobs">
      <fn-tab label="All">All jobs</fn-tab>
      <fn-tab disabled label="Queued">Queue</fn-tab>
      <fn-tab label="Done">Finished</fn-tab>
    </fn-tabs>
    <fn-tooltip tipId="tip" text="Run again">
      <button aria-describedby="tip">Retry</button>
    </fn-tooltip>
  `,
})
class Example {}
it('moves focus and selection together, skips disabled tabs and wraps', async () => {
  const { root, fixture } = await render(Example);
  const buttons = root.querySelectorAll('button.tab');
  key(buttons[0], 'ArrowRight');
  await fixture.whenStable();
  expect(document.activeElement).toBe(buttons[2]);
  expect(buttons[2].getAttribute('aria-selected')).toBe('true');
  const panel = root.querySelector('[role=tabpanel]:not([hidden])')!;
  expect(panel.id).toBe(buttons[2].getAttribute('aria-controls'));
  expect(panel.textContent).toContain('Finished');
  key(buttons[2], 'ArrowRight');
  await fixture.whenStable();
  expect(document.activeElement).toBe(buttons[0]);
});
it('dismisses the tooltip without moving keyboard focus', async () => {
  const { root, fixture } = await render(Example);
  const trigger = root.querySelector<HTMLButtonElement>('[aria-describedby=tip]')!;
  trigger.focus();
  key(trigger, 'Escape');
  await fixture.whenStable();
  expect(root.querySelector<HTMLElement>('#tip')!.hidden).toBe(true);
  expect(document.activeElement).toBe(trigger);
});
it('navigates menu items and restores focus on selection or Escape', async () => {
  const { root, fixture, instance } = await render(Menu, {
    label: 'Actions',
    items: [
      { id: 'one', label: 'One' },
      { id: 'two', label: 'Two' },
    ],
  });
  const selected: string[] = [];
  instance.selected.subscribe((id) => selected.push(id));
  const trigger = root.querySelector('button')!;
  trigger.click();
  await fixture.whenStable();
  const items = root.querySelectorAll<HTMLButtonElement>('[role=menuitem]');
  expect(document.activeElement).toBe(items[0]);
  key(items[0], 'ArrowDown');
  expect(document.activeElement).toBe(items[1]);
  items[1].click();
  await fixture.whenStable();
  expect(selected).toEqual(['two']);
  expect(document.activeElement).toBe(trigger);
  key(trigger, 'ArrowUp');
  await fixture.whenStable();
  key(document.activeElement!, 'Escape');
  await fixture.whenStable();
  expect(trigger.getAttribute('aria-expanded')).toBe('false');
  expect(document.activeElement).toBe(trigger);
});
it('opens a named modal drawer and handles native cancellation', async () => {
  const { root, instance, update, fixture } = await render(Dialog, {
    heading: 'Library',
    drawer: true,
  });
  const dialog = root.querySelector('dialog')!;
  // jsdom lacks the native modal API.
  dialog.showModal = () => (dialog.open = true);
  dialog.close = () => (dialog.open = false);
  await update({ open: true });
  expect(dialog.open).toBe(true);
  expect(dialog.classList.contains('dialog--drawer')).toBe(true);
  expect(root.querySelector('h2')!.id).toBe(dialog.getAttribute('aria-labelledby'));
  dialog.dispatchEvent(new Event('cancel', { cancelable: true }));
  await fixture.whenStable();
  expect(instance.open()).toBe(false);
  expect(dialog.open).toBe(false);
});
it('bounds navigation and hides a single page', async () => {
  const { root, instance, fixture, update } = await render(Pagination, { pages: 2 });
  expect(root.querySelector('button')!.disabled).toBe(true);
  root.querySelector<HTMLButtonElement>('[aria-label="Page 2"]')!.click();
  await fixture.whenStable();
  expect(instance.page()).toBe(2);
  expect(root.querySelector('[aria-current=page]')!.textContent).toContain('2');
  await update({ pages: 1 });
  expect(root.querySelector('nav')).toBeNull();
});

it('keeps disabled menu items inert and closes on an outside click', async () => {
  const { root, fixture, instance } = await render(Menu, {
    label: 'Actions',
    items: [{ id: 'stop', label: 'Stop', disabled: true }],
  });
  const actions: string[] = [];
  instance.selected.subscribe((id) => actions.push(id));
  const trigger = root.querySelector('button')!;
  trigger.click();
  await fixture.whenStable();
  root.querySelector<HTMLButtonElement>('[role=menuitem]')!.click();
  expect(actions).toHaveLength(0);
  document.body.click();
  await fixture.whenStable();
  expect(trigger.getAttribute('aria-expanded')).toBe('false');
});
