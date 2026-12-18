# @fonti/tags

Part of the Fonti Angular workspace. See [AGENTS.md](../../../../../AGENTS.md) for the rules: feature libraries import only `@fonti/api` and `@fonti/components`, never each other.

## What is in it

The Tags screen (L2-078, L2-079): `TagsPage` with its two tabs, **Find by tag** and **Manage tags**, and the tag dialog.

| File | What it is |
|---|---|
| `tag-filter.ts` | `TagFilter`: the tags a record must have, the tags to leave out and the match, as plain data, with the functions that change and read it |
| `finder-state.ts` | `FinderState`: the filter, the text, the record types and the page as signals, kept in the address. `TagsPage` provides it |
| `tag-picker.ts` | `fn-tag-picker`: the box, the chosen tags and the list of tags to add. It takes a `TagFilter` and emits the changed one |
| `record-list.ts` | `fn-record-list`: sources, job runs and campaigns in one list. A template inside the element is rendered beside each row, with the row's record |
| `record-words.ts` | A record's status in words, its context line and where it opens |
| `find-by-tag.ts` | The first tab: it shows the finder state, asks `TaggedApi` when it, a tag or the catalog changes, and tells the result's states apart |
| `manage-tags.ts`, `tag-dialog.ts` | The second tab and the dialog that creates and edits a tag |

Something else that says what to search for sets the signals of `FinderState`, or builds a `TaggedSearch` for `TaggedApi.find`. After a tag is merged or deleted, reloading the page's tags is enough: Find by tag drops a chosen tag that is gone and searches again.
