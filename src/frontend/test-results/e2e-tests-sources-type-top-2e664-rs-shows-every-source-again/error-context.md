# Instructions

- Following Playwright test failed.
- Explain why, be concise, respect Playwright best practices.
- Provide a snippet of code with the fix, if possible.

# Test info

- Name: e2e/tests/sources.spec.ts >> type, topic and category narrow the list and its counts, stay in the address, and Clear filters shows every source again
- Location: e2e/tests/sources.spec.ts:68:5

# Error details

```
Error: page.goto: Protocol error (Page.navigate): Cannot navigate to invalid URL
Call log:
  - navigating to "/sources", waiting until "load"

```

# Test source

```ts
  1  | import { type Locator, type Page } from '@playwright/test';
  2  | 
  3  | /** The Sources screen and its drawer, found the way a person finds them. */
  4  | export class SourcesPage {
  5  |   readonly heading: Locator;
  6  |   readonly subtitle: Locator;
  7  |   readonly list: Locator;
  8  |   readonly search: Locator;
  9  |   readonly needsYou: Locator;
  10 |   readonly drawer: Locator;
  11 |   readonly pages: Locator;
  12 | 
  13 |   constructor(private readonly page: Page) {
  14 |     this.heading = page.getByRole('heading', { level: 1 });
  15 |     this.subtitle = this.heading.locator('xpath=following-sibling::p[1]');
  16 |     this.list = page.getByRole('region', { name: 'All sources' });
  17 |     this.search = page.getByRole('searchbox', { name: 'Search sources by name or address' });
  18 |     this.needsYou = page.getByRole('region', { name: 'Needs you' });
  19 |     this.drawer = page.getByRole('dialog').first();
  20 |     this.pages = page.getByRole('navigation', { name: 'Pages' });
  21 |   }
  22 | 
  23 |   async open(path = '/sources'): Promise<void> {
> 24 |     await this.page.goto(path);
     |                     ^ Error: page.goto: Protocol error (Page.navigate): Cannot navigate to invalid URL
  25 |   }
  26 | 
  27 |   /** A dialog over the drawer, such as "Approve this source?". */
  28 |   dialog(name: string): Locator {
  29 |     return this.page.getByRole('dialog', { name, exact: true });
  30 |   }
  31 | 
  32 |   /** A tab, such as "Awaiting review". */
  33 |   tab(label: string): Locator {
  34 |     return this.page.getByRole('group', { name: 'Status' }).getByRole('button', { name: new RegExp(`^${label} `) });
  35 |   }
  36 | 
  37 |   /** A filter menu beside the search, such as "Type". */
  38 |   menu(name: string): Locator {
  39 |     return this.page.getByRole('group', { name: 'Filters' }).getByRole('combobox', { name });
  40 |   }
  41 | 
  42 |   rows(): Locator {
  43 |     return this.list.getByRole('article');
  44 |   }
  45 | 
  46 |   row(name: string): Locator {
  47 |     return this.rows().filter({ has: this.page.getByRole('link', { name, exact: true }) });
  48 |   }
  49 | 
  50 |   /** A fact in the drawer, such as "Type". */
  51 |   fact(label: string): Locator {
  52 |     return this.drawer.getByRole('term').filter({ hasText: new RegExp(`^${label}$`) }).locator('xpath=following-sibling::dd[1]');
  53 |   }
  54 | }
  55 | 
```