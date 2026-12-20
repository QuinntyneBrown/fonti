# Fonti design system

Fonti's local web interface (`fonti serve`) uses one shared admin shell. This design system is a base system adopted in full, plus the components Fonti adds. It was set up on 17 December 2026 from [docs/mocks](../mocks/README.md). Open [index.html](index.html) locally.

## Files

| File | What it is |
|---|---|
| [tokens/tokens.css](tokens/tokens.css) | Every colour, type, space, radius, shadow, motion and layout value, light and dark. |
| [tokens/tokens.json](tokens/tokens.json) | The same tokens in DTCG format. |
| [tokens/contrast-pairs.json](tokens/contrast-pairs.json) | Every text and background pairing the components use, checked for WCAG 2.2 AA. |
| [assets/components.css](assets/components.css) | The base component styles. |
| [assets/admin.css](assets/admin.css) | The admin shell, lists, drawers and source styles. |
| [assets/fonti.css](assets/fonti.css) | Fonti's additions. Tokens only. |
| [src/build.py](src/build.py) | Writes Fonti's component pages, the navigation, this README and the index. |

The mocks link these files directly, so a token change shows in every mock.

## Foundations

| Page | Covers |
|---|---|
| [Accessibility](foundations/accessibility.html) | WCAG 2.2 AA is the floor, not a feature. |
| [Color](foundations/color.html) | Green-black ink on warm paper with one Spring accent, in light and night. |
| [Content](foundations/content.html) | Plain, warm and specific: one good thing, and why it suits you. |
| [Elevation](foundations/elevation.html) | Mostly flat paper: borders separate, shadows are for things that float. |
| [Iconography](foundations/iconography.html) | Outline icons on a 24-unit grid, drawn in the text colour. |
| [Layout](foundations/layout.html) | One readable column, three shells and four breakpoints. |
| [Motion](foundations/motion.html) | Short, soft ease-out; nothing moves that does not explain something. |
| [Responsive](foundations/responsive.html) | Mobile first: each breakpoint only adds. |
| [Shape](foundations/shape.html) | Round and soft: pill controls, generous cards, soft inputs. |
| [Spacing](foundations/spacing.html) | A 4px scale with half steps for tight pairs. |
| [Theming](foundations/theming.html) | One set of roles, two themes, system preference respected. |
| [Typography](foundations/typography.html) | Inter Tight for the wordmark and headings, Inter for text, JetBrains Mono for hosts, IDs and JSON. |

## Fonti components

| Component | Purpose | Source mocks |
|---|---|---|
| [Fonti logo](components/fonti-logo.html) | The mark and the wordmark: three sources run into one channel and come out as one record. | pages/dashboard/default, pages/sign-in/default, pages/sources/default |
| [Connection indicator](components/connection-indicator.html) | The address Fonti listens on, with a dot while this page is connected. | pages/dashboard/default, pages/sources/default |
| [Agent banner](components/agent-banner.html) | Local and Tutti execution on Campaign and Sources screens (L2-097, L2-101). | notifications/agent-banner/info, notifications/agent-banner/danger, notifications/agent-banner/warning |
| [Server line](components/server-line.html) | Where Fonti listens and which version it is, at the foot of the side rail. | pages/dashboard/default, pages/jobs/default |
| [Stat row](components/stat-row.html) | The four numbers that matter, under a page heading, each with one line of context. | pages/dashboard/default, pages/run/default, pages/campaign/default |
| [Filter menus](components/filter-menus.html) | A row of menus beside a list’s search, one for each way the list can be narrowed: Type, Topic, Category. | pages/sources/filtered, pages/sources/no-match, pages/jobs/filtered |
| [Campaign card](components/campaign-card.html) | One campaign with its state, its time window, its plan progress and what it found. | pages/dashboard/default, pages/campaigns/default, pages/campaign/default |
| [Coverage grid](components/coverage-grid.html) | Sources and events found for each category in each municipality, so gaps in a campaign show at a glance. | pages/campaign/default, pages/campaign/starting, pages/campaign/complete |
| [Run log](components/run-log.html) | A run’s log lines with their times, shown as plain text in code type. | pages/run/default, pages/run/failed, pages/run/running |
| [Event table](components/event-table.html) | The first events of an output file, in Oggio’s field names, with what the source didn’t state. | pages/run/default, pages/run/long |
| [Left-out list](components/left-out-list.html) | Why items read from a source were not written, with a count for each reason. | pages/run/default |
| [Generation steps](components/generation-steps.html) | The steps of generating and testing an adapter, each marked done, now, waiting or failed. | dialogs/generate-adapter/busy, dialogs/generate-adapter/failed, dialogs/generate-adapter/success |
| [Sample and quote](components/sample-list.html) | A candidate’s sample items and the sentence of its terms the agent judged, shown as text. | dialogs/source-drawer/proposed |
| [Settings form](components/settings-form.html) | One column of grouped fields on surfaces, with a save button and a saved note at the end. | pages/settings/default, pages/settings/invalid, pages/settings/success |
| [Category list and chips](components/profile-lists.html) | A profile’s ordered categories with descriptions, and short values such as municipalities as chips. | pages/profile/default, pages/campaign/default |
| [Source marks](components/source-marks.html) | The owner’s marks under a source row: favourite, score, visibility in words, flags, tags and where a search matched. | pages/sources/default, pages/sources/searched, pages/sources/dense |
| [Filter chips](components/filter-chips.html) | Each filter in use as a chip that removes it or turns it into “is not”, with Add filter, Clear all and how many sources match. | pages/sources/filtered, pages/sources/widen, dialogs/add-filter/default |
| [Bulk action bar](components/bulk-action-bar.html) | What can be done to the selected sources, with how many are selected and a way to select every match. | pages/sources/selected, pages/sources/all-matching, pages/sources/partly-failed |
| [Views and collections panel](components/views-panel.html) | Saved views and the owner’s collections beside the list, with counts, options and the drop targets of a drag. | pages/sources/default, pages/sources/dragging, dialogs/new-collection/default |
| [Group header](components/group-header.html) | A group of sources, named with how many it holds, their average score and how many need attention, that opens to list them. | pages/sources/grouped |
| [Tag pill](components/tag-pill.html) | One of the owner’s tags, by name, in the colour the owner gave it. | pages/tags-manage/default, pages/tags-manage/edge, dialogs/new-tag/default |
| [Colour swatches](components/tag-swatches.html) | Chooses one of the six tag colours, with the chosen one ticked, ringed and named in words. | dialogs/new-tag/default, dialogs/edit-tag/default, dialogs/new-tag/invalid |
| [Tag list](components/tag-list.html) | Every tag with its meaning, how many sources, jobs and campaigns hold it, who made it and when, and its actions. | pages/tags-manage/default, pages/tags-manage/searched, pages/tags-manage/no-results |
| [Tag change summary](components/tag-change.html) | What merging or deleting a tag will do, said in the dialog before the owner confirms. | dialogs/merge-tag/default, dialogs/merge-tag/unused, dialogs/delete-tag/default |
| [Tag finder](components/tag-finder.html) | Chooses the tags a record must have and the tags to leave out, and whether it needs all of them or any. | pages/tags/default, pages/tags/filtered, pages/tags/any |
| [Record list](components/record-list.html) | Sources, job runs and campaigns in one list, each with its kind, status, title, context and tags. | pages/tags/default, pages/tags/filtered, pages/tags/searched |
| [Tag editor](components/tag-editor.html) | Changes the tags of one source, job run or campaign from its row, without leaving the list. | pages/tags/editing, pages/tags/editing-create, pages/tags/editing-invalid |

## Components from the base system

These pages come from the base design system, unchanged apart from navigation. Their examples come from the product it was first drawn for; the classes are the ones Fonti's mocks use.

| Component | Purpose |
|---|---|
| [Admin back link](components/back-link-admin.html) | The way back to the list a page was opened from. |
| [Admin logo](components/admin-logo.html) | The Fonti wordmark with an Admin flag, so nobody mistakes the tool for the family app. |
| [Alert](components/alert.html) | A boxed message that stays on the page: what happened and what is still safe. |
| [App shell](components/app-shell.html) | The frame around Today, Ahead, Plans and Household: a top navigation from MD, bottom tabs on phones. |
| [Appearance switch](components/appearance-switch.html) | Light, dark or follow the device, applied at once. |
| [Auth page](components/auth-page.html) | Sign up and sign in on one split page: a short column with one Google button, and from LG today’s pick beside it. |
| [Badge](components/badge.html) | A small non-interactive label for status or a count. |
| [Bottom navigation](components/bottom-navigation.html) | Four tabs fixed to the foot of the phone screen: Today, Ahead, Plans, Household. |
| [Button](components/button.html) | Pill-shaped actions: continue, save, add, delete. One Spring primary per view. |
| [Card](components/card.html) | A bordered surface that groups one thing and its actions. |
| [Checkbox](components/checkbox.html) | A yes or no, or any number of picks from a short list. |
| [Collection source](components/source-panel.html) | How a Today carousel takes its events from collections: which ones, how they combine, how many, and the order families will see. |
| [Container, grid and stack](components/container-grid-stack.html) | Layout primitives: centre, stack, wrap and grid. |
| [Description list](components/description-list.html) | Labels and their values, such as the facts Fonti holds about a household. |
| [Dialog](components/dialog.html) | A modal for one short task or one decision: a sheet on phones, centred on larger screens. A yes or no question is a small card in the middle of any screen. |
| [Divider](components/divider.html) | A hairline between groups, optionally labelled “or”. |
| [Empty state](components/empty-state.html) | What shows when there is nothing yet: why, and what to do next. |
| [Error page](components/error-page.html) | A view that could not load, with what is safe and one way to recover. |
| [Form field](components/form-field.html) | The label, control, help and error that travel together. |
| [Form layout](components/form-layout.html) | How fields, groups, errors and actions stack into a form. |
| [Inline message](components/inline-message.html) | A short line of help or status right where it applies. |
| [Link](components/link.html) | Underlined text that takes you somewhere: a listing, a licence, another page. |
| [List](components/list.html) | A vertical run of similar items, each with a title and a line of detail. |
| [Menu](components/menu.html) | A short list of actions that drops from a button. |
| [More tab](components/more-tab.html) | The fifth place in Fonti’s phone bar. It holds Sources and Admins in a small menu, so Collections fits beside Events, Carousels and Home page. |
| [Pagination](components/pagination.html) | Moves between pages of a long list. |
| [Panel](components/panel.html) | A subtle rounded fill behind a landmark, with no border or shadow. |
| [Progress bar](components/progress-bar.html) | A thin bar showing how far a task has gone. |
| [Radio group](components/radio-group.html) | Exactly one choice from a few, all visible. |
| [Select](components/select.html) | One choice from a longer list, using the platform's own picker. |
| [Sidebar navigation](components/sidebar-navigation.html) | The left rail from 768px: wordmark, four destinations and whose household this is. |
| [Skeleton](components/skeleton.html) | Grey shapes that hold the place of content while it loads. |
| [Skip link](components/skip-link.html) | The first thing Tab reaches: jump past navigation to the content. |
| [Source attention](components/source-attention.html) | The sources a person should look at, worst first, each with its one action. |
| [Source list](components/source-list.html) | Every source Fonti reads, with its schedule, last run, status, live events and health. |
| [Spinner](components/spinner.html) | A turning ring for a short wait with no known length. |
| [Status flag](components/status-flag.html) | One or two words that say the state or kind of the thing beside it. |
| [Status pill](components/status-pill.html) | A green inline confirmation that something worked, placed where it happened. |
| [Switch](components/switch.html) | An on or off setting that applies straight away. |
| [Table](components/table.html) | Rows and columns for comparing the same facts across several items. |
| [Tabs](components/tabs.html) | Underlined tabs that switch panels on one page. |
| [Text field](components/text-field.html) | One line of typed text: a first name, an age, a place. |
| [Textarea](components/textarea.html) | Several lines of text. |
| [Toast](components/toast.html) | A short confirmation that floats above the page, with an optional way to act on it. |
| [Tooltip](components/tooltip.html) | A few words that name or explain a control on hover or focus. |

## Patterns

| Pattern | Covers |
|---|---|
| [Content and tone](patterns/content.html) | Warm, plain and honest: short sentences, real reasons, no filler and no hype. |
| [Data tables and lists](patterns/tables.html) | Fonti shows its data as lists: plan rows by week, a card per day ahead, and event and member rows in Admin. |
| [Dialogs and overlays](patterns/dialogs.html) | A dialog for a short task or a confirmation: a bottom sheet on phones, centred from tablet up. |
| [Empty and error states](patterns/empty-states.html) | Nothing to show is a normal day, not a failure. A failure says what is safe and how to try again. |
| [Feedback and loading](patterns/feedback.html) | Say what is happening next to where it happens: skeletons while reading, a busy button while writing, a toast once it is done. |
| [Forms](patterns/forms.html) | One group of related questions at a time in setup, one short sheet for a plan. Validation on submit, answers never lost. Changing an answer clears its error. |
| [Navigation and page structure](patterns/navigation.html) | Four destinations, a rail on wide screens and tabs on phones. Setup is a straight line with Back. |
| [Notifications](patterns/notifications.html) | Toasts confirm what just happened. A banner slot is reserved for lasting conditions; no mock uses it yet. |
| [Source manager](patterns/source-manager.html) | The Sources screen for a large catalog: overview, views and collections, search, chips, groups, marks and actions on many sources at once. |

## Drift log

| Mock | Issue | Resolution |
|---|---|---|
| All mocks | Linked a vendored copy of the base files in `docs/mocks/assets/base`. | The mocks now link this design system; the copy is gone. |
| pages/dashboard/default | Running jobs showed "…" for events written. | Shows "—" until the run ends. |
| dialogs/source-drawer/* | The source address sat between the header and the body, which pushed the body down. | It sits inside the drawer header. |
| pages/sources/default | A view’s count wrapped one digit to a line beside its options menu, and the score bands broke “scored” mid-word. | `.sm-count` no longer shrinks; `.sm-bands a` has a minimum width and normal wrapping. |
| pages/sources/selected at 320px | The bulk bar sat over the bottom bar, and “Sort” broke over two lines. | Below 768px `.sm-bulk` and `.sm-moving` sit above the bottom bar; `.sm-view` labels don’t wrap. |

## Verification

- `python .claude/skills/extracting-design-systems/scripts/check_design_system.py docs/design-system`: 0 errors.
- `python .claude/skills/extracting-design-systems/scripts/check_contrast.py docs/design-system/tokens/tokens.css`: every pair passes in both themes.
- `python .claude/skills/writing-html-mocks/scripts/check_mocks.py docs/mocks`: 0 errors after the mocks were pointed here.
- Screenshots reviewed: index, the color foundation and Fonti component pages at 360 and 1280 px, light and dark.

## Changelog

- 17 December 2026: adopted the base design system; kept the 45 components Fonti's mocks use; added 22 Fonti components.
- 18 December 2026: added the source manager (L2-063 to L2-076): 5 components (source marks, filter chips, bulk action bar, views and collections panel, group header) and the source-manager pattern.
- 18 December 2026: added tags (L2-077, L2-078): the 3 components tag pill, colour swatches, tag list, and the twelve `--color-tag-*` tokens with their primitives, from the Tags design. Tags joined the sidebar and the More tab.
- 18 December 2026: added Find by tag (L2-079): the 2 components tag finder, record list, the outline on a tag pill that a search asked for, and the link on a Manage tags pill that finds its records.
- 18 December 2026: added merging and deleting a tag (L2-082): the component tag change summary, the Merge and Delete actions of a tag list row with the danger pair on Delete, and the icons for merge, delete and “into”.

### Tutti (L2-101)

Extended the agent banner examples for waiting, execution location and completion. Agent settings reuse existing fields, radios and status badges. Token values are unchanged.
