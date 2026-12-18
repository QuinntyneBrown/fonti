# Merge and delete tags

## Overview

[Manage tags](../manage-tags/README.md) lists the owner's tags and creates and edits them. Two names for one thing, such as `Drop-ins` and `Drop-in`, still split what [Find by tag](../find-by-tag/README.md) finds, and a tag that is no longer wanted can only be taken off each record by hand. This feature adds the two actions that remove a tag from the catalog: merging it into another tag, and deleting it. Neither removes a source, a job run or a campaign. It sits in the Catalog subsystem.

- **merge** — every record that held the merged tag holds the destination instead, once, and the merged tag is removed
- **merged tag** — the tag the owner chose the action on; it is removed
- **destination** — the tag chosen in **Merge into**; it stays, with its own ID, name, colour and description
- **delete** — the tag and every assignment of it are removed; every record stays
- **record** — a source, a job run or a campaign; each is counted once however many tags it holds
- **shared records** — the records that hold both the merged tag and another tag
- **reference** — a `tag=` filter in a saved view that names a tag: the view **needs** the tag, or **leaves it out** with `!`
- **use** — what the dialogs must know before the owner confirms: the shared records, and the saved views that reference the tag

Removing a tag from one record is a different thing: it removes one assignment and keeps the tag ([Share tags across the catalog](../share-tags/README.md)).

### One save

A merge moves assignments, rewrites saved views and removes a tag. A delete removes assignments and a tag. Each is one `SaveChangesAsync` on one catalog context, which SQLite runs as one transaction: all of it is kept or none of it. A merge that fails half-way would leave records with neither tag, so nothing is written before everything is ready to be saved.

### What a deleted tag leaves behind

A saved view names a tag by its name, in its `tag=` filter (L2-069). When the tag is deleted the view keeps the filter exactly as it was saved.

- A view that **needs** the tag finds no source afterwards, because no source holds a tag of that name. Removing the filter instead would show every source, which is the silent broadening L2-082 forbids.
- A view that **leaves the tag out** no longer leaves any source out, because none holds it. This cannot be avoided: the sources it hid are no longer marked. The delete dialog names each such view and says so before the owner confirms.

A filter is a name, so a tag made later with the same name is found by the view again. A `tag:` word in a saved search is text the owner typed and is never rewritten, as with a rename.

## Description

### Domain — `src/backend/Fonti.Domain`

- **`SavedView`** — `RenameTag(from, to)` already rewrites the `tag=` filter when a tag is renamed. It now also names a tag once: after a merge, a view that named both tags would otherwise name the destination twice. Two values are the same when their lookup names and their `!` match. `ReferenceTo(lookup)` answers how the view references a tag: `TagReference.Needs`, `TagReference.LeavesOut`, or null when its `tag=` filter does not name it. A view that both needs a tag and leaves it out needs it: it finds nothing.

### Application — `src/backend/Fonti.Application/Tags`

- **`ITagRemover`** — the port for the three operations, apart from `ITagStore` so that the store of slice 1 stays as it is.
  - `UseAsync(number)` answers a `TagRemovalUse`: for each other tag, how many records hold both, and the saved views that reference the tag. Null when there is no such tag.
  - `MergeAsync(number, into)` answers a `TagMergeResult`: `Merged`, `NoTag` or `NoDestination`.
  - `DeleteAsync(number)` answers a `TagDeleted`: how many sources, jobs and campaigns lost the tag, and the saved views that reference it. Null when there is no such tag.
- **`TagRemoval`** — the three use cases the API calls. It reads the tag numbers from the IDs, refuses a merge of a tag into itself with "Choose another tag to merge into.", turns `NoDestination` into "The tag to merge into is no longer there." and a missing tag into `NotFoundException` with "No tag with that ID.". After a merge it answers the destination as `GET /api/tags` lists it, with its new use.
- **`TagUseView`**, **`SharedTagView`**, **`ViewReferenceView`** and **`TagDeletedView`** — what the API answers.

### Infrastructure — `src/backend/Fonti.Infrastructure/Catalog`

- **`CatalogTagRemover`** — implements the port with LINQ over `CatalogContext`, so `FakeCatalog` runs it in tests.
  - `UseAsync` joins the tag's assignments to the other assignments of the same records, by kind and record ID, and counts them by tag. It reads the saved views and asks each for `ReferenceTo`.
  - `MergeAsync` reads both tags, the merged tag's assignments, and the keys of the destination's assignments. For each assignment it removes the row and, unless the record already holds the destination, adds one for the destination at the same position. An assignment's key holds its tag's number, so a row is replaced rather than changed. It calls `SavedView.RenameTag(merged lookup name, destination name)` on every view, removes the merged tag and saves once.
  - `DeleteAsync` counts the tag's assignments by kind, reads the views that reference it, removes the assignments and the tag and saves once. The assignments are removed by name rather than left to the cascade, so that the fake catalog and SQLite do the same.
- No migration: the tables of slice 1 already hold everything.

### API — `src/backend/Fonti.Api/TagEndpoints.cs`

Each route needs the session, and the two that change the catalog need the request token (L2-052).

| Route | Answer |
|---|---|
| `GET /api/tags/{id}/use` | 200 with `{ "shared": [{ "id": "tag_0007", "records": 1 }], "views": [{ "name": "Peel drop-ins", "leavesOut": false }] }`. 404 with "No tag with that ID." |
| `POST /api/tags/{id}/merge` with `{ "into": "tag_0007" }` | 200 with the destination as `GET /api/tags` lists it. 400 with "Choose another tag to merge into." or "The tag to merge into is no longer there." 404 with "No tag with that ID." |
| `DELETE /api/tags/{id}` | 200 with `{ "sources": 3, "jobs": 3, "campaigns": 1, "views": [] }`. 404 with "No tag with that ID." |

### Frontend — `src/frontend/projects`

- **`@fonti/api`, `tag-removal.ts`** — `TagRemovalApi` with `use(id)`, `merge(id, into)` and `remove(id)`, and the DTOs `TagUseDto`, `ViewReferenceDto` and `TagDeletedDto`. A refused or failed change throws `TagRefused`, as creating and editing a tag do.
- **`@fonti/components`** — the icon set gains `merge`, `trash` and `arrow-right`. `fn-dialog` gains `locked`: while it is set, Escape and Close leave the dialog open, which both dialogs use while a change is being saved. The styles of the tag change summary are in `fonti.css`.
- **`@fonti/tags`**
  - **`ManageTags`** — each row gains **Merge into another tag** and **Delete** after Rename or edit, and emits `merge` and `remove` with the tag. `focusRow(index)` puts the focus on the Find records link of the row now at that place, or the last row, and answers whether there was one.
  - **`MergeTagDialog`** — reads the tag's use when it opens. It lists every other tag by name in **Merge into**, starts on the tag whose name is the same but for a final "s", and writes the sentence from the tag's total use and the records it shares with the chosen destination. Merge is disabled while the use is read, when it could not be read, and when there is no other tag. It sends one request while busy and keeps the dialog open with the reason when it fails.
  - **`DeleteTagDialog`** — says what loses the tag from the numbers the list already holds, reads the tag's use for the saved views that reference it, and names each. Keep it has the focus first. Delete tag is disabled until the views are read.
  - **`tag-removal.ts`** — the words: `mergeEffect`, `deleteEffect`, `nearestTag`, and `swapped(filter, from, into)`, which makes a Find by tag filter use the destination.
  - **`TagsPage`** — opens the two dialogs, and after either succeeds changes the search of `FinderState` (the destination in place of the merged tag, or the deleted tag removed), updates the list it holds, reads the tags again, shows the toast and moves the focus to the row that took the tag's place, or to New tag when no row is left.

### Decisions

- One request reads what both dialogs need, when a dialog opens. Changing the destination then changes the sentence at once, with no request for each choice. The answer lists only the tags that share a record with the tag, so it is small however many tags there are.
- The delete dialog takes its three numbers from the list the page already read, and waits for the saved views before Delete tag can be chosen. A delete must never be confirmed before the owner has been told which views it changes.
- Merge keeps the position the merged tag had among a record's tags. A record that held both keeps the destination where it was.
- The destination is the tag chosen in Merge into, as the design has it. To keep the other name, the owner merges the other way, or renames the destination afterwards.
- Fonti keeps no record of merged IDs. A link to Find by tag kept from before a merge names a tag that is gone and opens without it, as L2-079 already says for a deleted tag. The search that is open when the merge happens is rewritten, and so is its address.
- An Undo of a bulk action (L2-070) puts back the names each source had. If one of those names was merged or deleted meanwhile, Undo makes a new tag of that name, Slate and with no description, on those sources only. Undo is offered for 30 seconds, and putting back what the owner had is what it promises.
- The CLI has no command for a tag itself yet, so merging and deleting are done in the web interface, as creating and editing are.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-082` | `L1-022` | The owner shall merge one tag into another and delete a tag from Manage tags, each in one save, told beforehand what will change, and without losing a source, a job run or a campaign. |
| `L2-077` | `L1-022` | A record shall hold a tag once, and removing a tag from one record shall keep the tag. |
| `L2-078` | `L1-022` | Manage tags shall show every tag with its use, which a merge or a delete changes at once. |
| `L2-079` | `L1-022` | A search in Find by tag shall follow a merged tag to its destination and go on without a deleted tag. |
| `L2-069` | `L1-020` | A saved view that filters by a tag shall follow a merge to the destination, and shall keep its filter when the tag is deleted. |
| `L2-070` | `L1-020` | Undo of a bulk action shall put back the tag names each source had, whatever became of those tags. |
| `L2-058` | `L1-019` | The dialogs and the row actions shall fit every width from 320 px. |
| `L2-059` | `L1-019` | The dialogs and the row actions shall work with a keyboard and a screen reader in both themes. |
| `L2-052` | `L1-010` | The API shall answer only a signed-in session, and a change only with the request token. |

## Diagrams

The context and the containers are those of [Manage thousands of sources](../manage-sources/README.md): the owner, the browser, the CLI, `Fonti.Api` and the catalog.

### Components

The component view shows the two dialogs, the three routes and what they reach. Both dialogs read the tag's use before the owner can confirm.

![C4 component view: merge and delete tags](diagrams/c4-component.png)

### Class structure

The class diagram shows the new port with its results, the use cases, and what a saved view gained.

![Class diagram: merge and delete tags](diagrams/class-structure.png)

### Behaviour — merge two tags

The sequence shows Drop-ins merged into Drop-in: the use is read, the sentence is written, and the assignments, the saved views and the tag change in one save.

![Sequence diagram: merge two tags](diagrams/sequence-merge-tags.png)

### Behaviour — delete a tag

The sequence shows a tag that a saved view references being deleted: the view is named before the owner confirms, and keeps its filter.

![Sequence diagram: delete a tag](diagrams/sequence-delete-tag.png)
