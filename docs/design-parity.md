# Design parity

How the mocks, the design system and the Angular components compare with the Magic Patterns design. The design is [Fonti Data Mining Hub](https://www.magicpatterns.com/os/x5xh1yNnzwQoHNnx86mf3S), design "Fonti Brand", screen "Wordmark & Logo". It is a brand sheet: it sets the logo, colours, type, top bar and terminal banner. It has no designs for the individual screens, apart from the design "List Filters", whose screens "Sources" and "Jobs" set the filter menus beside each list's search, and the design "Source Manager", whose screens Overview, Sources, Source, Troubleshoot and Compare & Duplicates set how a large catalog is managed (L2-063 to L2-076).

Mocks and components link the same files in [design-system](design-system/README.md), so a change there reaches all three.

## Status

| Part of the design | Where it lives | Status |
|---|---|---|
| Colour: Ink, Spring, Spring bright, Paper, Night | `tokens/tokens.css` | Matches |
| Mark, wordmark and lockups (horizontal, stacked, one colour) | `.mark` and `.wordmark` in `assets/components.css`, `fonti-logo`, `fonti-mark` | Matches |
| App icon and favicon | `assets/app-icon.svg`, `src/frontend/projects/fonti/public` | Matches |
| Type: Inter Tight, Inter, JetBrains Mono | `tokens/tokens.css`, `assets/fonts` | Matches |
| Connection indicator | `.conn` in `assets/fonti.css`, `connection-indicator` | Matches |
| Navigation: surfaces, current item, weights, corners | `.side-nav`, `app-shell`, `sidebar-navigation` | Matches, in a side rail (see below) |
| Terminal banner of `fonti serve` | `Fonti.Cli` | Not yet: `fonti serve` prints its address and sign-in link as plain lines, without the banner |
| List filters | `.filter-menus` and `.filter-menu` in `assets/fonti.css`, `filter-menus`, used by the Sources and Jobs screens | Matches the List Filters design: one pill per menu with its name and choice, accent when chosen, and "Clear filters" once any is chosen. The menus use the browser's own select, so their open list is the system's; on a phone each menu takes the full width |
| Sources and the source drawer | `sources` library, `source-list`, `source-attention`, `recent-runs`, `description-list` (source variant), `dialog` (drawer), `filter-menus` | Built from the HTML mocks. The pages use `pagination` beside "Showing 1–50 of 148" rather than two plain buttons, and the drawer's alerts use `alert` rather than `.adm-alert` |
| Source actions and toasts | `approve-source`, `reject-source`, `retire-source`, `schedule-source` and `generate-adapter` in the `sources` library, composing `dialog`, `radio-group`, `textarea`, `interval-field`, `generation-steps`, `alert` and `toasts` | Built from the dialog and toast mocks. Approve says the source runs once its adapter passes a test, as its schedule isn't known yet, and its toast has no Undo. Retire counts the events written, as the catalog doesn't count upcoming events. A source with no adapter offers no Record fixture, since recording needs an adapter, and one that needs attention offers Test adapter too |
| Jobs and the run page | `jobs` library, `source-list` (runs kind), `stat-row`, `event-table`, `left-out-list`, `description-list`, `run-log`, `progress-bar`, `due-list`, `dialog` and `toasts` | Built from the jobs, run, run-due and cancel-job mocks. The topic menu follows the List Filters design. Not yet: the "Fields not stated" stat, which the run record does not count. A running run shows how long it has run rather than the page it reads, which the record does not keep while it runs. Queued sources lead the list with a disabled Queued action; Run all due with nothing due says "Nothing is due", a state the mocks do not show |
| Campaigns and the campaign page | `campaigns` library, `campaign-card` (stopping and time-up states, level 3 headings in a section), `stat-row`, `coverage-grid`, `progress-bar`, `alert`, `dialog`, `form-field`, `select`, `text-field` and `toasts` | Built from the campaigns, campaign, start-campaign and stop-campaign mocks and the campaign toasts. The coverage grid shows every municipality in a region that scrolls sideways, rather than the first 6 and "19 more". A campaign that stops by itself, such as when the Claude Code agent is not running, says why on its page and in a danger toast with Resume, rather than "stopped by you". Campaign toasts show while a Campaigns screen is open. A finished campaign whose time ran out says "Time is up", a state the mocks do not show. The "Starting" and "Failed" states of the mocks show as Running and Stopped with its reason |
| Profiles, the profile page and Settings | `profiles` and `settings` libraries, `profile-card` (the campaign card's `.camp` styles with a facts list), `description-list`, `category-list`, `chips`, `switch` (now with `describedBy`), `spinner` (now `decorative` beside its own text), `settings-form`, `form-field`, `select`, `text-field`, `alert` and `toasts` | Built from the profiles, profile and settings mocks. A profile file with problems is listed with how many, and its page reads it again every 3 seconds until it is fixed. Settings shows the real paths of the data folder and `config.json`, with the home folder as `~`. A switch that couldn't be saved goes back and says so in a toast, a state the mocks do not show. The Settings fields explain tokens a day, which the mock leaves without help |
| Dashboard and connection banner | `dashboard` library, `run-list`, `stat-row`, `source-attention`, `.banner-slot` in the shell | Built from the HTML mocks, as the design has no screens; the run list reuses the source list's row styles |
| Source Manager: overview, views and collections, chips, marks, bulk actions | `.sm-*`, `.src-marks`, `.src-fav`, `.src-score`, `.src-vis`, `.src-flag`, `.src-tag`, `.src-matched`, `.src-recent`, `.src-row--focused` and `.src-list--dense` in `assets/fonti.css`; the `sources` library and `source-list`; mocks `pages/sources/*`, `dialogs/add-filter`, `save-view`, `new-collection`, `export-sources`, `shortcuts`, `bulk-reject`, `bulk-visibility` | Matches the Sources screen of the design in what it shows, with the differences listed under [Source Manager](#source-manager) |
| Source Manager: Troubleshoot and Compare & Duplicates | Mocks `pages/troubleshoot/*` and `pages/compare/*`, from existing classes | Built as the `/sources/troubleshoot` and `/sources/compare` screens from the design and L2-072 and L2-075, with the differences listed below |
| Tags: the heading, the two tabs, Find by tag, Manage tags and the tag dialog | `.tag-pill`, `.tag-swatches`, `.tag-table`, `.tag-tools`, `.tag-finder`, `.tag-picker`, `.tag-chosen`, `.rec-tools`, `.rec-list`, `.rec-edit`, `.tag-editor` and the `--color-tag-*` tokens in `assets/fonti.css` and `tokens/tokens.css`; the `tags` library, `tag-pill` and `tag-swatches`; mocks `pages/tags/*`, `pages/tags-manage/*`, `dialogs/new-tag/*`, `dialogs/edit-tag/*` and `notifications/tag-toast/*` | Matches the Tags screen of the design for Find by tag, Manage tags and the New tag and Edit dialogs, with the differences listed under [Tags](#tags). Edit tags beside a result matches the design's `edit-tags-popover` scenario, and Edit as query its `query` and `query-error` scenarios. Merge and delete match its Merge and Delete dialogs. The states that screen does not draw are in the design “Tags Additional States”, listed under [Tags states with a design of their own](#tags-states-with-a-design-of-their-own) |
| Agent: status in Settings and the live job banner | `fn-agent-section` in the `settings` library, `agent-banner`, `badge`, `table`, `pagination`, `alert`; mocks `pages/settings/agent-*` and `notifications/agent-banner/*` | Matches the design "Agent" (screens "Agent status" and "Live job banner"): the status pill beside the heading, the facts in a row, the recent jobs table with Queued, Running, Succeeded and Failed pills, and a slim banner with “See jobs”. Intentional differences: Agent is a section at the foot of Settings rather than a tab of its own, as Settings has no tabs. A queued or running job shows no question or search text, because a job's data can hold text from the web and never leaves the server (L2-090); its summary shows once it ends. The campaign page has no list of its discovery searches; the banner names the job running now |

## Colour

| Design | Value | Tokens | Used for |
|---|---|---|---|
| Ink | `#12201E` | `--palette-ink` | Text, wordmark, mark strokes |
| Ink soft | `#2A3936` | `--palette-ink-hover` | Hovered ink |
| Muted | `#5D6B68` | `--palette-ink-soft` | Secondary text |
| Spring | `#0E7C70` | `--palette-spring` | Primary actions, the record square |
| Spring soft | `#D7EDE8` | `--palette-spring-wash` | Accent washes |
| Spring bright | `#3FC2AE` | `--palette-spring-bright` | The accent on dark, the connection dot |
| Paper | `#F6F5F0` | `--palette-paper` | Light background |
| Surface | `#FFFFFF` | `--palette-card` | Cards and inputs |
| Line | `#E2E0D8` | `--palette-line` | Dividers |
| Night | `#0C1514` | `--palette-night-900` | Dark background, app icon |
| Night raised, line, muted | `#15211F`, `#24332F`, `#93A39F` | `--palette-night-800`, `-line`, `-muted` | Dark cards, dividers, secondary text |

## Logo

| Design | Implementation |
|---|---|
| Mark on a 32-unit grid, 3-unit round strokes, 9 × 7.5 record with a 2-unit radius | The same path and rectangle in `.mark` |
| Wordmark at 0.9 of the mark, gap 0.32, tracking −4.5%, a record as the dot of the i | `.wordmark`, where the font size is the height of the mark |
| Stacked: letters at 0.72, gap 0.28 | `.wordmark--stacked` |
| One colour | `.wordmark--mono` |
| 24px mark in the app | `--font-size-wordmark`, in the side rail and the phone header |
| Night tile with a 24% corner radius and the mark at 62% | `assets/app-icon.svg`, `favicon.svg`, `favicon.ico` at 16, 32 and 48px |

## Type

| Design | Tokens | Used for |
|---|---|---|
| Inter Tight, semibold, −2.5% on headings, −4.5% on the wordmark | `--font-family-brand`, `--letter-spacing-tight`, `--letter-spacing-brand` | Wordmark, headings, large numbers |
| Inter, regular and medium | `--font-family-sans` | Interface and body text |
| JetBrains Mono | `--font-family-mono`, `.mono` | Hosts, run and source IDs, logs, JSON |

## Shell

| Design | Implementation |
|---|---|
| The bar is a surface in light and night in dark, with a hairline edge | `--color-bg-rail` on the side rail and the phone header |
| The current item is a paper or raised-night fill, 6px corners, medium weight; the others are regular and muted | `.side-nav a`, `--color-bg-nav-current`, `--radius-sm` |
| A hairline pill with an 8px Spring bright dot and the address in mono | `.conn` |
| Panels have 16px corners, swatches and symbols 8px | `--radius-xl`, `--radius-md` |

## Intentional differences

| Difference | Why |
|---|---|
| A “Local” flag beside the logo in the shell, not in the design | It says that the tool runs only on this computer |
| The sheet’s caption says “−4.5% tracking” for headings too, but its headings are drawn at −2.5% | The implementation follows what is drawn |
| Navigation is a side rail from 768px and a bottom bar below it. The design draws a top bar | `L2-058` asks for Oggio Admin’s side rail. The rail takes the design’s colours, shapes and weights |
| The address is `127.0.0.1:4590`. The design shows port 4317 | `L2-051` sets the port; the design’s is sample data |
| The wrong address page is served by `fonti serve` itself, in system fonts on a plain card, without the side panel | The browser must not load the app for a host name Fonti refuses, so the page has to stand alone (`L2-052`) |
| “Page not found” names the section the address was in, and the button goes back to it. The mock shows the sources case | One page serves every section |
| The indicator also has a “Reconnecting” state | `L2-057` needs one; the design shows only the connected state |
| Extra steps the design does not name: sand, spring deep, control edges, subtle text, and the success, warning and danger colours | The mocks need quiet panels, hover states, 3:1 control edges and status colours. Each is derived from the design's palette and passes WCAG 2.2 AA |

## Source Manager

The design [Source Manager](https://www.magicpatterns.com/os/x5xh1yNnzwQoHNnx86mf3S) has the screens Overview, Sources, Source, Troubleshoot and Compare & Duplicates.

### What matches

| Design | Implementation |
|---|---|
| Counts of the catalog, each opening the sources it counts | `.sm-overview` and `.sm-counts`, with failing in the danger colour and in words |
| Scores in five bands of 20 | `.sm-bands`, a bar and a count for each band |
| Saved views with counts, built-in ones first | The Views panel, `.sm-panel`; built-in views have no options menu |
| Collections with counts and a new-collection button | The Collections panel, with an options menu to rename, move and delete |
| Chips for the filters in use, each removable, with the number that match | `.sm-chips`, `.sm-chip` and `.sm-matching`; a chip can also turn into “is not” |
| Favourite star, score bar, visibility and tags on each row | `.src-marks`: `.src-fav`, `.src-score`, `.src-vis`, `.src-tag`, and `.src-flag` for “Needs troubleshooting” and “Failing for 9 days” |
| A dark bar of actions for the selected sources | `.sm-bulk`, on the inverse surface |
| Troubleshoot: one source at a time, its error, what changed, its runs, the last good output and what you tried | `pages/troubleshoot/default` |
| The words a search matched, highlighted in each row | `<mark>` in the name and the address (`.src-name mark`); a row matched only in a field it does not show says “Matched in note” or “Matched in tags” |
| Compare: sources side by side, score parts, health, review, visibility, and “best” in words | `pages/compare/default`, with a “Best” badge beside each best value |

### Intentional differences in the Source Manager

| Difference | Why |
|---|---|
| The app keeps its own side rail (Dashboard, Sources, Jobs, Campaigns, Profiles, Settings). Views and collections sit in a panel inside the Sources screen, not in the rail | `L2-058` sets the rail; the views and collections belong to the Sources screen only |
| A source opens in the existing drawer, not a full page | `L2-055`; closing it keeps the list as it was (`L2-076`) |
| 50 rows a page, with pages, instead of infinite scroll | `L2-060` |
| The score has four parts: reliability 40, yield 25, freshness 20 and completeness 15. The design has six; there is no duplicate rate and no relevance | `L2-064` |
| Health is Working; Failing (some failures in a row); Needs attention (Fonti stopped running it); or Never run. There is no sparkline | `L2-066` and `L2-035`; the words carry the state |
| Filters are “any within a filter, all across filters”. There is no Match any / Match all toggle | `L2-066` |
| The review drop targets Approve, Reject and Retire, with Make public and Make private, appear in a “Drop to change” panel only while dragging, not in the rail | `L2-071`; they are not places to go, so they show only while they can take a drop |
| The overview counts sit on the Sources screen above the list, not on a separate Overview screen | `L2-073` puts the overview on the Sources screen |

## Tags

The design [Fonti Source Manager → Tags](https://www.magicpatterns.com/os/x5xh1yNnzwQoHNnx86mf3S?file=vnbg3LibxYMgP9DcACSiSy) is one screen with the tabs Find by tag and Manage tags and the dialogs New tag, Edit, Merge and Delete (L2-077, L2-078, L2-079, L2-082).

### What matches

| Design | Implementation |
|---|---|
| The heading “Tags”, a lock, how many tags there are, and New tag, kept on both tabs | `pages/tags` and `pages/tags-manage`; the count is read from the catalog and changes when a tag is created |
| Two tabs, Find by tag first, with an accent line under the current one | `.tabs` with `.tag-tabs`; `/tags` and `/tags?tab=manage` |
| Six tag colours, text on a soft fill, in both themes | `--color-tag-spring-fg` and `-bg` to `--color-tag-slate-fg` and `-bg`, with the design's values |
| The pill | `.tag-pill` with `data-colour` |
| Manage tags: Find a tag with Clear, Sort by Most used, A–Z or Newest, how many are unused | `.tag-tools` |
| A row with the pill, the meaning or “No description” in italics, three numbers, who made it and when, and its actions; stacked with labelled numbers on a phone | `.tag-table`, `.tag-row` and `.tag-count`, stacked below 768 px |
| “No tag name or description contains “…”.” | `pages/tags-manage/no-results` |
| One dialog for New tag and Edit: Name with help and a count out of 60, six round swatches with a tick on the chosen one, “What it means · optional”, a preview, Cancel and Create tag or Save | `dialogs/new-tag` and `dialogs/edit-tag` |
| “Changes show on 7 records.” or “Nothing is tagged with it yet.” when editing | The dialog's description |
| “Give the tag a name.”, “Keep it to 60 characters or fewer.” and “‘…’ already exists.” beside the field, with the button disabled | `dialogs/new-tag/invalid` and `dialogs/edit-tag/invalid` |
| A toast, “Created “…”.” or “Saved “…”.”, and the focus back where it was | `notifications/tag-toast` |
| Find by tag: “Tagged with”, All of them · AND or Any of them · OR, the chosen tags with AND, OR and NOT, the box with its list of up to eight tags with their use, Must have and Leave out, Popular, and the search as a monospace query | `.tag-finder`, `.tag-match`, `.tag-picker`, `.tag-chosen`, `.tag-popular` and `.tag-query`; `pages/tags/default`, `filtered` (the design's `exclude-online`), `any`, `no-tags` and `picking` |
| Sources, Jobs and Campaigns toggles with their numbers, “Search titles and tags” with Clear, and the result in words | `.rec-tools`, `.rec-kind` and `.rec-summary`; `pages/tags/searched` |
| A row with its kind and status, title, context in code type and its tags, those the search asked for first with an accent outline, or “No tags” | `.rec-list`, `.rec-row` and `.tag-pill[data-match]` |
| “Nothing has all of those tags” with Match any of them instead, and “No records match” | `pages/tags/no-match` and `pages/tags/no-results` |
| A tag's pill in Manage tags finds its records | `.tag-find`, a link named “Find records tagged …” |
| **Edit tags** beside each result, a pill-shaped button with a pencil, which opens an editor under its row: as wide as the row's text on a phone, 320px under the button from 768px | `.rec-edit` and `.rec-edit__trigger`; `.tag-editor`; `pages/tags/editing` (the design's `edit-tags-popover`) |
| The editor: the record's title, its tags with remove buttons or “No tags yet”, “Find or create a tag”, up to six tags the record does not hold with their use, the most used first, “Create tag “…”” for a new name, “Up to 60 characters” as a limit, “… is already on this record.”, and the keys in a line at the foot | `.tag-editor__title`, `__held`, `__box`, `__options`, `__note` and `__hint`; `pages/tags/editing-create`, `editing-invalid` and `editing-none` |
| **Edit as query** beside the query line, which puts **Query**, a monospace editor with the focus, a line of what can be written and **Back to tags** in place of the picker, starting from the picker's search with its left-out tags; the text search and the record types stay; “3 records match the query”; what is wrong and “at character 27” in an alert under the editor, with **Fix the query to see results** in place of the rows and 0 in the three numbers | `.tag-query`, `.tag-query__btn`, `.tag-query__text`, `.tag-query__error` and `.tag-query__hint`; `pages/tags/query` and `query-error` (the design's scenarios of those names), `query-generated`, `query-all` and `query-searched` |
| The language: `tags has`, `has all`, `has any`, `kind`, `title` and `status` with `=`, `!=` and `~`, `not`, `and`, `or` and parentheses, and the words of each error | `TagQuery` in `Fonti.Application` reads it; the screen shows Fonti's words |
| Arrows move the highlight, Enter or a comma adds, Backspace in the empty box removes the last tag, Escape or a click outside closes, and the focus goes back to Edit tags | The `tags` library's `RecordTagsEditor` |
| A row's three actions, each an icon button with a name and a tooltip: Rename or edit, Merge into another tag, and Delete, which turns to the danger colours on hover and focus | `.tag-row__acts`; `pages/tags-manage/default` |
| Merge tags: the tag's pill, an arrow, the destination's pill, **Merge into** without the tag itself, starting on the name that differs by a final “s”, and “2 records will change to **Drop-in**. 1 already has both, so it keeps one. **Drop-in** stays; **Drop-ins** is removed.”; Cancel and Merge, which is disabled with no destination | `.tag-merge` and `.tag-effect`; `dialogs/merge-tag/default`, `unused` and `none` |
| Delete ‘…’?: the pill, “3 sources, 3 jobs and 1 campaign will lose this tag.” or “Nothing is tagged with it.”, “Every record stays — only the tag goes.”, **Keep it** focused first and a red **Delete tag** | `.tag-doomed` and `.tag-effect`; `dialogs/delete-tag/default` and `unused` (the design's `delete` and `delete-unused`) |
| Toasts “Merged “Drop-ins” into “Drop-in”.” and “Deleted “Twins”. Every record was kept.”, and the focus on the row that took the tag's place | `notifications/tag-toast/merged` and `deleted` |
| After a merge, a search in Find by tag that used the merged tag uses the destination, as a needed tag if it was on both sides; after a delete the tag leaves the search | `L2-082` |

### Tags states with a design of their own

The Tags screen does not draw these states. They were built from Fonti's own patterns first, and then drawn as built in the design “Tags Additional States”, screen [Tags States](https://www.magicpatterns.com/os/x5xh1yNnzwQoHNnx86mf3S?file=sDxVXgC1b8Liq3eJRLSRoL), in the same project. Its `state` control picks the state; `theme` and `backend` are as on the Tags screen. The Tags screen itself was not changed.

| States of the design | Mocks |
|---|---|
| Manage tags: `manage-loading`, `manage-no-tags`, `manage-load-failed` | `pages/tags-manage/loading`, `empty`, `error` |
| The tag dialog: `dialog-new-saving`, `dialog-new-save-failed`, `dialog-edit-saving`, `dialog-edit-save-failed`, and `dialog-new-characters` for a name with another character. Every one shows the colour's name, “Up to 200 characters.” and the Close button | `dialogs/new-tag/busy`, `failed`; `dialogs/edit-tag/busy`, `failed` |
| Find by tag: `find-empty-catalog`, `find-loading`, `find-offline`, `find-search-failed`, `find-no-records-match`, `find-paging`, `find-open-tag-list` (on a phone, at the phone width) and `find-long-names-and-no-tags` | `pages/tags/empty`, `loading`, `offline`, `error`, `no-results`, `long`, `picking`, `edge` |
| Edit tags beside a result: `editor-saving`, `editor-change-refused`, `editor-offline`, `editor-20-tags`, `editor-name-characters`, `editor-record-with-no-tags`, `editor-record-leaving` and `record-left-the-list` | `pages/tags/editing-busy`, `editing-failed`, `editing-offline`, `editing-full`, `editing-invalid`, `editing-none`, `editing-leaving`, `left` |
| Edit as query: `query-loading`, `query-offline`, `query-unknown-field`, `query-open-quote`, `query-no-results`, `query-too-long` and `query-nested-too-deep` | `pages/tags/query-loading`, `query-offline`, `query-field`, `query-unclosed`, `query-no-results`; the two limits have no mock and use the error line of `query-error` |
| Merge tags: `merge-no-other-tag`, `merge-counting`, `merge-count-failed`, `merge-merging`, `merge-failed` | `dialogs/merge-tag/none`, `loading`, `error`, `busy`, `failed` |
| Delete: `delete-saved-views`, `delete-checking-views`, `delete-check-failed`, `delete-deleting`, `delete-failed`, and the toast `toast-deleted-from-search` | `dialogs/delete-tag/views`, `loading`, `error`, `busy`, `failed`; `notifications/tag-toast/deleted-searched` |

Where the design of these states and Fonti differ:

| Difference | Why |
|---|---|
| The design draws these states in the Source Manager shell, with its saved views, collections and port, and with the buttons of the Tags screen. Fonti has its own side rail and the pill-shaped buttons of the design system | The same differences as for the Tags screen, listed below and under [Intentional differences](#intentional-differences) |
| With `backend` set to offline, the design's shell says “Fonti backend isn’t running” and that edits are queued. Fonti says “Lost connection to Fonti. Retrying…” and queues nothing | The banner belongs to the shell the designs share. The states themselves say what Fonti says |
| Each state is a still picture: its controls do nothing | The states were drawn from the finished screens; how they behave is in the mocks and the tests |

### Intentional differences in Tags

| Difference | Why |
|---|---|
| The lock says “Only you”. The design says “Admin only” | Fonti has one local owner and no roles (L2-052) |
| Every tag was made by “You”. The design names people and an agent | The same local owner model; a tag from before Fonti kept the time shows “You” with no date. Dates read “May 2”, as elsewhere in Fonti, where the design has “2 May” |
| The app keeps its own side rail, with Tags between Campaigns and Profiles, and under More on a phone | `L2-058` |
| Fonti reads the query, not the page, so what is wrong shows when Fonti has answered, and the rows of the last result stay until then. The design reads it in the page as each key is pressed | One reader for the screen and the API, so both find the same records and refuse the same text (`L2-081`) |
| The query is kept in the address as `query`, beside the picker's tags, so the editor survives opening a record and loading the page again. The design keeps it in memory | As the rest of the search is (`L2-079`) |
| The error has an alert icon before its words | Nothing depends on colour alone (`L2-059`) |
| “1 record matches the query”. The design says “1 record match the query” | Grammar |
| A status is written as Fonti's API names it, such as `failed` or `needs-attention`, with a space allowed for the hyphen. The design's example statuses are its own words | The statuses are the catalog's (`L2-081`) |
| A query of more than 1,000 characters, or nested more than 20 deep, is refused. The design has no limit | Fonti sends the query to the catalog (`L2-081`) |
| A query that finds nothing says “Try a wider query, another record type or a shorter search.” The design says “Try fewer tags, …” | A query may have no tags in it |
| Back to tags puts the focus on Edit as query. The design leaves it nowhere | `L2-059` |
| The editor while the result loads, when Fonti does not answer, with an unknown field, with an open quote, with no result and over either limit are not on the Tags screen | They are in [Tags States](https://www.magicpatterns.com/os/x5xh1yNnzwQoHNnx86mf3S?file=sDxVXgC1b8Liq3eJRLSRoL), as `query-loading`, `query-offline`, `query-unknown-field`, `query-open-quote`, `query-no-results`, `query-too-long` and `query-nested-too-deep`; `pages/tags/query-loading`, `query-offline`, `query-field`, `query-unclosed` and `query-no-results` |
| A change in the editor is sent to Fonti and shows once Fonti has kept it, with “Saving…” meanwhile. The design changes its own example data at once | The tags are the catalog's (`L2-080`); a tag shown before it is kept could be one that Fonti refused. `pages/tags/editing-busy`, designed in [Tags States](https://www.magicpatterns.com/os/x5xh1yNnzwQoHNnx86mf3S?file=sDxVXgC1b8Liq3eJRLSRoL) as `editor-saving` |
| “Couldn’t add “…”.” or “Couldn’t remove “…”.” with Fonti's reason, or that Fonti isn't answering, and Try again. The design has no failed change | `L2-080` needs it. It uses the danger alert of Fonti's dialogs; `pages/tags/editing-failed` and `editing-offline`. Designed in [Tags States](https://www.magicpatterns.com/os/x5xh1yNnzwQoHNnx86mf3S?file=sDxVXgC1b8Liq3eJRLSRoL) as `editor-change-refused` and `editor-offline` |
| A record that no longer matches the search keeps its row while its editor is open, and the editor says so. When it closes the row goes and a line above the list says which record left and that the search is unchanged. In the design the row, and the editor with it, goes at once and nothing says why | So that a tag removed by mistake can be put back, and the change is explained (`L2-080`); `pages/tags/editing-leaving` and `left`, designed in [Tags States](https://www.magicpatterns.com/os/x5xh1yNnzwQoHNnx86mf3S?file=sDxVXgC1b8Liq3eJRLSRoL) as `editor-record-leaving` and `record-left-the-list` |
| A record with 20 tags is offered nothing and is told to remove one. The design has no limit | `L2-077`; `pages/tags/editing-full`, designed in [Tags States](https://www.magicpatterns.com/os/x5xh1yNnzwQoHNnx86mf3S?file=sDxVXgC1b8Liq3eJRLSRoL) as `editor-20-tags` |
| “Use letters, digits, spaces or hyphens.” for a name with another character, and the limit reads “Keep it to 60 characters or fewer.” The design accepts any character and says “Up to 60 characters.” | The one name rule and its words (`L2-078`) |
| The options are a list box whose options are the tags themselves, read as “Online, on 4 records”, and the box names the highlighted one. The design puts a button inside each option | A button inside an option cannot be reached by a screen reader (`L2-059`) |
| The tags are offered most used first, then by name. The design leaves ties in the order the tags were made | So that the order is the same after every change |
| Edit tags is named “Edit tags for” and the record's title. The design names every button “Edit tags” | Fourteen buttons with one name cannot be told apart in a list of buttons (`L2-059`) |
| The search is kept in the address, as `has`, `not`, `match`, `q`, `kinds` and `page`. The design keeps it in the page | So that opening a record and coming back, or loading the page again, keeps the search (`L2-079`), as Sources does (`L2-055`) |
| The list of tags under the box is a grid, each row a tag with Must have and Leave out in its cells, and Shift+Enter leaves the highlighted tag out. The design has a list box with buttons inside its options and no key for Leave out | Buttons inside an option cannot be reached by a screen reader (`L2-059`); the grid can, and a keyboard can now leave a tag out |
| Every row shows its kind's icon in a box. The design shows a source's initials | Fonti's sources have no initials anywhere else; the Sources list shows icons |
| Titles, statuses and context are Fonti's: a run is named by its source and a campaign by its profile, with “Campaign 3” in its context; statuses are Healthy, Needs attention, Awaiting review, Succeeded, Failed, Running, Stopped and so on; a job says when it started and what it wrote or why it failed. The design's “Working”, “Degraded”, “Import · …” and campaign names are example data | The records are the catalog's own (`L2-054` to `L2-056`) |
| A private source says “Private” after its status. The design has no private record | `L2-074` |
| Pages of 50 with Previous, Next and “Showing 51–100 of 110,014”. The design lists all 14 | `L2-060`; `pages/tags/long`, designed in [Tags States](https://www.magicpatterns.com/os/x5xh1yNnzwQoHNnx86mf3S?file=sDxVXgC1b8Liq3eJRLSRoL) as `find-paging` |
| A catalog with no records says “Nothing to find yet”; a result that loads shows placeholders; “Couldn’t reach Fonti.” and “Couldn’t search the catalog.” with Try again. The Tags screen has none of these states, and its offline control only changes the shell | `L2-079` needs them. They use the empty states and placeholders of Fonti's other screens; `pages/tags/empty`, `loading`, `offline` and `error`. Designed in [Tags States](https://www.magicpatterns.com/os/x5xh1yNnzwQoHNnx86mf3S?file=sDxVXgC1b8Liq3eJRLSRoL) as `find-empty-catalog`, `find-loading`, `find-offline` and `find-search-failed` |
| “Match any of them instead” is offered only when no record of any kind has all the tags. The design also offers it when the matching kinds are switched off | Switching to Any would not be the remedy there; it says “No records match” and suggests another record type |
| With no other tag, the merge strip says “No other tag” and the dialog says “There is no other tag to merge into.” The design shows an empty select and a sentence with no names | The design's sample always has 14 tags; the words say why Merge is disabled (`dialogs/merge-tag/none`, designed in [Tags States](https://www.magicpatterns.com/os/x5xh1yNnzwQoHNnx86mf3S?file=sDxVXgC1b8Liq3eJRLSRoL) as `merge-no-other-tag`) |
| **Merge into** lists the tags by name. The design lists them in the order they were made | The same order as everywhere a tag is chosen in Fonti |
| The merge sentence first says “Counting the records…”, and “Couldn’t count the records.” with Try again if Fonti does not answer. The design has neither | The design holds every record in the page; Fonti counts them in the catalog, which can hold 110,000 (`L2-060`). `dialogs/merge-tag/loading` and `error`, designed in [Tags States](https://www.magicpatterns.com/os/x5xh1yNnzwQoHNnx86mf3S?file=sDxVXgC1b8Liq3eJRLSRoL) as `merge-counting` and `merge-count-failed` |
| The delete dialog names each saved view that filters by the tag and says what becomes of it, after “Checking your saved views…”, or “Couldn’t check your saved views.” with Try again. The design has no saved views | `L2-082`: a saved view keeps its filter by a deleted tag, so it never silently shows more; the owner is told before confirming. `dialogs/delete-tag/views`, `loading` and `error`, designed in [Tags States](https://www.magicpatterns.com/os/x5xh1yNnzwQoHNnx86mf3S?file=sDxVXgC1b8Liq3eJRLSRoL) as `delete-saved-views`, `delete-checking-views` and `delete-check-failed` |
| The delete toast adds “It left your search in Find by tag.” when the tag was part of the search. The design removes it without a word | The search shows more records without the tag; the owner is told (`notifications/tag-toast/deleted-searched`, designed in [Tags States](https://www.magicpatterns.com/os/x5xh1yNnzwQoHNnx86mf3S?file=sDxVXgC1b8Liq3eJRLSRoL) as `toast-deleted-from-search`) |
| A busy “Merging…” or “Deleting…” button, and “Couldn’t merge the tags.” or “Couldn’t delete the tag.” in the dialog, which stays open. The Tags screen has neither state | `L2-082` needs them. They use the busy buttons and dialog alerts of Fonti's other dialogs; `dialogs/merge-tag/busy` and `failed`, `dialogs/delete-tag/busy` and `failed`. Designed in [Tags States](https://www.magicpatterns.com/os/x5xh1yNnzwQoHNnx86mf3S?file=sDxVXgC1b8Liq3eJRLSRoL) as `merge-merging`, `merge-failed`, `delete-deleting` and `delete-failed` |
| Find records is the pill itself, a link. The design has a separate arrow button that shows on hover | A link that is always visible works by touch and keyboard (`L2-059`); after a merge or a delete the focus goes to it |
| The chosen colour is also named in words beside “Colour” | The swatches have no visible names in the design; the name is there for people who can’t tell the colours apart (`L2-059`) |
| The meaning has help, “Up to 200 characters.” The design has no limit | The catalog needs one |
| A fourth message, “Use letters, digits, spaces or hyphens.” The design accepts any character | A tag is also written in a search, a filter and a saved view, where other characters mean something (`L2-063`) |
| Loading, “No tags yet”, “Couldn’t load the tags.”, a busy Save and “Couldn’t save the tag.” The Tags screen has none of these states | `L2-078` needs them. They use the placeholders, empty states, busy buttons and dialog alerts of Fonti's other screens. Designed in [Tags States](https://www.magicpatterns.com/os/x5xh1yNnzwQoHNnx86mf3S?file=sDxVXgC1b8Liq3eJRLSRoL) as `manage-loading`, `manage-no-tags`, `manage-load-failed`, `dialog-new-saving`, `dialog-edit-saving`, `dialog-new-save-failed` and `dialog-edit-save-failed` |
| The dialog is Fonti's own: a sheet from the bottom on a phone, with a Close button, and the pill-shaped buttons of the design system | The same dialog as everywhere else in Fonti |

## Tutti integration

[Agent runtime](https://www.magicpatterns.com/os/x5xh1yNnzwQoHNnx86mf3S?file=diBkHnskmuehcXKBHVMbJQ) and [Live Tutti banner](https://www.magicpatterns.com/os/x5xh1yNnzwQoHNnx86mf3S?file=vky4xnP3ap6af66V8hEVEk) cover L2-098 and L2-101. Keep Agent in Settings and use the existing forms, badges and live alerts. Give its independent save button a distinct name. The client endpoint reports identity only, so omit runner counts, version and invented timestamps. Describe the environment variable without suggesting a token file. Show the actual executor only after execution starts. Both themes share the responsive layout.
