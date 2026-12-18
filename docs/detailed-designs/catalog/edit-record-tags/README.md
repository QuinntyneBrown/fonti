# Edit a record's tags in Find by tag

## Overview

[Find by tag](../find-by-tag/README.md) lists sources, job runs and campaigns by the tags they hold, and left a place at the end of each row for actions. This feature fills it with **Edit tags**, which changes the tags of that one record without leaving the list or changing the search. It sits in the Catalog subsystem.

- **record** — a source, a job run (a run kept in Jobs) or a campaign
- **editor** — the small dialog that opens under a row, with the record's tags and a box that finds or creates a tag
- **change** — one tag added to the record, or one taken off; each is saved by itself
- **confirmed tags** — the record's tags as Fonti last answered them
- **held row** — the row whose editor is open; it stays in the list even when a newer result no longer has it
- **leaving** — a held row that the newest result no longer has

The backend needs nothing new. [Share tags across the catalog](../share-tags/README.md) already assigns and removes a tag on one record, makes a tag that does not exist as Slate with no description, refuses a 21st tag, and treats a change that is sent twice as one.

## Description

### API — `src/backend/Fonti.Api/TagEndpoints.cs` (unchanged)

| Method and route | Use case | Answers |
|---|---|---|
| `POST /api/tagged/{kind}/{id}` with `{ "name": "…" }` | `RecordTags.AddAsync` | The record's tags in the order they were assigned, or 400 with "Use 1 to 60 letters, digits, spaces or hyphens." or "A record can have at most 20 tags.", or 404 with "No source with that ID." |
| `DELETE /api/tagged/{kind}/{id}/{tagId}` | `RecordTags.RemoveAsync` | The record's tags; a tag it does not hold changes nothing |

Both need a signed-in session and the request token (L2-052). The store finds the tag by its name whatever its capitals, checks the limit and writes the tag and the assignment in one save, so a refused change makes no tag and a repeated one adds nothing.

### Frontend — `src/frontend/projects`

- **`@fonti/api` `record-tags.ts`** — `RecordTagsApi.add(kind, id, name)` and `remove(kind, id, tagId)` return the record's confirmed tags as `TaggedTagDto[]`. A change that is not kept throws `TagChangeFailed` with `reason`, what Fonti said, or `offline` when it did not answer.
- **`@fonti/tags` `tag-offer.ts`** — plain functions with no component. `offer(tags, held, text)` returns what the editor's list shows: up to six tags the record does not hold whose name contains the text, the most used first and then by name; the name a new tag would have, when the text passes the name rule and no tag has it; and otherwise why the text cannot be added. It uses `tagName`, `tagLookup` and `tagNameFault` of `@fonti/api`, the one name rule (L2-078).
- **`RecordTagsEditor`** (`fn-record-tags`) — Edit tags and the editor for one record. It takes the record, every tag, whether it is open and whether it is leaving. It emits `opened`, `changed` with the confirmed tags after each change that Fonti kept, and `closed` once it is shut and no change is still being saved, so a `closed` always follows the last `changed`. It keeps only what is its own: the text, the highlighted option, the change being saved and the change that failed. It sends one change at a time. A failed change is kept so that Try again sends the same one.
- **`RecordList`** — unchanged. `FindByTag` puts an `fn-record-tags` in each row through the list's template for a row's actions.
- **`FindByTag`** — knows which record's editor is open and holds that row. After each `changed` it writes the confirmed tags into the row, tells the page that the tags changed and asks `TaggedApi` again, so the three numbers and the summary are Fonti's. While a row is held, a result without it still shows it, in the place it had. When the editor closes and the result does not have the row, the row goes, a line names the record that left, and the focus moves to the next row's Edit tags if it was inside the editor. The line goes when the search changes.
- **`TagsPage`** — reads the tags again when `FindByTag` says they changed, so the heading's count, Popular, the editor's numbers and Manage tags all follow.

### Decisions

- **A change shows when Fonti has kept it, not before.** A tag drawn early could be one that Fonti refuses, such as a 21st, and the row would then show something that is not in the catalog. The cost is "Saving…" for the length of one local request.
- **The row is held while its editor is open.** The design drops the row as soon as it stops matching, and the editor with it. Holding it lets the owner put back a tag removed by mistake, and gives the editor time to say what will happen.
- **Fonti decides whether the record still matches.** The screen asks the search again after every change and compares the answer with the held row. It never works out the match itself, so the rule lives in one place, `TagSearch`.
- **No change to the backend.** One route already makes the tag and assigns it in one save. A second route to create the tag first would allow a tag with no record when the second request fails.
- **One change at a time.** Two changes in flight could be answered out of order, and the older answer would then be shown as the confirmed tags.
- **The options are a list box.** Each option has one action, so the tags themselves are the options and a screen reader hears each as the box's active descendant. The tag finder's list is a grid because its rows have two actions.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-080` | `L1-022` | Each row of Find by tag shall let the owner add and remove that record's tags in place, create a tag while doing so, and recover from a change that fails. |
| `L2-077` | `L1-022` | An assignment shall belong to one record, a tag made by tagging shall be Slate with no description, and a record shall hold at most 20 tags. |
| `L2-078` | `L1-022` | One name rule shall apply wherever a tag is typed. |
| `L2-079` | `L1-022` | The search shall stay as it was: its tags, text, kinds and page. |
| `L2-063` | `L1-020` | A source's other marks shall stay the owner's and unchanged. |
| `L2-058` | `L1-019` | The editor shall fit every width from 320 px. |
| `L2-059` | `L1-019` | The editor shall work with a keyboard and a screen reader in both themes. |
| `L2-057` | `L1-018` | A source's tags changed elsewhere shall show without loading the page again. |
| `L2-052` | `L1-010` | A change shall need a signed-in session and the request token. |

## Diagrams

The context and the containers are those of [Manage thousands of sources](../manage-sources/README.md): the owner, the browser, the CLI, `Fonti.Api` and the catalog.

### Components

The component view shows the editor, what it is given and the two routes it uses.

![C4 component view: edit a record's tags](diagrams/c4-component.png)

### Class structure

The class diagram shows the editor, the functions behind its list and the API service.

![Class diagram: edit a record's tags](diagrams/class-structure.png)

### Behaviour — create a tag on a record

The sequence shows one change from the key press to the new numbers.

![Sequence diagram: create a tag on a record](diagrams/sequence-create.png)

### Behaviour — a record leaves the result

The sequence shows why the row stays until the editor closes.

![Sequence diagram: a record leaves the result](diagrams/sequence-leave.png)

### Behaviour — a change fails and is tried again

The sequence shows what stays on the screen when Fonti does not answer.

![Sequence diagram: a failed change](diagrams/sequence-retry.png)
