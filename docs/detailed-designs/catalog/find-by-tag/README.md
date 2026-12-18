# Find by tag

## Overview

[Share tags across the catalog](../share-tags/README.md) let a source, a job run and a campaign hold the same tag, and [Manage tags](../manage-tags/README.md) added the Tags screen. This feature builds the screen's first tab, **Find by tag**, which lists sources, job runs and campaigns together by the tags they hold. It sits in the Catalog subsystem.

- **record** — a source, a job run (a run kept in Jobs) or a campaign
- **needed tag** — a tag a record must have to be found
- **left-out tag** — a tag that removes every record that holds it; it always wins
- **match** — All of them (a record holds every needed tag) or Any of them (at least one)
- **tag condition** — the search over tags as a tree of "has this tag", "all of", "any of" and "not"
- **text** — what the owner typed in "Search titles and tags"
- **kind toggles** — Sources, Jobs and Campaigns, each switched on or off by itself
- **finder state** — the needed and left-out tags, the match, the text, the kinds and the page, kept in the address

Editing a record's tags beside a result is [its own feature](../edit-record-tags/README.md), and so are [typing the search as a query](../query-tags/README.md) and [merging or deleting a tag](../merge-delete-tags/README.md). This design leaves a place for each: a row has a slot for actions, the server filters by a tag condition that a parsed query can build, and the finder reads its tags from the page, which reloads them after any change.

## Description

### Domain — `src/backend/Fonti.Domain/Tags`

- **`TagCondition`** — what a record's tags must satisfy. `HasTag(number)` holds for a record with that tag. `AllOf(conditions)` holds when every one does, and for everything when it has none. `AnyOf(conditions)` holds when at least one does. `NotOf(condition)` holds when it does not. `TagCondition.Chosen(needed, leftOut, any)` builds the condition of the pill finder: all or any of the needed tags, and not each left-out tag. With no needed tag it is only the exclusions, so a search with nothing chosen finds everything.

### Application — `src/backend/Fonti.Application/Tags`

- **`IRecordFinder`** — the port that reads records by their tags. `TagsAsync(numbers)` says which of some numbers are tags. `CountAsync(query)` returns how many sources, jobs and campaigns match, and whether the catalog holds no record at all. `ListAsync(query, kind, skip, take)` returns one kind's matching records in order: sources by name, jobs and campaigns from the newest. Both filter in the catalog, before anything is paged.
- **`RecordQuery`** — a `TagCondition`, the text, and the IDs of the profiles whose name contains the text, because a campaign is titled by its profile and profiles are files, not rows.
- **`FoundRecord`** — a record as the list shows it: kind, ID, title, status, context, a count, a time, whether it is private, and its tags in order.
- **`TagSearch`** — the use case behind `GET /api/tagged`. `FindAsync(request)` turns tag IDs into numbers and refuses one that is not a tag or that is on both sides. It counts the three kinds, lays the kinds that are switched on end to end as one list, and reads only the part of each kind that falls on the requested page. A page is 50 rows. It names each campaign by its profile.
- **`TaggedPage`** — the answer: `sources`, `jobs` and `campaigns` (counted before the kind toggles), `matching` (the kinds that are on), `empty` (the catalog holds no record at all), `page`, `pages` and `rows`.

### Infrastructure — `src/backend/Fonti.Infrastructure/Catalog`

- **`CatalogRecordFinder`** — implements `IRecordFinder` with LINQ that SQLite runs. Each kind is one query on its own table, so no record can show twice. The text keeps a source whose name contains it, a job whose source's name contains it, a campaign whose profile was named, or any record that holds a tag whose name contains it. A page's tags are read in one more query per kind.
- **`TagConditionSql`** — turns a `TagCondition` into a predicate on a record's number. `HasTag` becomes `Number IN (SELECT CAST(substr(RecordId, 5) AS INTEGER) FROM TagAssignments WHERE Kind = … AND TagNumber = …)`, which SQLite evaluates once and probes for each row; `AllOf`, `AnyOf` and `NotOf` become `AND`, `OR` and `NOT`. `NumberIn` reads the number in a record's ID (12 in `src_0012`); `CatalogContext` maps it to that SQL, and the in-memory catalog of the tests runs it as C#.

### API — `src/backend/Fonti.Api/TagEndpoints.cs`

| Method and route | Use case | Answers |
|---|---|---|
| `GET /api/tagged?has=&not=&match=&search=&kinds=&page=` | `TagSearch.FindAsync` | `TaggedPage`, or 400 with "No tag with that ID.", "A tag can be needed or left out, not both.", "Match is all or any." or "A record type is source, job or campaign." |

`has` and `not` are tag IDs separated by commas. `match` is `all` (the default) or `any`. `kinds` is the record types whose rows are wanted, all three by default. The route reads only and needs a signed-in session (L2-052).

### Frontend — `src/frontend/projects`

- **`@fonti/api` `tagged.ts`** — `TaggedApi.find(search)` and the DTOs `TaggedPageDto`, `TaggedRecordDto` and `TaggedSearch`. A request with no answer throws `SearchFailed` with `offline` set, so the screen can tell the two failures apart.
- **`@fonti/tags` `tag-filter.ts`** — `TagFilter` is the needed tags, the left-out tags and the match, as plain data, with the functions that change it (`need`, `leaveOut`, `drop`, `dropLast`, `keep`) and read it (`queryLine`, `summary`). Nothing in it knows about a component.
- **`FinderState`** — holds the `TagFilter`, the text, the kinds and the page as signals read from the address (`has`, `not`, `match`, `q`, `kinds`, `page`), and writes each change back to it. It is provided by `TagsPage`, so it outlives a change of tab. Its own changes replace the address rather than add to the history.
- **`TagPicker`** (`fn-tag-picker`) — the box, the chosen tags and the list. It takes the tags and a `TagFilter` and emits the changed `TagFilter`. The list opens when the box is focused or typed in, and closes on Escape, on a choice and when the focus leaves. It keeps only what is its own: the typed text, whether the list is open and which row is highlighted.
- **`RecordList`** (`fn-record-list`) — the rows. It takes the rows, the needed tags and the text, and an optional template for a row's actions.
- **`FindByTag`** — the tab. Once the tags are read it drops a chosen tag that is no longer one, so a search survives a tag that was merged or deleted. It shows the match, the picker, Popular and the query line, the kind toggles and the search, the summary, the list and the pages, and tells the five states apart. It asks `TaggedApi` again whenever the finder state, the tags or a live update changes, and drops an answer that a newer request has overtaken.
- **`record-words.ts`** — a record's status in words and its tone, its context line and the route that opens it.
- **`ManageTags`** — a tag's pill becomes a link, "Find records tagged …", to `/tags?has=<id>`. The address carries nothing else, so `FinderState` reads that tag alone.

### Decisions

- **The search is kept in the address.** Opening a record leaves the Tags screen; the address is what brings the search back, and it also survives a reload. Sources does the same (L2-055).
- **Filtering is in the catalog, by a tag condition.** The pill finder needs only all, any and not, but a tree costs little more and lets a parsed query use the same port without a second filter model.
- **One query per kind, laid end to end.** A page is found from three counts, with no `UNION` and no sort across kinds. The counts are needed anyway for the three toggles.
- **A job's title is its source's name and a campaign's is its profile's name.** That is how Jobs and Campaigns name them. A campaign's context starts with "Campaign 3", which tells two campaigns of one profile apart.
- **The list of tags is a grid, not a list box.** Each row has two actions, and a list box option cannot hold buttons that a screen reader reaches.
- **No migration.** `TagAssignments` already has what the search reads.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-079` | `L1-022` | Find by tag shall list sources, job runs and campaigns by the tags they must have and the tags to leave out, with a text search, totals for each kind and pages of 50. |
| `L2-077` | `L1-022` | A tag shall be one record shared by every record it is assigned to, and an assignment shall belong to one record. |
| `L2-074` | `L1-021` | A private source shall keep its "Private" label wherever it is listed. |
| `L2-060` | `L1-011` | With 10,000 sources and 100,000 runs a screen shall be usable within 1 second and a search shall answer within 300 ms. |
| `L2-058` | `L1-019` | The screen shall fit every width from 320 px. |
| `L2-059` | `L1-019` | The screen shall work with a keyboard and a screen reader in both themes. |
| `L2-052` | `L1-010` | The API shall answer only a signed-in session. |

## Diagrams

The context and the containers are those of [Manage thousands of sources](../manage-sources/README.md): the owner, the browser, the CLI, `Fonti.Api` and the catalog.

### Components

The component view shows the tab, its state, the one new route and what they reach.

![C4 component view: find by tag](diagrams/c4-component.png)

### Class structure

The class diagram shows the tag condition, the port and the use case.

![Class diagram: find by tag](diagrams/class-structure.png)

### Behaviour — find records by two tags, leaving one out

The sequence shows a search from a click in the list of tags to the rows.

![Sequence diagram: find records](diagrams/sequence-find.png)

### Behaviour — open a record and come back

The sequence shows why the search survives leaving the screen.

![Sequence diagram: open and return](diagrams/sequence-open-return.png)
