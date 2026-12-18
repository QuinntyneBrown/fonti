# Manage thousands of sources

## Overview

A campaign that runs for days fills the catalog with thousands of sources. A list of 50 rows with tabs and three menus (L2-055) is not enough to judge, sort out and fix a catalog of that size. This feature gives the owner the tools to do so on the Sources screen: a search with field syntax, filters that take several values and "not", sorting and grouping, the owner's own marks on each source, a quality score, collections and saved views, actions on many sources at once with Undo, drag and drop, a catalog overview, a Troubleshoot screen and a Compare screen with possible duplicates. It sits in the Catalog subsystem beside discovery and review, and builds on the Sources screen and source drawer of [Browse and act in the web interface](../../web/browse-and-act/README.md).

- **owner's marks** — favourite, rating, tags, note and visibility that only the owner sets; discovery, jobs and campaigns never change them
- **visibility** — owner's record of whether what a source holds may be shared beyond this computer: `unknown`, `public` or `private`
- **quality score** — number from 0 to 100 made of reliability, yield, freshness and completeness over the last 30 days of job runs
- **criteria** — tab, search, filters, ranges and sort of the Sources screen, held in its address query
- **collection** — named list of sources that the owner keeps by hand, in the owner's order
- **saved view** — named address query that shows a search, filters, sort, grouping and columns again
- **built-in view** — saved view that every catalog has and that cannot be renamed or deleted
- **bulk action** — one action on the sources named, or on every source the criteria match
- **undo snapshot** — marks or collection contents taken before a bulk action, which the browser sends back to put them back
- **troubleshooting flag** — owner's mark that a source needs work, apart from the attention Fonti sets (L2-035)

The backend, the CLI and the frontend are built to this document. The Magic Patterns design is [Source Manager](https://www.magicpatterns.com/os/x5xh1yNnzwQoHNnx86mf3S), with the screens Overview, Sources, Source, Troubleshoot, and Compare & Duplicates. The implementation differs from it on purpose in these ways, and [design-parity](../../../design-parity.md#source-manager) lists the rest:

- It keeps the app's side rail and puts views and collections in a panel of the Sources screen, not in a second navigation.
- It keeps the source drawer rather than a full source page.
- It keeps 50 rows a page (L2-060).
- It scores 4 parts, not more (L2-064 and the "Source quality" decision in `docs/specs/L2.md`).

## Description

### Domain — `src/backend/Fonti.Domain/Sources`

- **`Source.Marks.cs`** — the partial part of `Source` that holds the owner's marks. `FoundAt` is set by discovery. `RecoveredAt` is set in `Source.Ran` when a run succeeds after one or more that failed. `Favourite`, `Rating` (1 to 5 or null), `Tags`, `Note` with `NoteChangedAt`, `Visibility`, `ScoreSetTo` with `ScoreReason`, `Troubleshooting`, `SnoozedUntil` and `TroubleshootingLog` (newest first) are the owner's. Each change is a method that returns the refusal in words, or null:
  - `Tags` holds the names of the source's tags. The catalog keeps them as assignments of shared tags, which `CatalogSourceStore` reads and writes: see [Share tags across the catalog](../share-tags/README.md) (L2-077).
  - `Tag` keeps a tag through `TagNamed`: trimmed, inner spaces collapsed, capitals kept, matching `^[\p{L}\p{N}][\p{L}\p{N} \-]{0,59}$` (lower case and 40 characters until [Manage tags](../manage-tags/README.md)). A tag already held is not an error. A source holds at most 20 tags (`MostTags`). A broken rule answers `TagRule`, "Use 1 to 60 letters, digits, spaces or hyphens.".
  - `Rate` takes 1 to 5 or null. `WriteNote` takes at most 2,000 characters and removes a blank note. `SetScore` takes 0 to 100 with a reason of 1 to 200 characters, or null to go back to the computed score.
  - `Flag` sets the troubleshooting flag and logs its note, if any. `Unflag` clears the flag and the snooze. `LogTry` adds a dated entry of 1 to 2,000 characters. `Snooze` sets or clears `SnoozedUntil`. `MarkFixed` clears the attention and the flag and logs "Marked fixed".
  - `Marks` takes an `OwnerMarks` snapshot. `Restore(marks, only)` puts back every mark, or only the `MarkField` given. Restoring `Troubleshooting` also restores the snooze.
- **`OwnerMarks`** — record of the marks a bulk action can change: favourite, rating, tags, visibility, troubleshooting flag and snooze. Equality compares the tags in order. **`MarkField`** names the one mark an action changed: `Favourite`, `Rating`, `Tags`, `Visibility`, `Troubleshooting` or `Snooze`.
- **`Visibility`** — `Unknown`, `Public`, `Private`. Every source starts `Unknown`. It is a record for the owner, not a control: the output is the same for a private source (L2-074).
- **`TroubleshootingEntry`** — record of a time and a text.
- **`QualityScore`** — `From(RunStats, now)` returns null when no run finished in the window. Otherwise it computes 4 parts, each a percentage rounded half away from zero:
  - reliability = worked ÷ finished, weight 0.40
  - yield = written ÷ worked ÷ 20, capped at 1, weight 0.25
  - freshness = 1 up to 7 days after the last run that wrote events, falling evenly to 0 at 30 days, weight 0.20
  - completeness = written ÷ read, weight 0.15

  `RunStats` carries `Finished` (cancelled runs left out), `Worked`, `Read`, `Written`, `WithEvents` and `LastWroteAt`.
- **`Collection`** — `col_{Number}`, a `Name` of 1 to 60 characters (`NameOf`), a `Position` in the owner's list and `SourceIds` in the owner's order. `Add` appends the sources it does not hold yet. `Remove` takes sources out. `Order` puts the IDs given first and keeps the rest after them.
- **`SavedView`** — `view_{Number}`, a `Name`, a `Query` of at most 2,000 characters and a `Position`.

### Application — `src/backend/Fonti.Application/Sources`

- **`SourceCriteria`** — reads the Sources screen's address query, so the list, a bulk action, an export and a saved view mean the same sources.
  - It reads the `tab`, `search` and `page`, and the filter keys `state`, `type`, `topic`, `category`, `health`, `visibility`, `favourite`, `troubleshooting`, `tag`, `collection`, `rating`, `domain` and `access`.
  - Each filter key takes comma-separated values, and a leading `!` makes a value "not". Enumerated keys accept only their own values and answer 400 otherwise.
  - It also reads the ranges `scoreMin`/`scoreMax`, `foundFrom`/`foundTo` and `ranFrom`/`ranTo`, and `sort`, one of `name`, `score`, `rating`, `found`, `ran`, `failures` and `events`, with a leading `-` to sort down.
  - `OrderedBy` names the collection whose own order the list follows: a single collection chosen with no sort. `Only(filter)` keeps one filter, to count it alone. `GroupKeys` lists `state`, `type`, `health`, `visibility`, `topic`, `domain`, `tag`, `collection` and `rating`.
  - `SourceHealthState` is `Working`, `Failing`, `Attention` or `NeverRun`.
- **`SourceSearch`** — parses the search into `Term`s. A plain word looks in the name, address, tags, note and last error. `"a phrase"` matches only text as written. `name:`, `url:`, `domain:`, `tag:`, `note:` and `error:` search one field. `-word` leaves out the sources that hold the word. `Fold` takes off case and accents. An odd number of quotes makes the whole search plain words, with `Plain` set so the screen can say "Searched as plain words". `Match` also returns the fields other than the name and address that matched, for the row to name.
- **`SourceFacts`** — one source with its last result, its `SourceRunFacts`, its `QualityScore` and its collections. `EffectiveScore` is `ScoreSetTo`, or else the computed total. `Health`, `Domain` (the host without `www.`), `ValuesOf(key)`, `SearchIn(field)` and `LabelOf` give what filters, groups and the search read.
- **`SourceCatalog`** — `ReadAsync` reads every source, every collection and the run facts, and builds one `SourceFacts` for each source. `ScoresAtAsync(at)` computes each source's score as it stood at a past time, for "what changed".
- **`RunFactsCache`** — a singleton that keeps the last `IRunStore.FactsAsync` result. It reads the facts again when `VersionAsync` changes, when a minute has passed, or when the clock goes back. `VersionAsync` is the newest run number and the count of ended runs. Lists, groups and counts therefore cost a read of the sources, not a read of 100,000 runs.
- **`SourceViews`** — reads the screen in memory from `SourceCatalog`.
  - `ListAsync` filters, counts each tab, searches, sorts and pages 50 rows. A source with no value sorts last either way, then by name. With no sort the list is in the order the sources were found, or in the collection's order. When nothing matches, `FilterCounts` gives how many sources each filter alone would match.
  - `MatchAsync` returns every match, for bulk actions and exports. `GroupAsync(criteria, by, then)` returns `SourceGroup`s with a label, a count, an average of the effective scores and how many need attention, nested one level. A source with two tags or topics is in both groups. A source with none is in `none`.
  - `OverviewAsync(since)` returns `SourceOverview`: totals, working, failing, awaiting review, never run, public, private, unknown, 5 score bands and unscored. With `since` it adds `SourceChanges`: found, started needing attention, recovered, and score moved by 20 or more.
  - `TroubleshootAsync` returns those needing attention, failing longest first, then those flagged, leaving out the snoozed. `DuplicatesAsync` returns sets of sources, not rejected, that share a domain, best score first.
  - `ExportAsync` writes `ExportedSource`s with no notes and no secrets. It leaves out private sources unless asked and says how many it left out.
  - `FindAsync` adds the score parts, `RunStats`, the note, the log, the snooze, `RecoveredAt`, the collections and the `SameDomain` neighbours to the drawer's `SourceDetails`.
- **`SourceBulk`**
  - `DoAsync(BulkAction)` takes the IDs given, or the sources `MatchAsync` finds for the query, and does one of `favourite`, `unfavourite`, `rate`, `tag`, `untag`, `note`, `visibility`, `collect`, `uncollect`, `flag`, `unflag`, `log`, `snooze`, `approve`, `reject`, `retire` and `run`. A value no source could take, such as a bad tag, a rating outside 1 to 5 or a reject with no reason, is refused with 400 before anything changes.
  - The changes go through `ISourceStore.ChangeManyAsync` in one save. `approve`, `reject` and `retire` use the same `Source` methods as one source does (L2-009, L2-010, L2-025). `run` queues each source through `JobActions`.
  - `BulkResult` gives the count changed, a `BulkFailure` (ID, name, reason) for each source that refused, and a `BulkUndo`. For a mark action the `BulkUndo` holds each changed source's `OwnerMarks` before the action and the `MarkField` it changed. For `collect` and `uncollect` it holds the collection's `SourceIds` before the action. For an action that Undo does not cover it is null: `note`, `log`, `approve`, `reject`, `retire` and `run`.
  - `UndoAsync` puts back only that field on those sources, or the collection's contents. `KeepAsync(kept, others)` rejects each other source with "Duplicate of <source-id>".
- **`Collection.Order(ids)`** puts the sources named in that order in the places they already hold, so reordering a page or a search leaves the other sources where they were.
- **`SourceOrganiser`** — lists, creates, renames, deletes and reorders collections and saved views. It refuses a name already used, case ignored, with "There is already a collection called <name>." or "There is already a view called <name>.". A view's query is checked by `SourceCriteria.Parse` and kept without its page. A view whose query no longer reads counts 0. It offers 6 built-in views, which cannot be changed:

  | ID | Name | Query |
  |----|------|-------|
  | `favourites` | Favourites | `favourite=true` |
  | `troubleshooting` | Needs troubleshooting | `troubleshooting=true` |
  | `failing` | Failing | `health=attention,failing` |
  | `review` | Awaiting review | `state=proposed` |
  | `private` | Private | `visibility=private` |
  | `undecided` | Awaiting a visibility decision | `visibility=unknown&access=signIn,apiKey` |
- **Ports** — `ICollectionStore` and `IViewStore` (list in order, add at the end, change, delete, order). `ISourceStore.ChangeManyAsync(ids, change)` changes many sources in one save and returns the reason for each source left as it was, including "No source with that ID.". `IRunStore.FactsAsync(since, until)` and `VersionAsync()` feed `RunFactsCache`.

### Infrastructure — `src/backend/Fonti.Infrastructure/Catalog`

- **`CatalogSourceStore.ChangeManyAsync`** loads the sources by number, without their topics, which no bulk change uses, applies the change to each and saves once. On a `DbUpdateConcurrencyException`, such as a job that changed one of them first, it reads them again and decides again, up to 5 attempts.
- **`CatalogRunStore.FactsAsync`** reads the window's job runs in one query, and the events each source ever wrote in a grouped query. It builds `RunStats`, the events written and the last error by source. **`VersionAsync`** reads the newest run number and the count of ended runs.
- **`SqliteCatalogStamp`** reads SQLite's `PRAGMA data_version` on a connection of its own that never writes. The number changes whenever any other connection commits, from this process or from a `fonti` command, and reading it costs microseconds. `SourceCatalog` keeps every source and its facts in `SourceSnapshot` while the stamp stays the same, and for at most a minute, so the Sources screen's searches, filters, sorts and groups work in memory (L2-076). `CatalogWarmer` in `Fonti.Worker` reads it when `fonti serve` starts and every 30 seconds, which reads the catalog again only when the snapshot is out of date. Tests replace the stamp with one that changes on every read.
- **`CatalogCollectionStore`** and **`CatalogViewStore`** keep `Collections` and `SavedViews`, ordered by `Position`, then `Number`. `OrderAsync` renumbers the positions.
- **`CatalogContext`** maps the new `Source` columns. Times are stored as Unix milliseconds. `Tags`, `TroubleshootingLog` and `Collection.SourceIds` are JSON columns, and `Visibility` is a kebab-case name defaulting to `'unknown'`. Collection and view names have unique indexes. The migration `Migrations/20261218111905_SourceManagement.cs` adds the columns and the 2 tables.

### API — `src/backend/Fonti.Api`

`SourceEndpoints` answers the reads:

| Endpoint | Answer |
|----------|--------|
| `GET /api/sources?…` | A `SourcePage` for the criteria |
| `GET /api/sources/groups?…&group=&then=` | `{ groups }` |
| `GET /api/sources/overview?since=` | A `SourceOverview` |
| `GET /api/sources/troubleshoot` | The troubleshooting queue |
| `GET /api/sources/duplicates` | The duplicate sets |
| `GET /api/sources/export?…&ids=&includePrivate=` | A `SourceExport` |
| `GET /api/sources/{id}` | The drawer's `SourceDetails` |

`SourceManagementEndpoints` answers the changes:

| Endpoint | Answer |
|----------|--------|
| `POST /api/sources/bulk` | Takes `{ ids \| query, action, value }` and answers a `BulkResult` |
| `POST /api/sources/undo` | Takes the `BulkUndo` back and answers `{ undone }` |
| `POST /api/sources/{id}/score` | Sets or clears the owner's score with its reason |
| `POST /api/sources/{id}/fixed` | Marks the source fixed |
| `POST /api/sources/{id}/keep` | Takes `{ others }` and keeps this source among possible duplicates |
| `GET`, `POST /api/collections` | Lists or creates collections; a new one answers 201 |
| `POST /api/collections/order` | Reorders the collections |
| `PUT`, `DELETE /api/collections/{id}` | Renames or deletes a collection; a delete answers 204 |
| `POST /api/collections/{id}/order` | Reorders the sources in a collection |
| `GET`, `POST /api/views`, `POST /api/views/order`, `PUT`, `DELETE /api/views/{id}` | The same for saved views |

A single source's marks in the drawer use `bulk` with one ID. A refusal is a 400 problem whose title is the rule. A missing source or collection is a 404.

The server keeps no undo state. The `BulkUndo` goes to the browser in the result and comes back unchanged, so Undo works for whatever the browser still holds. The browser offers it for 30 seconds or until the next action (L2-070).

### Frontend — `src/frontend/projects`

- **`api` library** — `SourcesApi` gains a typed call and DTO for each endpoint above: bulk, undo, score, fixed, keep, groups, overview, troubleshoot, duplicates, export, collections and views. `SourceQuery` gains every key of `SourceCriteria` plus `group` and `then`.
- **Sources screen** — the `sources` library's `SourcesPage` gains these parts:
  - **Overview strip** — `GET /api/sources/overview`. Each number links to the list filtered to it. Each change since the last visit links to `?changed=found|attention|recovered|scoreMoved&since=<time>`, which the server filters by the rule the overview counts with. The time of the last visit is kept in `localStorage`. The changes since then are shown only when a last visit is stored (L2-073).
  - **Side panel** — the built-in views, the saved views and the collections, each with its count. Each is a drop target, and each list is reorderable by drag or with Alt+Arrow keys. A changed saved view offers "Save" and "Save as new view".
  - **Search box** — takes the field syntax, offers the last 10 searches, highlights what matched, names a field the row does not show, and says "Searched as plain words".
  - **Filter chips** — one chip per filter, each with "not" and a remove button, then "Clear all" and the number that match. When nothing matches, each filter shows its count alone with a way to remove it.
  - **Toolbar** — group, then group, sort, fields and density. Fields and density are kept in `localStorage`. Everything else lives in the address, so a copied address or a reload shows the same list (L2-066).
  - **Rows** — selectable one at a time, as a range with Shift, as the page, or as "Select all N matching". All N sends the query, not the IDs.
  - **Bulk action bar** — a confirm dialog before reject, retire or any action on more than 50 sources. A toast says how many changed and lists each failure with its reason. Undo shows in the toast while the `BulkUndo` holds.
  - **Keyboard shortcuts** — `/` search, `j`/`k` move, `x` select, Enter open, `f` favourite, `t` flag, and `?` lists them. None fires while typing in a field.
  - **Drag and drop** — HTML5 drag and drop says "Moving N sources" and which places accept them. Places that refuse them say so. "Move to…" does the same from the keyboard, and the live region announces the result (L2-071).
- **Source drawer** — `SourceDrawer` gains these sections:
  - score and health, with the 4 parts, their weights and figures, and "Set by you" with the reason
  - marks: favourite, rating, tags, notes, visibility and collections
  - the troubleshooting log
  - the other sources on the same domain
  - "Previous" and "Next" through the current results

  Closing the drawer keeps the scroll position, the selection and the expanded groups.
- **`/sources/troubleshoot`** — one source at a time from `GET /api/sources/troubleshoot`, with the error, the last 10 runs and the last good run. Its actions are Previous/Next, Run now, Snooze, Mark fixed, and "What you've tried", which logs an entry.
- **`/sources/compare`** — 2 to 4 sources side by side, with the best value of each row said in words. A private source carries a "Private" label in words. The Duplicates tab lists `GET /api/sources/duplicates` and keeps one source of a set.
- **States** — every state named in L2-076 criterion 4 is shown at every width from 320 px, in both themes. The screens compose only `@fonti/components` and reach the API only through `@fonti/api`.

### Tests

- **`tests/Fonti.Domain.Tests/Sources/SourceMarksTests.cs`** — tags, ratings, notes, visibility, the owner's score, flagging, marking fixed, recovery, and restoring all marks or one.
- **`tests/Fonti.Domain.Tests/Sources/QualityScoreTests.cs`** — not scored, 100, the weights, and a source that never wrote an event.
- **`tests/Fonti.Api.Tests/Acceptance/SourceManagementTests.cs`** — bulk marks and Undo, all matches across pages, partial failures, a refused tag, scores and sorting, the owner's score, search, filters with "not", counts when nothing matches, nested groups, the overview and its changes, the troubleshooting queue, duplicates and keep, and export.
- **`tests/Fonti.Api.Tests/Acceptance/CollectionsAndViewsTests.cs`** — collection order, used names, renaming and deleting, undoing a removal, saved and built-in views, and reordering views.
- **`tests/Fonti.Cli.Tests/Acceptance/SourceMarksCommandTests.cs`** — `fonti source <source-id>` with `--favourite`, `--rating`, `--tag`, `--untag`, `--note` and `--visibility`, and a refused mark that changes nothing (L2-063 criterion 4).
- **`tests/Fonti.Api.Tests/Acceptance/LiveStreamTests.cs`** — a mark set in another tab or terminal is sent on the live stream.
- **Timing** — backend tests may not measure time, so the limits of L2-064, L2-067, L2-070 and L2-076 were measured by hand, as [Performance](#performance) shows.
- **Playwright** — `source-management.spec.ts` (the Sources screen: marks, search highlight, filters, groups, views, collections and their order, bulk actions with Undo, drag and drop, shortcuts, overview, export, fields and density, Previous and Next), `source-marks.spec.ts` (the drawer), `troubleshoot.spec.ts` and `compare.spec.ts`. The new screens are in the axe and 320 px checks of `accessibility.spec.ts`.

### Performance

Measured on 18 December 2026 by hand, with a release build of `fonti serve` on a Windows laptop that other builds were also using, on a catalog of 10,000 sources and 100,000 runs:

| What | Target | Measured |
|---|---:|---:|
| `GET /api/sources`: a page, a search, filters with a sort | 300 ms | 13–145 ms |
| `GET /api/sources/groups`, by topic then health, or by visibility | 300 ms | 17–44 ms |
| A search in a collection of 10,000 sources | 300 ms | 184–259 ms |
| The first read after the catalog changed | 1 s | 0.41–0.44 s |
| The first read after `fonti serve` starts | 1 s | 0.13 s |
| `GET /api/sources/overview` with a last visit | 1 s | 0.42–0.58 s |
| A tag, a favourite or a visibility on all 10,000, as one bulk action | 5 s | 1.2–3.5 s |
| Undo of a favourite on all 10,000 | 5 s | 1.1 s |
| Adding all 10,000 to a collection | 5 s | 0.9 s |

Before the snapshot, each read took 0.4–0.6 s, and a bulk action 5–8 s, most of it spent finding missing IDs by comparing every pair. Without `CatalogWarmer`, which reads the catalog when `fonti serve` starts, the first read took 2.2 s.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The text states each requirement in short form; the acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-063` | `L1-020` | The owner shall keep a favourite, a rating, tags, notes and a visibility on each source, which discovery, jobs and campaigns never change. |
| `L2-064` | `L1-020` | Each source that has run shall have a quality score from 0 to 100 from reliability, yield, freshness and completeness over 30 days, which the owner may set by hand with a reason. |
| `L2-065` | `L1-020` | The search shall find every word in the name, address, tags, notes or last error, with quoted text, field prefixes and `-` to leave out. |
| `L2-066` | `L1-020` | The Sources screen shall filter by state, type, topic, category, health, visibility, favourite, troubleshooting, tag, collection, rating, score and dates, with "not", chips and "Clear all", kept in the address. |
| `L2-067` | `L1-020` | A list shall sort by name, score, rating, found, last run, failures and events, and group by one field or two, with counts, average score and attention, within 300 ms. |
| `L2-068` | `L1-020` | The owner shall create, rename, delete and reorder collections of sources, kept in the owner's order. |
| `L2-069` | `L1-020` | The owner shall save, rename, delete and reorder views, and the screen shall offer 6 built-in views. |
| `L2-070` | `L1-020` | The owner shall select sources, including every match, and act on them together, with a confirmation, a count of what changed, each failure's reason and Undo. |
| `L2-071` | `L1-020` | The owner shall drag selected sources onto collections, tags, visibilities and groups, and reorder by drag, with a keyboard alternative. |
| `L2-072` | `L1-012` | The owner shall flag sources for troubleshooting, log what was tried, and work through them one at a time on the Troubleshoot screen. |
| `L2-073` | `L1-020` | The Sources screen shall show an overview of the catalog and what changed since the owner's last visit. |
| `L2-074` | `L1-021` | Each source shall have a visibility of public, private or unknown, shown in words, and exports shall leave out private sources unless asked. |
| `L2-075` | `L1-020` | The owner shall compare 2 to 4 sources side by side and keep one of a set of possible duplicates. |
| `L2-076` | `L1-019` | The Sources screen shall keep columns and density, keep its state around the drawer, offer keyboard shortcuts, show every state accessibly, and answer within 300 ms on 10,000 sources. |

## Diagrams

### System context

The owner works in the browser on the same computer. Fonti is the only system involved.

![C4 system context: manage thousands of sources](diagrams/c4-context.png)

### Containers

The Angular application keeps display choices in the browser's `localStorage` and everything else in the catalog through the local API.

![C4 container view: manage thousands of sources](diagrams/c4-container.png)

### Components

`SourceEndpoints` answers reads and `SourceManagementEndpoints` answers changes. Both go through `SourceViews`, which reads every source through `SourceCatalog`. `SourceCatalog` reads run facts through `RunFactsCache`, so a list or group does not read the runs table again until a run is added or ends.

![C4 component view: manage thousands of sources](diagrams/c4-component.png)

### Class structure

The domain holds the owner's marks, the score and the collection and view types. The application turns the address into `SourceCriteria`, builds `SourceFacts` for each source, and acts on them through `SourceBulk` and `SourceOrganiser`.

![Class diagram: manage thousands of sources](diagrams/class-structure.png)

### Behaviour — a bulk action on every matching source, with Undo

"Select all N matching" sends the query, not the IDs, so sources on other pages change too. The action saves once and reports each refusal. The `BulkUndo` it returns puts back only the tags, leaving any other mark changed since then as it is.

![Sequence diagram: tag every matching source, then Undo](diagrams/sequence-bulk-undo.png)

### Behaviour — group a filtered list

The search, filters and grouping live in the address. `SourceViews` groups the matching sources in memory, from run facts that `RunFactsCache` keeps until a run is added or ends. An expanded group then lists its sources 50 at a time.

![Sequence diagram: group a filtered list by topic, then health](diagrams/sequence-group.png)
