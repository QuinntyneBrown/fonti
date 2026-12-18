# Edit a tag search as a query

## Overview

[Find by tag](../find-by-tag/README.md) lists sources, job runs and campaigns by the tags chosen in its picker. This feature lets the owner write the same search, and searches the picker cannot make, as text: **Edit as query** puts an editor in place of the picker, and **Back to tags** brings the picker back as it was. It sits in the Catalog subsystem.

- **query** — the text of a search, such as `tags has all ("Prenatal", "Toronto") and (kind = source or status = failed)`
- **condition** — one test in a query: `tags has …`, or `kind`, `title` or `status` with `=`, `!=` or `~`
- **record condition** — the query as a tree that the catalog can run; the `TagCondition` of Find by tag, with three more leaves
- **position** — where in the text a query stops making sense, as the number of the character counted from 1
- **picker's search** — the needed tags, the left-out tags and the match that the pills hold; the editor never changes it

Fonti reads a query in one place, on the server. The screen sends the text and shows the answer or Fonti's words for what is wrong, so the screen and the API cannot disagree. The browser has no parser.

## Description

### The language

```
query     = [ or ]
or        = and { "or" and }
and       = not { "and" not }
not       = "not" not | "(" or ")" | condition
condition = "tags" "has" value
          | "tags" "has" ( "all" | "any" ) "(" value { "," value } ")"
          | ( "kind" | "title" | "status" ) ( "=" | "!=" | "~" ) value
value     = word | '"' text '"'
```

Words of the language are read whatever their capitals. A word is a run of characters other than spaces, parentheses, commas, quotes, `=`, `~` and `!`. In quoted text `\"` is a quote and `\\` a backslash. An empty query is "every record".

### Domain — `src/backend/Fonti.Domain/Tags`

- **`TagCondition`** — gains three leaves beside `HasTag`, `AllOf`, `AnyOf` and `NotOf`. `IsKind(kind)` holds for a record of that type. `Titled(text, whole)` holds when the record's title is the text, or contains it when `whole` is false. `InStatus(text, whole)` holds when the record's status is the text, or contains it. None holds data that is run: each is a value to compare.

### Application — `src/backend/Fonti.Application/Tags`

- **`TagQuery`** — `Parse(text, tags)` turns a query into a `TagCondition`. `tags` gives each tag's number by its lookup name, so a tag is named whatever its capitals and a name that is no tag is refused where it is written. It is a hand-written recursive descent parser over a list of tokens and has no state of its own. `not` binds before `and`, and `and` before `or`. `!=` is `NotOf` around the same leaf as `=`; `kind ~` is `AnyOf` the kinds whose name contains the value. It refuses text over 1,000 characters and nesting over 20 deep, so that neither the parser nor SQLite can be made to recurse without limit.
- **`QueryException`** — an `InvalidInputException` with the `Position` of what is wrong. The first thing wrong is the one reported.
- **`IRecordFinder`** — gains `TagNamesAsync()`, the number of every tag by its lookup name.
- **`RecordQuery`** — carries the names of the profiles by ID in place of the IDs of the profiles the text names, so that a `Titled` leaf can find campaigns too. They are read only when the search has text or the query has a `title` condition.
- **`TagSearch`** — `TagSearchRequest` gains `Query`. When it is given, `FindAsync` parses it and uses the condition in place of `TagCondition.Chosen`; `has`, `not` and `match` are not read. The text, the kinds, the counting and the paging are the same code as before, so they apply to a query's result unchanged.

### Infrastructure — `src/backend/Fonti.Infrastructure/Catalog`

- **`TagConditionSql`** — first folds the condition for the kind being read: `IsKind` becomes "everything" or "nothing", and `AllOf`, `AnyOf` and `NotOf` around those are simplified, so the three queries of a search each see only what applies to their table. `Titled` and `InStatus` go to `RecordFieldSql`.
- **`RecordFieldSql`** — `Titled`, `InStatus` and `Names`, which says whether a kind can have a status the text names. A title is compared with `LIKE` and an escape character, with the value as a parameter: a source by its name, a job by its source's name, a campaign by the profiles whose name matches. A status is turned into the statuses of that kind whose name is, or contains, the value, and each of those into the same test that `CatalogRecordFinder` uses to show it: a source that needs attention or its state, a run's result, a campaign's state. A status that no record of the kind can have matches nothing. Both become `Number IN (SELECT …)`, as `HasTag` does.

No query text reaches SQL: the parser accepts only the fields and operators of the grammar, and every value is a parameter of a LINQ query.

### API — `src/backend/Fonti.Api/TagEndpoints.cs`

| Method and route | Use case | Answers |
|---|---|---|
| `GET /api/tagged?query=&search=&kinds=&page=` | `TagSearch.FindAsync` | `TaggedPage`, or 400 with what is wrong in `title` and where in `position` |

The errors are: "No tag called “…”", "Unknown field “…”. Use tags, kind, title or status", "This quote is never closed", "The query ends too early", "Expected a field, found “…”", "Expected a value, found “…”", "Expected a value at the end", "After tags, write has, has all or has any", "After kind, write =, != or ~" (so with `title` and `status`), "kind is source, job or campaign", "Expected “(” to start a list of tags", "Expected “)” to close the list", "Expected “)” to close this group", "Expected AND or OR before “…”", "Unexpected “…”", "Keep the query to 1,000 characters or fewer." and "Nest groups and NOT at most 20 deep."

### Frontend — `src/frontend/projects`

- **`@fonti/api` `tagged.ts`** — `TaggedSearch` gains `query`, the text or null. With a query, `find` sends `query` and leaves out `has`, `not` and `match`. A 400 with a `position` throws `SearchFailed` with `refused`: Fonti's words and the position.
- **`@fonti/tags` `tag-filter.ts`** — `expression(filter, name)` writes the picker's search as a query, or nothing when no tag is chosen. `queryLine` shows it.
- **`FinderState`** — gains `query`, null while the picker shows, kept in the address as `query`. The picker's `has`, `not` and `match` stay in the address beside it, which is what **Back to tags** returns to: `setQuery(null)` only drops `query`.
- **`QueryEditor`** (`fn-tag-query`) — the label, **Back to tags**, the editor, the alert and the hint. It takes the text and what is wrong, emits each change of the text, and can be given the focus. It knows nothing of the search.
- **`FindByTag`** — shows the picker or the editor. **Edit as query** calls `setQuery(expression(filter))` and puts the focus in the editor; **Back to tags** calls `setQuery(null)` and puts it on Edit as query. Each change of the text is a new search, sent as it is typed, and an answer that a newer request has overtaken is dropped, as before. A refused query keeps the last answer but hides it behind **Fix the query to see results**, with 0 in the three numbers; the next answer shows again. In query mode the summary is "3 records match the query" and no tag in a row is outlined.

### Decisions

- **One parser, on the server.** A second parser in the browser would have to agree with the first on every edge, for ever. The cost is that an error shows after a round trip on loopback, a few milliseconds.
- **The tags are resolved while parsing.** The first thing wrong in the text is then the one reported, whether it is a tag that does not exist or a missing parenthesis, as the design does.
- **The query extends `TagCondition`, not a second filter.** Counting, paging, the text and the kinds already work on it.
- **The editor does not change the picker.** A query can say what pills cannot, so nothing is converted back; the picker's search simply waits in the address.
- **The fake API of the browser tests has no parser.** It answers the exact queries the tests type from a table, so it cannot drift into a second definition of the language. The grammar is proved by the backend's acceptance tests.
- **Sources' search (L2-065) is untouched.** `SourceCriteria` and its `tag:` terms are a different language for a different list.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-081` | `L1-022` | Find by tag shall take its search as a typed query with tags, kind, title and status, and say what is wrong with one it cannot read, and where. |
| `L2-079` | `L1-022` | The text search, the record types and the pages shall apply to the records a search finds. |
| `L2-060` | `L1-011` | A search shall be filtered in the catalog before it is paged and answer within 300 ms. |
| `L2-058` | `L1-019` | The screen shall fit every width from 320 px. |
| `L2-059` | `L1-019` | The screen shall work with a keyboard and a screen reader in both themes. |
| `L2-052` | `L1-010` | The API shall answer only a signed-in session. |

## Diagrams

The context and the containers are those of [Manage thousands of sources](../manage-sources/README.md).

### Components

The component view shows the editor, the one route and the parser between them.

![C4 component view: edit a tag search as a query](diagrams/c4-component.png)

### Class structure

The class diagram shows the parser, the record condition and what runs it.

![Class diagram: edit a tag search as a query](diagrams/class-structure.png)

### Behaviour — open the editor and run a query

The sequence shows the picker's search becoming a query, and a typed query finding records.

![Sequence diagram: run a query](diagrams/sequence-query.png)

### Behaviour — a query that cannot be read, and back to tags

The sequence shows an error with its position, its correction, and the picker's search coming back.

![Sequence diagram: refuse and return](diagrams/sequence-refuse.png)
