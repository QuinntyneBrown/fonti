# Fonti mocks

Static HTML mocks of Fonti's local web interface (`fonti serve`): every page, dialog and notification, in every state, in light and dark, from 320 px phones to wide desktops. Open [index.html](index.html) from disk to browse them. Add `?theme=dark` to force the dark theme and `?chrome=0` to hide the mock bar and notes. Press `t` to switch themes.

## Layout: Oggio Admin

The layout follows Oggio Admin closely, as the owner asked. The shell, spacing, headings, filters, lists, drawers, dialogs and toasts are Oggio's own. Every mock links [the design system](../design-system/README.md): Oggio's tokens, `components.css` and `admin.css`, plus `fonti.css` for what Fonti adds.

- **From MD (768 px):** a side rail on the left with the wordmark and a "Local" flag, the seven sections, the appearance switch and the address Fonti listens on.
- **Below MD:** a header with the wordmark and a "Live" flag, and Oggio's bottom bar with Dashboard, Sources, Jobs, Campaigns and More (Tags, Profiles, Settings, appearance).
- **One source** opens in a drawer from the right, as Oggio's sources do, full screen on a phone.
- **Lists** are Oggio's source table: stacked rows on a phone, columns with labels from about 900 px of content width.

## Cast and catalog

Every mock tells one story. Today is Thu Dec 17, 2026, about 10:42 a.m. EST.

- **Profile:** `gta-pregnancy-early-years`, "Pregnancy and the early years in the GTA". 8 categories, 25 municipalities, automatic approval on.
- **Campaign 3:** started Mon Dec 15, 9:00 a.m., for 72 h. Step 412 of 1,184, now on Prenatal classes and workshops in Brampton. 233 candidates, 96 approved by rule, 21 awaiting review, 89 working adapters, 9,412 events written. 13,208 of 20,000 requests used today.
- **Catalog:** 148 sources: 89 approved, 7 needing attention, 21 awaiting review, 25 rejected, 6 retired. 1,284 events written today.
- **Sources:** `src_0001` Mississauga Library · events (RSS), `src_0002` Toronto Public Library · programs (JSON API), `src_0003` EarlyON Peel · calendar (generated adapter), `src_0004` Peel Public Health · prenatal classes (needs attention: returned no items), `src_0005` Trillium Health · prenatal classes (awaiting review), `src_0006` City of Mississauga · drop-in programs, `src_0007` Little Steps kids' consignment sale, `src_0008` GTA Baby & Kids Show (rejected: terms forbid it), `src_0009` Credit Valley stroller walks (needs attention: bot check), `src_0010` Brampton Library · events, `src_0011` Halton Region · breastfeeding clinics, `src_0012` York Region · childcare open houses (retired), `src_0013` OntarioKids events API (needs a key), `src_0014` Toronto Public Health · breastfeeding drop-ins.
- **Runs:** `run_4821` (Mississauga Library, 12 events written, 31 left out), `run_4822` and `run_4823` running, `run_4818` failed, `run_4816` nothing new, `run_4809` cancelled.
- Every site uses an `.example` address. Organisation names are illustrative.

<!-- coverage:start -->

Legend: ✅ mock exists · ➖ not applicable (reason in manifest) · ❌ missing

### Pages

| Screen | default | loading | empty | error | partial | no-results | searched | filtered | collection | no-match | widen | review | attention | long | edge | selected | all-matching | busy | partly-failed | grouped | dragging | dense | duplicates | running | failed | cancelled | nothing-new | starting | waiting | stopped | complete | offline | any | no-tags | picking | editing | editing-create | editing-invalid | editing-busy | editing-failed | editing-offline | editing-full | editing-leaving | editing-none | left | invalid | submitting | success | first-run | used | missing | Requirements |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Dashboard (`dashboard`) | [✅](pages/dashboard/default.html) | [✅](pages/dashboard/loading.html) | [✅](pages/dashboard/empty.html) | [✅](pages/dashboard/error.html) | [✅](pages/dashboard/partial.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-053`, `L2-045`, `L2-057`, `L2-058`, `L2-059` |
| Sources (`sources`) | [✅](pages/sources/default.html) | [✅](pages/sources/loading.html) | [✅](pages/sources/empty.html) | [✅](pages/sources/error.html) |  | [✅](pages/sources/no-results.html) | [✅](pages/sources/searched.html) | [✅](pages/sources/filtered.html) | [✅](pages/sources/collection.html) | [✅](pages/sources/no-match.html) | [✅](pages/sources/widen.html) | [✅](pages/sources/review.html) | [✅](pages/sources/attention.html) | [✅](pages/sources/long.html) | [✅](pages/sources/edge.html) | [✅](pages/sources/selected.html) | [✅](pages/sources/all-matching.html) | [✅](pages/sources/busy.html) | [✅](pages/sources/partly-failed.html) | [✅](pages/sources/grouped.html) | [✅](pages/sources/dragging.html) | [✅](pages/sources/dense.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-008`, `L2-055`, `L2-009`, `L2-035`, `L2-058`, `L2-063`, `L2-064`, `L2-065`, `L2-066`, `L2-067`, `L2-068`, `L2-069`, `L2-070`, `L2-071`, `L2-073`, `L2-074`, `L2-076` |
| Troubleshoot (`troubleshoot`) | [✅](pages/troubleshoot/default.html) | [✅](pages/troubleshoot/loading.html) | [✅](pages/troubleshoot/empty.html) | [✅](pages/troubleshoot/error.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-072`, `L2-035`, `L2-054`, `L2-055` |
| Compare sources (`compare`) | [✅](pages/compare/default.html) | [✅](pages/compare/loading.html) | [✅](pages/compare/empty.html) | [✅](pages/compare/error.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | [✅](pages/compare/duplicates.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-075`, `L2-064`, `L2-074`, `L2-010` |
| Jobs (`jobs`) | [✅](pages/jobs/default.html) | [✅](pages/jobs/loading.html) | [✅](pages/jobs/empty.html) | [✅](pages/jobs/error.html) |  | [✅](pages/jobs/no-results.html) |  | [✅](pages/jobs/filtered.html) |  |  |  |  |  | [✅](pages/jobs/long.html) |  |  |  |  |  |  |  |  |  | [✅](pages/jobs/running.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-054`, `L2-016`, `L2-036`, `L2-058` |
| Run (`run`) | [✅](pages/run/default.html) | [✅](pages/run/loading.html) | ➖ | [✅](pages/run/error.html) |  |  |  |  |  |  |  |  |  | [✅](pages/run/long.html) |  |  |  |  |  |  |  |  |  | [✅](pages/run/running.html) | [✅](pages/run/failed.html) | [✅](pages/run/cancelled.html) | [✅](pages/run/nothing-new.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-054`, `L2-020`, `L2-036`, `L2-049`, `L2-050`, `L2-034`, `L2-035` |
| Campaigns (`campaigns`) | [✅](pages/campaigns/default.html) | [✅](pages/campaigns/loading.html) | [✅](pages/campaigns/empty.html) | [✅](pages/campaigns/error.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-044`, `L2-045`, `L2-056` |
| Campaign (`campaign`) | [✅](pages/campaign/default.html) | [✅](pages/campaign/loading.html) | ➖ | [✅](pages/campaign/error.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | [✅](pages/campaign/starting.html) | [✅](pages/campaign/waiting.html) | [✅](pages/campaign/stopped.html) | [✅](pages/campaign/complete.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-044`, `L2-045`, `L2-046`, `L2-047`, `L2-056` |
| Find by tag (`tags`) | [✅](pages/tags/default.html) | [✅](pages/tags/loading.html) | [✅](pages/tags/empty.html) | [✅](pages/tags/error.html) |  | [✅](pages/tags/no-results.html) | [✅](pages/tags/searched.html) | [✅](pages/tags/filtered.html) |  | [✅](pages/tags/no-match.html) |  |  |  | [✅](pages/tags/long.html) | [✅](pages/tags/edge.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | [✅](pages/tags/offline.html) | [✅](pages/tags/any.html) | [✅](pages/tags/no-tags.html) | [✅](pages/tags/picking.html) | [✅](pages/tags/editing.html) | [✅](pages/tags/editing-create.html) | [✅](pages/tags/editing-invalid.html) | [✅](pages/tags/editing-busy.html) | [✅](pages/tags/editing-failed.html) | [✅](pages/tags/editing-offline.html) | [✅](pages/tags/editing-full.html) | [✅](pages/tags/editing-leaving.html) | [✅](pages/tags/editing-none.html) | [✅](pages/tags/left.html) |  |  |  |  |  |  | `L2-079`, `L2-080`, `L2-077`, `L2-074`, `L2-058`, `L2-059`, `L2-060` |
| Manage tags (`tags-manage`) | [✅](pages/tags-manage/default.html) | [✅](pages/tags-manage/loading.html) | [✅](pages/tags-manage/empty.html) | [✅](pages/tags-manage/error.html) |  | [✅](pages/tags-manage/no-results.html) | [✅](pages/tags-manage/searched.html) |  |  |  |  |  |  |  | [✅](pages/tags-manage/edge.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-078`, `L2-082`, `L2-077`, `L2-058`, `L2-059` |
| Profiles (`profiles`) | [✅](pages/profiles/default.html) | [✅](pages/profiles/loading.html) | [✅](pages/profiles/empty.html) | [✅](pages/profiles/error.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-038` |
| Profile (`profile`) | [✅](pages/profile/default.html) | [✅](pages/profile/loading.html) | ➖ | [✅](pages/profile/error.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | [✅](pages/profile/invalid.html) | [✅](pages/profile/submitting.html) | [✅](pages/profile/success.html) |  |  |  | `L2-038`, `L2-039`, `L2-040`, `L2-041`, `L2-042`, `L2-043`, `L2-048` |
| Settings (`settings`) | [✅](pages/settings/default.html) | [✅](pages/settings/loading.html) | ➖ | [✅](pages/settings/error.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | [✅](pages/settings/invalid.html) | [✅](pages/settings/submitting.html) | [✅](pages/settings/success.html) | [✅](pages/settings/first-run.html) |  |  | `L2-024`, `L2-046`, `L2-027`, `L2-031`, `L2-051` |
| Sign in (`sign-in`) | [✅](pages/sign-in/default.html) | ➖ | ➖ | [✅](pages/sign-in/error.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | [✅](pages/sign-in/used.html) | [✅](pages/sign-in/missing.html) | `L2-051`, `L2-052` |
| Wrong address (`forbidden`) | [✅](pages/forbidden/default.html) | ➖ | ➖ | ➖ |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-052` |
| Page not found (`not-found`) | [✅](pages/not-found/default.html) | ➖ | ➖ | ➖ |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-057` |
| Something went wrong (`server-error`) | [✅](pages/server-error/default.html) | ➖ | ➖ | ➖ |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-036` |

### Dialogs

| Screen | default | busy | invalid | loading | proposed | attention | no-adapter | rejected | retired | failed | forbids | success | empty | private | ready | unused | error | none | views | Requirements |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| One source (`source-drawer`) | [✅](dialogs/source-drawer/default.html) | [✅](dialogs/source-drawer/busy.html) | ➖ | [✅](dialogs/source-drawer/loading.html) | [✅](dialogs/source-drawer/proposed.html) | [✅](dialogs/source-drawer/attention.html) | [✅](dialogs/source-drawer/no-adapter.html) | [✅](dialogs/source-drawer/rejected.html) | [✅](dialogs/source-drawer/retired.html) | [✅](dialogs/source-drawer/failed.html) |  |  |  |  |  |  |  |  |  | `L2-055`, `L2-002`, `L2-035`, `L2-014`, `L2-013` |
| Approve source (`approve-source`) | [✅](dialogs/approve-source/default.html) | [✅](dialogs/approve-source/busy.html) | [✅](dialogs/approve-source/invalid.html) |  |  |  |  |  |  | [✅](dialogs/approve-source/failed.html) | [✅](dialogs/approve-source/forbids.html) |  |  |  |  |  |  |  |  | `L2-009`, `L2-010`, `L2-025` |
| Reject source (`reject-source`) | [✅](dialogs/reject-source/default.html) | [✅](dialogs/reject-source/busy.html) | [✅](dialogs/reject-source/invalid.html) |  |  |  |  |  |  | [✅](dialogs/reject-source/failed.html) |  |  |  |  |  |  |  |  |  | `L2-009` |
| Retire source (`retire-source`) | [✅](dialogs/retire-source/default.html) | [✅](dialogs/retire-source/busy.html) | ➖ |  |  |  |  |  |  | [✅](dialogs/retire-source/failed.html) |  |  |  |  |  |  |  |  |  | `L2-009` |
| Generate adapter (`generate-adapter`) | [✅](dialogs/generate-adapter/default.html) | [✅](dialogs/generate-adapter/busy.html) | ➖ |  |  |  |  |  |  | [✅](dialogs/generate-adapter/failed.html) |  | [✅](dialogs/generate-adapter/success.html) |  |  |  |  |  |  |  | `L2-013`, `L2-014`, `L2-030` |
| Schedule source (`schedule-source`) | [✅](dialogs/schedule-source/default.html) | [✅](dialogs/schedule-source/busy.html) | [✅](dialogs/schedule-source/invalid.html) |  |  |  |  |  |  | [✅](dialogs/schedule-source/failed.html) |  |  |  |  |  |  |  |  |  | `L2-018` |
| Run all due (`run-due`) | [✅](dialogs/run-due/default.html) | [✅](dialogs/run-due/busy.html) | ➖ |  |  |  |  |  |  | [✅](dialogs/run-due/failed.html) |  |  |  |  |  |  |  |  |  | `L2-016`, `L2-054` |
| Cancel run (`cancel-job`) | [✅](dialogs/cancel-job/default.html) | [✅](dialogs/cancel-job/busy.html) | ➖ |  |  |  |  |  |  | [✅](dialogs/cancel-job/failed.html) |  |  |  |  |  |  |  |  |  | `L2-054`, `L2-034` |
| Start a campaign (`start-campaign`) | [✅](dialogs/start-campaign/default.html) | [✅](dialogs/start-campaign/busy.html) | [✅](dialogs/start-campaign/invalid.html) |  |  |  |  |  |  | [✅](dialogs/start-campaign/failed.html) |  |  |  |  |  |  |  |  |  | `L2-044`, `L2-056` |
| Add a filter (`add-filter`) | [✅](dialogs/add-filter/default.html) | ➖ | ➖ |  |  |  |  |  |  |  |  |  | [✅](dialogs/add-filter/empty.html) |  |  |  |  |  |  | `L2-066` |
| Save this view (`save-view`) | [✅](dialogs/save-view/default.html) | ➖ | [✅](dialogs/save-view/invalid.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-069` |
| New collection (`new-collection`) | [✅](dialogs/new-collection/default.html) | ➖ | [✅](dialogs/new-collection/invalid.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-068` |
| Export sources (`export-sources`) | [✅](dialogs/export-sources/default.html) | ➖ | ➖ |  |  |  |  |  |  |  |  |  |  | [✅](dialogs/export-sources/private.html) |  |  |  |  |  | `L2-074`, `L2-070` |
| Keyboard shortcuts (`shortcuts`) | [✅](dialogs/shortcuts/default.html) | ➖ | ➖ |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-076` |
| Reject the selected sources (`bulk-reject`) | [✅](dialogs/bulk-reject/default.html) | ➖ | ➖ |  |  |  |  |  |  |  |  |  |  |  | [✅](dialogs/bulk-reject/ready.html) |  |  |  |  | `L2-070`, `L2-009` |
| Set the visibility of every match (`bulk-visibility`) | [✅](dialogs/bulk-visibility/default.html) | ➖ | ➖ |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-070`, `L2-074` |
| New tag (`new-tag`) | [✅](dialogs/new-tag/default.html) | [✅](dialogs/new-tag/busy.html) | [✅](dialogs/new-tag/invalid.html) |  |  |  |  |  |  | [✅](dialogs/new-tag/failed.html) |  |  |  |  |  |  |  |  |  | `L2-078`, `L2-063` |
| Rename or edit a tag (`edit-tag`) | [✅](dialogs/edit-tag/default.html) | [✅](dialogs/edit-tag/busy.html) | [✅](dialogs/edit-tag/invalid.html) |  |  |  |  |  |  | [✅](dialogs/edit-tag/failed.html) |  |  |  |  |  | [✅](dialogs/edit-tag/unused.html) |  |  |  | `L2-078`, `L2-063` |
| Merge tags (`merge-tag`) | [✅](dialogs/merge-tag/default.html) | [✅](dialogs/merge-tag/busy.html) | ➖ | [✅](dialogs/merge-tag/loading.html) |  |  |  |  |  | [✅](dialogs/merge-tag/failed.html) |  |  |  |  |  | [✅](dialogs/merge-tag/unused.html) | [✅](dialogs/merge-tag/error.html) | [✅](dialogs/merge-tag/none.html) |  | `L2-082`, `L2-077` |
| Delete a tag (`delete-tag`) | [✅](dialogs/delete-tag/default.html) | [✅](dialogs/delete-tag/busy.html) | ➖ | [✅](dialogs/delete-tag/loading.html) |  |  |  |  |  | [✅](dialogs/delete-tag/failed.html) |  |  |  |  |  | [✅](dialogs/delete-tag/unused.html) | [✅](dialogs/delete-tag/error.html) |  | [✅](dialogs/delete-tag/views.html) | `L2-082`, `L2-077`, `L2-069` |
| Stop campaign (`stop-campaign`) | [✅](dialogs/stop-campaign/default.html) | [✅](dialogs/stop-campaign/busy.html) | ➖ |  |  |  |  |  |  | [✅](dialogs/stop-campaign/failed.html) |  |  |  |  |  |  |  |  |  | `L2-044` |

### Notifications

| Screen | info | success | warning | danger | stacked | saved | merged | deleted | deleted-searched | Requirements |
|---|---|---|---|---|---|---|---|---|---|---|
| Job feedback (`job-toast`) | [✅](notifications/job-toast/info.html) | [✅](notifications/job-toast/success.html) | [✅](notifications/job-toast/warning.html) | [✅](notifications/job-toast/danger.html) | [✅](notifications/job-toast/stacked.html) |  |  |  |  | `L2-054`, `L2-057`, `L2-016` |
| Source feedback (`source-toast`) | [✅](notifications/source-toast/info.html) | [✅](notifications/source-toast/success.html) | [✅](notifications/source-toast/warning.html) | [✅](notifications/source-toast/danger.html) |  |  |  |  |  | `L2-009`, `L2-035`, `L2-018` |
| Campaign feedback (`campaign-toast`) | [✅](notifications/campaign-toast/info.html) | [✅](notifications/campaign-toast/success.html) | [✅](notifications/campaign-toast/warning.html) | [✅](notifications/campaign-toast/danger.html) |  |  |  |  |  | `L2-044`, `L2-045`, `L2-046` |
| Tag feedback (`tag-toast`) | ➖ | [✅](notifications/tag-toast/success.html) | ➖ | ➖ |  | [✅](notifications/tag-toast/saved.html) | [✅](notifications/tag-toast/merged.html) | [✅](notifications/tag-toast/deleted.html) | [✅](notifications/tag-toast/deleted-searched.html) | `L2-078`, `L2-082` |
| Connection (`connection-banner`) | [✅](notifications/connection-banner/info.html) | [✅](notifications/connection-banner/success.html) | [✅](notifications/connection-banner/warning.html) | [✅](notifications/connection-banner/danger.html) | ➖ |  |  |  |  | `L2-057`, `L2-051` |

<!-- coverage:end -->

## Open questions and assumptions

- **Magic Patterns covers the brand, not the screens.** The design [Fonti Brand](https://www.magicpatterns.com/os/x5xh1yNnzwQoHNnx86mf3S) sets the logo, colours, type and top bar. [design-parity.md](../design-parity.md) tracks them. The screens were drawn from the specs and Oggio Admin's layout, except the filter menus of Sources and Jobs, which follow the design [List Filters](https://www.magicpatterns.com/os/x5xh1yNnzwQoHNnx86mf3S?file=mqcSb6q9CdBoApi4ZS6jLU), and the source manager (the Sources states for a large catalog, Troubleshoot, Compare and their dialogs), which follows the design "Source Manager" with the differences in [design-parity.md](../design-parity.md#source-manager).
- **Layout change in the specs.** L2-055 and L2-058 first described a top navigation bar and a side panel. They now follow Oggio Admin: a side rail from MD, a bottom bar below it, and a drawer for one source.
- **Sign-in link.** A used link sends the owner back to the terminal to restart `fonti serve`. A command that prints a fresh link without a restart would be friendlier; it is not specified.
- **Brand colour.** Fonti uses its own palette from the design: ink on paper with a Spring accent, and Spring bright on night. The values are in [tokens.css](../design-system/tokens/tokens.css).
- **Model choice.** Settings lists Anthropic models as the language model. The specs say only that it is chosen in configuration.

## Checking and screenshots

```sh
python .claude/skills/writing-html-mocks/scripts/check_mocks.py docs/mocks --write
python .claude/skills/writing-html-mocks/scripts/screenshot_mocks.py docs/mocks
```

The first regenerates the gallery and the coverage section above and checks every file. The second writes screenshots at 360, 768 and 1280 px in both themes to `docs/mocks/.cache/` (never commit it).
