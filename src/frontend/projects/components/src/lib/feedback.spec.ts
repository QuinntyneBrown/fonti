// L2-057, L2-059
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Badge } from '../public-api';

@Component({ imports: [Badge], template: '<fn-badge tone="count">21</fn-badge>' })
class CountExample {}

it('keeps projected badge text and uses the count variant', async () => {
  const fixture = TestBed.createComponent(CountExample);
  await fixture.whenStable();
  expect(fixture.nativeElement.querySelector('.badge.badge--count')?.textContent).toBe('21');
});

import {
  Alert,
  EmptyState,
  ErrorPage,
  Icon,
  InlineMessage,
  ProgressBar,
  Skeleton,
  Spinner,
  StatusFlag,
  StatusPill,
  Toast,
  ToastRegion,
} from '../public-api';
import { render } from '../testing';

@Component({
  imports: [
    Alert,
    EmptyState,
    ErrorPage,
    Icon,
    InlineMessage,
    Skeleton,
    Spinner,
    StatusFlag,
    StatusPill,
    ToastRegion,
  ],
  template: `
    <fn-alert tone="danger" heading="Lost">Retry</fn-alert>
    <fn-empty-state heading="Nothing yet"><button>Add</button></fn-empty-state>
    <fn-error-page heading="Unavailable">Try later</fn-error-page>
    <fn-inline-message tone="success">Done</fn-inline-message>
    <fn-skeleton shape="row" />
    <fn-spinner label="Reading" />
    <fn-status-flag tone="ink">Local</fn-status-flag>
    <fn-status-pill>Saved</fn-status-pill>
    <fn-icon name="check" />
    <fn-toast-region>Notice</fn-toast-region>
  `,
})
class FeedbackExample {}
it('exposes status, recovery actions and a live region while hiding decorative shapes', async () => {
  const { root } = await render(FeedbackExample);
  for (const [selector, value] of Object.entries({
    '.alert--danger[role=alert]': 'Lost',
    '.empty button': 'Add',
    '.page-error h1': 'Unavailable',
    '.inline-status--success': 'Done',
    '.adm-flag.adm-ink': 'Local',
    '.status-pill[role=status]': 'Saved',
    '.toast-region[aria-live=polite]': 'Notice',
    '.spinner[role=status]': 'Reading',
  }))
    expect(root.querySelector(selector)?.textContent, selector).toContain(value);
  expect(root.querySelector('.skeleton--row[aria-hidden=true]')).toBeTruthy();
  expect(root.querySelector('svg.icon[aria-hidden=true] path')).toBeTruthy();
});
it('switches from unknown progress to a bounded percentage', async () => {
  const { root, update } = await render(ProgressBar, { label: 'Steps' });
  expect(root.querySelector('.progress--indeterminate')).toBeTruthy();
  for (const [value, result] of [
    [121, 100],
    [-1, 0],
    [34.8, 34.8],
  ]) {
    await update({ value });
    expect(root.querySelector('[role=progressbar]')?.getAttribute('aria-valuenow')).toBe(
      String(result),
    );
    expect(root.querySelector<HTMLElement>('.progress__bar')?.style.width).toBe(result + '%');
  }
});
it('leaves toast actions and dismissal to the owner', async () => {
  const { root, instance } = await render(Toast, { message: 'Ready', action: 'Open' });
  const events: string[] = [];
  instance.actionSelected.subscribe(() => events.push('action'));
  instance.dismissed.subscribe(() => events.push('dismiss'));
  root.querySelectorAll('button').forEach((b) => b.click());
  expect(events).toEqual(['action', 'dismiss']);
});
