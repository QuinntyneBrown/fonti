# Share tags across the catalog

## Overview

A tag began as a name kept on one source (L2-063). Nothing held the tag itself, so a tag could not carry a colour or a description, could not outlive its last source, and could not mark a job run or a campaign. This feature makes a tag a record of the catalog, shared by every record it is put on, and upgrades a catalog made before it without losing a tag or its order. It sits in the Catalog subsystem beside [Manage thousands of sources](../manage-sources/README.md), whose search, filters, groups, saved views, bulk actions and Undo read and write source tags as before.

- **tag** — record with an ID that never changes, a display name, a lookup name, a colour, an optional description, a creator and a creation time
- **lookup name** — the display name in lower case; two tags never share one
- **record** — a source, a job run or a campaign: the three kinds of thing a tag can be put on
- **assignment** — one tag on one record, named by the record's kind and ID, with its place in that record's order
- **legacy tags** — the JSON list of names in the `Tags` column of `Sources`, which held a source's tags before this feature
- **upgrade** — the step that turns legacy tags into tags and assignments when a catalog is opened

The feature has no screen of its own. The Sources screen, the source drawer and `fonti source` look and behave as they did. The Tags screen, its name rules and merging are later features that build on this one.

## Description

### Domain — `src/backend/Fonti.Domain/Tags`

- **`Tag`** — the tag. `Number` is the key and `Id` is `tag_` and the number in four digits. `Name` is shown; `LookupName` is `Tag.LookupOf(Name)` and is how a name finds its tag. `Colour` is a `TagColour`. `Description` is optional. `CreatedBy` is `Tag.Owner`, the one local owner. `CreatedAt` is null for a tag that came from legacy tags, because no date was recorded. `Tag.NameOf` holds the name rule of L2-063 and `Tag.MostOnARecord` the limit of 20.
- **`TagColour`** — `Spring`, `Sky`, `Amber`, `Plum`, `Clay`, `Slate`. A tag made by tagging a record is `Slate`.
- **`RecordKind`** — `Source`, `Job`, `Campaign`. A job is a run kept in Jobs, named by its run ID.
- **`TagAssignment`** — `Kind`, `RecordId`, `TagNumber` and `Position`. The three first are its key, so a record holds a tag once, and two records of different kinds with the same ID hold different assignments.
- **`Source`** — keeps `Tags` as the display names in order, with `Tag`, `Untag`, `Marks` and `Restore` as before. The names are no longer saved with the source: the store fills them from the assignments and writes them back.

### Application — `src/backend/Fonti.Application/Tags`

- **`ITagStore`** — port over the tag catalog. `ListAsync` returns every tag with how many sources, jobs and campaigns hold it. `OfAsync` returns a record's tags in order. `AssignAsync` finds the tag by lookup name, or adds it, and assigns it at the end of the record's order; it returns the refusal when the record already holds 20. `UnassignAsync` removes an assignment and never a tag.
- **`RecordTags`** — the use cases the API calls. It parses the kind, checks that the record exists through `ISourceStore`, `IRunStore` or `ICampaignStore`, checks the name with `Tag.NameOf`, and calls the port. `TagView` and `RecordTagView` are what it answers.

### Infrastructure — `src/backend/Fonti.Infrastructure/Catalog`

- **`CatalogContext`** — maps `Tag` to the table `Tags`, with a unique index on `LookupName`, and `TagAssignment` to `TagAssignments`, with a foreign key to `Tags` that removes a tag's assignments with it. The `Tags` column of `Sources` stays, mapped as the shadow property `LegacyTags`, and nothing but the upgrade reads it.
- **Migration `AddTagCatalog`** — creates the two tables and changes no row.
- **`TagRows`** — the one place that reads and writes assignments: the names of many records in one query, and making one record's assignments match a list of names in order, adding the tags that are missing.
- **`CatalogSourceStore`** — fills each source's `Tags` from `TagRows` when it reads sources. After a change it compares the names before and after, and writes the assignments of only the sources whose names differ, in the same save as the source. A job or a discovery that saves a source therefore never writes an assignment, even when the owner tagged the source after the job read it (L2-077 criterion 8).
- **`CatalogTagStore`** — implements `ITagStore` with `TagRows`.
- **`ICatalogUpgrade`** and **`SourceTagUpgrade`** — `CatalogMigrator` runs each upgrade after the migrations, inside the same backup, so a failure puts the catalog back (L2-005). `SourceTagUpgrade` reads the sources whose legacy tags are not `[]`, adds each name's tag once, assigns it in the list's order, empties the legacy tags and saves once. A second run finds no legacy tags and writes nothing.

### API — `src/backend/Fonti.Api/TagEndpoints.cs`

Each route needs the session, and each change the request token, as every route does (L2-052). `{kind}` is `source`, `job` or `campaign`.

| Route | Answer |
|---|---|
| `GET /api/tags` | Every tag by name: `id`, `name`, `colour`, `description`, `createdBy`, `createdAt`, `sources`, `jobs`, `campaigns` |
| `GET /api/tagged/{kind}/{id}` | The record's tags in order: `id`, `name`, `colour` |
| `POST /api/tagged/{kind}/{id}` with `{ "name": "…" }` | Assigns the tag, then answers as the `GET` does. 400 with the rule or the limit, 404 for no such record |
| `DELETE /api/tagged/{kind}/{id}/{tagId}` | Removes the assignment, then answers as the `GET` does |

### Decisions

- The assignments are the one place a source's tags are kept. `fonti source --tag`, the drawer, bulk actions and drag and drop all change a `Source` through `ISourceStore`, which writes them.
- The upgrade is code, not SQL in the migration, so that tests cover it with `FakeCatalog`. The migration itself is run by hand against a catalog made by the version before (see `docs/verification.md`).
- The legacy column is kept and emptied rather than dropped: SQLite drops a column by rebuilding the table, and the upgrade needs the column after the migration has run.
- A name kept the lower-case, 40-character rule of L2-063 here. The display name and the lookup name are apart so that a name could later keep its capitals without another migration, which [Manage tags](../manage-tags/README.md) then did.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-077` | `L1-022` | A tag shall be one record in the catalog, shared by the sources, job runs and campaigns it is assigned to, and a catalog made before shared tags shall keep every tag. |
| `L2-063` | `L1-020` | A source's tag shall be kept by the name rule, once per source, at most 20 to a source, and be the owner's alone. |
| `L2-005` | `L1-002` | A failed upgrade shall leave the catalog as it was. |
| `L2-052` | `L1-010` | The API shall answer only a signed-in session, and a change only with the request token. |

## Diagrams

The context and the containers are those of [Manage thousands of sources](../manage-sources/README.md): the owner, the browser, the CLI, `Fonti.Api` and the catalog.

### Components

The component view shows what reads and writes the tag catalog. Every path to a source's tags passes through `CatalogSourceStore`, and every other path through `CatalogTagStore`; both use `TagRows`.

![C4 component view: share tags across the catalog](diagrams/c4-component.png)

### Class structure

The class diagram shows the tag, its assignment and the port.

![Class diagram: share tags across the catalog](diagrams/class-structure.png)

### Behaviour — upgrade a catalog

The sequence shows a catalog made before shared tags being opened, and opened again.

![Sequence diagram: upgrade a catalog](diagrams/sequence-upgrade.png)

### Behaviour — tag a job run

The sequence shows a tag put on one run, which marks no other record.

![Sequence diagram: tag a job run](diagrams/sequence-tag-run.png)
