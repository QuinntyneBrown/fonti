# @fonti/components

Standalone Angular 22 presentation controls for the [Fonti design system](../../../../docs/design-system/README.md).
This package implements the presentation layer of [Browse and act](../../../../docs/detailed-designs/web/browse-and-act/README.md).
It can build and test on its own from this directory.

## Design

Feature libraries supply display data through signal inputs and handle user intent through outputs.
The library owns temporary interaction state such as open menus and keyboard focus.
Native form elements keep their browser behavior. Projected content gives the caller control
over routing, actions and form validation. The components make no network requests and render
fetched strings as text (L2-028).

| Journey | Component contract | Requirements |
| --- | --- | --- |
| Navigate Fonti | Responsive shell, skip link, theme, controls, feedback and overlays | L2-057–059 |
| See the dashboard and follow a campaign | Counts, progress and categories by municipality | L2-053, L2-056 |
| Follow jobs and runs | Log, exclusion counts and up to 20 event previews | L2-054 |
| Review a source | List, filters, drawer, samples and generation status | L2-055 |
