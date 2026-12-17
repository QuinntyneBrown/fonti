// L2-058, L2-059
import { Component, signal } from '@angular/core';
import {
  ButtonDirective,
  LinkDirective,
  SkipLinkDirective,
  BackLinkAdminDirective,
  PageHeader,
  Card,
  Panel,
  Container,
  Grid,
  Stack,
  Divider,
  List,
  Table,
  DescriptionList,
  SectionCard,
} from '../public-api';
import { render } from '../testing';
@Component({
  imports: [
    ButtonDirective,
    LinkDirective,
    SkipLinkDirective,
    BackLinkAdminDirective,
    PageHeader,
    Card,
    Panel,
    Container,
    Grid,
    Stack,
    Divider,
    List,
    Table,
    DescriptionList,
    SectionCard,
  ],
  template: `
    <a fnSkipLink href="#main">Skip</a>
    <a fnBackLinkAdmin href="/">Back</a>
    <fn-container narrow>
      <fn-page-header heading="Jobs" subtitle="Today">
        <button fnButton variant="primary" [busy]="busy()" (click)="runs = runs + 1">Run</button>
      </fn-page-header>
      <fn-grid auto>
        <fn-stack gap="sm">
          <fn-panel size="lg"><a fnLink href="/run">Run 1</a></fn-panel>
          <fn-divider label="or" />
          <fn-card heading="Logs" selected>
            One
            <span footer>Two</span>
          </fn-card>
        </fn-stack>
      </fn-grid>
      <fn-section-card heading="Summary">
        <fn-description-list [items]="[{ label: 'Runs', value: 0 }]" />
        <fn-list [items]="[{ title: 'Library', detail: 'Today', meta: 'Live' }]" />
        <fn-table caption="Runs">
          <thead>
            <tr>
              <th>Result</th>
            </tr>
          </thead>
          <tbody>
            <tr>
              <td>OK</td>
            </tr>
          </tbody>
        </fn-table>
      </fn-section-card>
    </fn-container>
  `,
})
class LayoutExample {
  busy = signal(true);
  runs = 0;
}
it('preserves landmarks, links, titles, actions and native table markup', async () => {
  const { root } = await render(LayoutExample);
  for (const [selector, value] of Object.entries({
    'a.skip-link[href="#main"]': 'Skip',
    'a.adm-back': 'Back',
    '.container--narrow h1': 'Jobs',
    '.src-actions .btn--primary': 'Run',
    '.grid--auto .stack--sm .panel--lg a': 'Run 1',
    '.or': 'or',
    '.card--selected .card__title': 'Logs',
    '.card__footer': 'Two',
    '.sec h2': 'Summary',
    'dl dd': '0',
    '.list__item .list__meta': 'Live',
    '.table-wrap table caption': 'Runs',
    'table tbody td': 'OK',
  }))
    expect(root.querySelector(selector)?.textContent, selector).toContain(value);
});
it('blocks busy clicks, then returns to a safe button type', async () => {
  const { root, instance, fixture } = await render(LayoutExample);
  const action = root.querySelector('button')!;
  action.click();
  expect(instance.runs).toBe(0);
  expect(action.getAttribute('aria-busy')).toBe('true');
  instance.busy.set(false);
  await fixture.whenStable();
  expect(action.type).toBe('button');
  action.click();
  expect(instance.runs).toBe(1);
});

import * as ui from '../public-api';
@Component({
  imports: [ui.Button, ui.Link, ui.SkipLink, ui.BackLinkAdmin],
  template: `
    <fn-button variant="danger" [busy]="busy()" (pressed)="removed = true">Remove</fn-button>
    <fn-link external href="https://example.com">Terms</fn-link>
    <fn-skip-link />
    <fn-back-link-admin href="/jobs">Jobs</fn-back-link-admin>
  `,
})
class ActionExample {
  busy = signal(true);
  removed = false;
}
it('supports standalone action, external, skip and back controls', async () => {
  const { root, instance, fixture } = await render(ActionExample);
  const button = root.querySelector<HTMLButtonElement>('button.btn--danger')!;
  button.click();
  expect(instance.removed).toBe(false);
  instance.busy.set(false);
  await fixture.whenStable();
  button.click();
  expect(instance.removed).toBe(true);
  expect(root.querySelector('a[target=_blank]')?.getAttribute('rel')).toContain('noopener');
  expect(root.querySelector('a.skip-link')?.getAttribute('href')).toBe('#main');
  expect(root.querySelector('.adm-back svg')).toBeTruthy();
});
