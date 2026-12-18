# Instructions

- Following Playwright test failed.
- Explain why, be concise, respect Playwright best practices.
- Provide a snippet of code with the fix, if possible.

# Test info

- Name: e2e/tests/jobs.spec.ts >> a run shows its record, stats, first events, reasons left out, details and log, and downloads its JSON
- Location: e2e/tests/jobs.spec.ts:173:5

# Error details

```
Error: page.goto: Protocol error (Page.navigate): Cannot navigate to invalid URL
Call log:
  - navigating to "/jobs/run_4821", waiting until "load"

```

# Test source

```ts
  1  | import { type Locator, type Page } from '@playwright/test';
  2  | 
  3  | /** The Jobs screen and a run's page, found the way a person finds them. */
  4  | export class JobsPage {
  5  |   readonly heading: Locator;
  6  |   readonly subtitle: Locator;
  7  |   readonly list: Locator;
  8  |   readonly search: Locator;
  9  | 
  10 |   constructor(private readonly page: Page) {
  11 |     this.heading = page.getByRole('heading', { level: 1 });
  12 |     this.subtitle = this.heading.locator('xpath=following-sibling::p[1]');
  13 |     this.list = page.getByRole('region', { name: 'Runs, newest first' });
  14 |     this.search = page.getByRole('searchbox', { name: 'Search runs by source' });
  15 |   }
  16 | 
  17 |   async open(path = '/jobs'): Promise<void> {
> 18 |     await this.page.goto(path);
     |                     ^ Error: page.goto: Protocol error (Page.navigate): Cannot navigate to invalid URL
  19 |   }
  20 | 
  21 |   dialog(name: string): Locator {
  22 |     return this.page.getByRole('dialog', { name, exact: true });
  23 |   }
  24 | 
  25 |   /** A result tab, such as "Failed". */
  26 |   tab(label: string): Locator {
  27 |     return this.page.getByRole('group', { name: 'Result' }).getByRole('button', { name: new RegExp(`^${label} `) });
  28 |   }
  29 | 
  30 |   /** A filter menu beside the search, such as "Type". */
  31 |   menu(name: string): Locator {
  32 |     return this.page.getByRole('group', { name: 'Filters' }).getByRole('combobox', { name });
  33 |   }
  34 | 
  35 |   rows(): Locator {
  36 |     return this.list.getByRole('article');
  37 |   }
  38 | 
  39 |   row(name: string): Locator {
  40 |     return this.rows().filter({ has: this.page.getByRole('link', { name, exact: true }) });
  41 |   }
  42 | 
  43 |   /** A stat on a run's page, such as "Events written". */
  44 |   stat(label: string): Locator {
  45 |     return this.page.getByText(label, { exact: true }).locator('xpath=following-sibling::*[1]');
  46 |   }
  47 | 
  48 |   /** A detail on a run's page, such as "Run ID". */
  49 |   fact(label: string): Locator {
  50 |     return this.page.getByRole('term').filter({ hasText: new RegExp(`^${label}$`) }).locator('xpath=following-sibling::dd[1]');
  51 |   }
  52 | 
  53 |   toast(text: string): Locator {
  54 |     return this.page.getByRole('status').getByText(text);
  55 |   }
  56 | }
  57 | 
```