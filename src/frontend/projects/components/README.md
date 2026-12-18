# @fonti/components

Standalone Angular 22 presentation controls for the [Fonti design system](../../../../docs/design-system/README.md).
This package implements the presentation layer of [Browse and act](../../../../docs/detailed-designs/web/browse-and-act/README.md).
All 76 standalone components are exported from [the public API](src/public-api.ts).
Each has a folder with a TypeScript class, an HTML template and an SCSS stylesheet.
The template uses the design system's BEM blocks, elements and modifiers. Local SCSS
handles the Angular host and component-specific layout.

## Build and test

Run from `src/frontend` with Node 24.

```sh
npm ci
cd projects/components
npm ci
npm test
npm run build
cd ../..
npm run lint
npm run build
```

The project uses the workspace's Angular CLI, compiler and runtime.
Its local test target runs Angular TestBed with Vitest and jsdom.
The project-local npm configuration omits duplicate peer packages so the app and library
share one Angular runtime. The unit suite runs separately from the workspace browser tests.

The library's `npm run build` runs `ng build components` and then packages the canonical CSS,
fonts and icon notice in `src/frontend/dist/components`. Use that npm script for distribution.
The source workspace can load [styles.css](styles.css) once from its application stylesheet
with `@import '../../components/styles.css';` from `projects/fonti/src/styles.css`.
A consumer of the built package can use `@import '@fonti/components/styles.css';` instead.

## Example

Import `AppShell`, `PageHeader`, `ButtonDirective`, `Dialog` and `Quote` from
`@fonti/components` into a standalone Angular host. The host owns the writable
`showTerms` signal, the server address and the terms text.

```html
<fn-app-shell active="sources" [address]="address()">
  <fn-page-header heading="Sources">
    <button fnButton variant="primary" (click)="showTerms.set(true)">Review terms</button>
  </fn-page-header>
  <fn-dialog drawer heading="Library terms" [(open)]="showTerms">
    <fn-quote [text]="terms()" />
  </fn-dialog>
</fn-app-shell>
```

For a complete labelled field use `fn-text-field`, `fn-textarea` or `fn-select` with a unique
`controlId`, a `label` and `[(value)]`. For native Angular forms use `fn-form-field` around
one `input[fnTextField]`, `textarea[fnTextarea]` or `select[fnSelect]`.
Both paths associate help and errors with their control.
Use native directives for buttons or links that also need a router directive or a direct
parent-child CSS selector.
For a link that looks like a button, such as "Go to the dashboard", use `a[fnButton]` with the
same `variant`, `size` and `block` inputs as `button[fnButton]`.

## Catalog

Each [catalog page](../../../../docs/design-system/README.md) maps to its kebab-case folder
under [src/lib](src/lib), with these grouped entries and supporting controls.

| Catalog entry             | Components                                             |
| ------------------------- | ------------------------------------------------------ |
| Container, grid and stack | Container, Grid, Stack                                 |
| Category list and chips   | CategoryList, Chips                                    |
| Sample and quote          | SampleList, Quote                                      |
| Fonti logo                | FontiLogo, FontiMark                                   |
| Connection indicator      | ConnectionIndicator, ServerLine                        |
| App shell                 | AppShell, PageHeader, SectionCard, Icon                |
| Dialog                    | Dialog with drawer, confirmation and standard variants |
| Tabs                      | Tabs, Tab                                              |
| Toast                     | ToastRegion, Toast, ToastOutlet (`fn-toasts`)          |
| Announcer                 | AnnouncerRegion (`fn-announcer`), with the `Announcer` service |
| Form field                | FormField, TextField, Select, Textarea, IntervalField  |
| Source list               | SourceList, SourceStatus, RunList, RecentRuns, DueList |
| Collection source         | SourcePanel                                            |
| Campaign card             | CampaignCard, ProfileCard                              |

There are two services here. With `Toasts` a feature calls `show(message, tone, action?)`, and `fn-toasts`
shows the toasts in the shell, or inside the dialog open on top, where the page below is inert. With
`Announcer` a feature calls `say(message)` for a change that happened by itself, and the shell's one
`fn-announcer`, a polite live region hidden from sight, reads it to screen reader users.
`RadioGroup` takes an `error` and projects content, such as a link, between its legend and options.
`SourceList` lists sources, or with `kind="runs"` job runs, with the Jobs screen's columns, words and
actions; a row's `actionHref` makes its action a link. `DescriptionList` facts can link with `href`
and show code with `mono`.

`format` exports the words for dates, times, durations and counts that every screen shares, such as
`dayTime`, `ago`, `every` and `plural`, so feature libraries need not repeat them.

## Design

Feature libraries supply display data through signal inputs and handle user intent through outputs.
The library owns temporary interaction state such as open menus and keyboard focus.
Native form elements keep their browser behavior. Projected content gives the caller control
over routing, actions and form validation. The components make no network requests and render
fetched strings as text (L2-028).

| Journey                                 | Component contract                                                  | Requirements   |
| --------------------------------------- | ------------------------------------------------------------------- | -------------- |
| Navigate Fonti                          | Responsive shell, skip link, theme, controls, feedback and overlays | L2-057–059     |
| See the dashboard and follow a campaign | Counts, progress and categories by municipality                     | L2-053, L2-056 |
| Follow jobs and runs                    | Log, exclusion counts and up to 20 event previews                   | L2-054         |
| Review a source                         | List, filters, drawer, samples and generation status                | L2-055         |
