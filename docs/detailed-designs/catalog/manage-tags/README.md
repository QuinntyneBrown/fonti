# Manage tags

## Overview

[Share tags across the catalog](../share-tags/README.md) made a tag a record of the catalog. Nothing could yet show the tags together or change one. This feature adds the Tags screen and its **Manage tags** tab, where the owner sees every tag with how much it is used, and creates a tag or changes its name, colour and meaning once for every record that holds it. It also changes the rule for a tag's name everywhere a tag is typed. It sits in the Catalog subsystem.

- **Tags screen** — the page at `/tags`, with one heading and two tabs
- **Find by tag** — the first tab; in this feature it only says that the finder is not built yet
- **Manage tags** — the second tab, at `/tags?tab=manage`: the list of tags and the tag dialog
- **display name** — a tag's name as the owner wrote it, trimmed, with single spaces and its capitals kept
- **lookup name** — the display name in lower case; two tags never share one, so `EarlyON` and ` earlyon ` are one tag
- **name rule** — 1 to 60 letters, digits, spaces or hyphens, starting with a letter or a digit
- **meaning** — a tag's optional description, at most 200 characters
- **use** — how many sources, job runs and campaigns hold a tag, as three numbers
- **tag dialog** — the one dialog behind both New tag and Rename or edit

Merging and deleting a tag are in [Merge and delete tags](../merge-delete-tags/README.md). Finding records by tag and editing a record's tags in place are other features.

### The name rule changed

Until this feature a tag was kept in lower case and held at most 40 characters (L2-063). It now keeps its capitals and holds up to 60. Matching never looks at capitals. The characters allowed did not change, because a tag is also written in a search as `tag:`, and in a filter and a saved view as `tag=a,b`, where a comma, a colon or an exclamation mark has a meaning.

No catalog is upgraded. A tag kept before the change is in lower case and at most 40 characters long, so it passes the new rule as it is, and its lookup name is what it always was. The owner renames a tag to give it capitals.

## Description

### Domain — `src/backend/Fonti.Domain`

- **`Tag`** — gains the rule and the three changes. `Tag.Longest` is 60 and `Tag.LongestDescription` is 200. `Tag.NameOf` trims the name, turns each run of spaces into one space, and returns it with its capitals, or null when it breaks the rule. `Tag.LookupOf` returns that name in lower case. `Rename` sets `Name` and `LookupName` together. `Recolour` sets `Colour`. `Describe` keeps the meaning trimmed, or none when it is blank, and refuses one that is too long. `Tag.Taken(name)` is the sentence "“…” already exists."
- **`Source`** — `Tag` keeps the display name and compares by lookup name, so tagging with `TORONTO` a source that holds `toronto` changes nothing.
- **`SavedView`** — `RenameTag(from, to)` rewrites the `tag=` filter of the view's query. It replaces each value whose lookup name is `from`, keeps a leading `!`, and leaves every other part of the query as it was. It returns whether anything changed. A `tag:` word inside a saved search is text the owner typed and is left alone.

### Application — `src/backend/Fonti.Application`

- **`ITagStore`** — gains `AddAsync(name, colour, description)` and `ChangeAsync(number, name, colour, description)`. Each answers a `TagChange`: the saved tag, or the display name of the tag that already holds the lookup name. `ChangeAsync` answers null when no tag has the number.
- **`TagCatalog`** — the two use cases the API calls, `CreateAsync` and `EditAsync`, each taking a `TagDraft` of name, colour and description. It checks the name with `Tag.NameOf`, the colour against `TagColour` and the meaning's length, calls the port, and turns a taken name into "“…” already exists." It answers the `TagView` of slice 1, with the tag's use.
- **`SourceCriteria`** and **`SourceViews`** — a `tag` filter value and a source's tags are compared by lookup name, so a filter finds a tag whatever its capitals. A group by tag keeps the display name, which the catalog makes the same on every source.

### Infrastructure — `src/backend/Fonti.Infrastructure/Catalog`

- **`CatalogTagStore`** — `AddAsync` and `ChangeAsync` look for another tag with the same lookup name first and answer its name when there is one. `ChangeAsync` changes the tag and, when its lookup name changed, calls `SavedView.RenameTag` on every saved view, then saves once, so a rename and its views change together or not at all. Assignments name a tag by its number, so no assignment is touched.
- No migration: the tables of slice 1 already hold everything.

### API — `src/backend/Fonti.Api/TagEndpoints.cs`

Each route needs the session and the request token (L2-052).

| Route | Answer |
|---|---|
| `POST /api/tags` with `{ "name", "colour", "description" }` | 201 with the tag as `GET /api/tags` lists one. 400 with the rule that was broken |
| `PUT /api/tags/{id}` with the same body | 200 with the tag. 400 as above, 404 with "No tag with that ID." |

The four refusals are "Use 1 to 60 letters, digits, spaces or hyphens.", "“…” already exists.", "Choose Spring, Sky, Amber, Plum, Clay or Slate." and "Keep the meaning to 200 characters or fewer."

### CLI — `src/backend/Fonti.Cli`

`fonti source <source-id> --tag` uses `Source.Tag`, so it follows the same rule with no code of its own. Its help text says 60.

### Frontend — `src/frontend/projects`

- **`@fonti/api`, `tags.ts`** — `TagDto`, `TagColour`, `TAG_COLOURS`, `TagDraft` and `TagsApi` with `list`, `create` and `edit`. A refused or failed change throws `TagRefused` with Fonti's reason, or none. The name rule lives here once for every feature library: `tagName(text)` trims and collapses spaces, `tagLookup(name)` is the lower-case form, `tagNameFault(text)` says how a name breaks the rule, `tagNameProblem(text, tags, exceptId?)` returns the sentence the dialog shows or null, and `TAG_NAME_MAX` is 60.
- **`@fonti/components`** — `fn-tag-pill` shows a name in a colour. `fn-tag-swatches` is the radio group of six colours. `fn-page-header` gains `locked`, which puts the lock before its subtitle. `destinations` gains Tags between Campaigns and Profiles, so the side rail lists it and the More tab holds it. The icon set gains `pencil`.
- **`@fonti/tags`** — a new feature library, loaded at `/tags`.
  - **`TagsPage`** — the heading, the count, New tag and the two tabs. The tab is kept in the address as `tab=manage`. It reads the tags once, hands them to Manage tags and to the dialog, and reads them again after a save.
  - **`FindByTag`** — the note for the first tab.
  - **`ManageTags`** — Find a tag, Clear, Sort, the unused count and the rows. Searching and sorting are done in the browser over the list already read: a catalog holds tens or hundreds of tags, and each is one short row.
  - **`TagDialog`** — the form. It checks the name with `tagNameProblem` as the owner types, keeps the button disabled while a problem shows, sends one request while busy, and on a refusal keeps every field and shows the reason.
- **`@fonti/sources`** — the tag field of the source drawer checks a name with `tagNameFault` before it asks Fonti, and says `TAG_NAME_RULE`.

### Decisions

- The page reads the whole list with `GET /api/tags` and filters it in the browser. The route already returns every tag with its use from two queries, whatever page any list is on.
- The dialog is told about a duplicate by the list it already holds, and Fonti checks again when it saves. A tag made in another window meanwhile is refused with the same sentence.
- A rename rewrites saved views in the same save rather than making views name tags by ID. The view's query stays the address the Sources screen reads, which L2-069 asks for.
- An Undo taken before a rename names the tag by its old name. Undoing it afterwards puts back a tag with the old name. This is left as it is: Undo is offered for a short time after a bulk action.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. The acceptance criteria are in [`docs/specs/L2.md`](../../../specs/L2.md).

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-078` | `L1-022` | The Tags screen shall list every tag with its use in Manage tags, and create and edit a tag's name, colour and meaning by one name rule. |
| `L2-063` | `L1-020` | A source's tag shall keep its capitals, hold 1 to 60 letters, digits, spaces or hyphens, and match whatever its capitals. |
| `L2-077` | `L1-022` | A tag shall be one record shared by every record it is assigned to, with an ID that never changes. |
| `L2-069` | `L1-020` | A saved view that filters by a tag shall keep showing that tag's sources after the tag is renamed. |
| `L2-058` | `L1-019` | Tags shall be in the side rail and under More in the bottom bar, and the screen shall fit every width from 320 px. |
| `L2-059` | `L1-019` | The Tags screen and the tag dialog shall work with a keyboard and a screen reader in both themes. |
| `L2-052` | `L1-010` | The API shall answer only a signed-in session, and a change only with the request token. |

## Diagrams

The context and the containers are those of [Manage thousands of sources](../manage-sources/README.md): the owner, the browser, the CLI, `Fonti.Api` and the catalog.

### Components

The component view shows the Tags screen, the two new routes and what they reach. The name rule is checked in the browser to give feedback while typing, and again in `TagCatalog`, which is the check that counts.

![C4 component view: manage tags](diagrams/c4-component.png)

### Class structure

The class diagram shows what the tag gained, the port's two new operations and the use cases.

![Class diagram: manage tags](diagrams/class-structure.png)

### Behaviour — create a tag

The sequence shows New tag from the first keystroke to the toast, with a duplicate name caught in the dialog.

![Sequence diagram: create a tag](diagrams/sequence-create-tag.png)

### Behaviour — rename a tag

The sequence shows a rename reaching every record and every saved view in one save.

![Sequence diagram: rename a tag](diagrams/sequence-rename-tag.png)
