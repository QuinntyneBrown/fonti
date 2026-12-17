# Fonti implementation plan

The whole of Fonti, backend and frontend, in 29 slices of at most 4 effort days, 91 days for one intermediate developer. Each slice is built with ATDD: its acceptance tests are written first and must fail, then the code makes them pass. Each slice is a GitHub issue with its scope, requirements, design, mocks, tests and [definition of done](definition-of-done.md). Tracker: [#38](https://github.com/QuinntyneBrown/fonti/issues/38).

## Epics

| Epic | Issue | Slices | Effort (days) |
|---|---|---:|---:|
| A: Foundation | [#1](https://github.com/QuinntyneBrown/fonti/issues/1) | 4 | 13 |
| B: Profiles | [#2](https://github.com/QuinntyneBrown/fonti/issues/2) | 1 | 3 |
| C: Catalog and discovery | [#3](https://github.com/QuinntyneBrown/fonti/issues/3) | 4 | 12 |
| D: Collection | [#4](https://github.com/QuinntyneBrown/fonti/issues/4) | 8 | 24 |
| E: Import | [#5](https://github.com/QuinntyneBrown/fonti/issues/5) | 1 | 3 |
| F: Campaigns | [#6](https://github.com/QuinntyneBrown/fonti/issues/6) | 2 | 7 |
| G: Web interface | [#7](https://github.com/QuinntyneBrown/fonti/issues/7) | 7 | 24 |
| H: Command line and quality | [#8](https://github.com/QuinntyneBrown/fonti/issues/8) | 2 | 5 |

## Slices, in order

| # | Slice | Epic | Issue | Effort (days) | Depends on | Requirements |
|---:|---|---|---|---:|---|---|
| 01 | Workspace, CI and the fonti command | A | [#9](https://github.com/QuinntyneBrown/fonti/issues/9) | 3 | — | L2-037, L2-005 |
| 02 | Catalog database, data folder and configuration | A | [#10](https://github.com/QuinntyneBrown/fonti/issues/10) | 3 | 01 | L2-005, L2-024, L2-031, L2-061 |
| 03 | Polite HTTP client | A | [#11](https://github.com/QuinntyneBrown/fonti/issues/11) | 4 | 02 | L2-023, L2-024, L2-026, L2-028, L2-029, L2-033 |
| 04 | Run records, logs and secret masking | A | [#12](https://github.com/QuinntyneBrown/fonti/issues/12) | 3 | 02 | L2-036, L2-031 |
| 05 | Topic profiles and the GTA pregnancy profile | B | [#13](https://github.com/QuinntyneBrown/fonti/issues/13) | 3 | 02 | L2-038, L2-040, L2-041, L2-042, L2-043 |
| 06 | Sources in the catalog: topics, duplicates, listing | C | [#14](https://github.com/QuinntyneBrown/fonti/issues/14) | 3 | 02 | L2-006, L2-007, L2-008 |
| 07 | Discovery agent | C | [#15](https://github.com/QuinntyneBrown/fonti/issues/15) | 4 | 03, 06 | L2-001, L2-002, L2-003, L2-004, L2-027, L2-028 |
| 08 | Approve, reject and retire sources | C | [#16](https://github.com/QuinntyneBrown/fonti/issues/16) | 3 | 06 | L2-009, L2-010, L2-025 |
| 09 | Automatic approval by rule | C | [#17](https://github.com/QuinntyneBrown/fonti/issues/17) | 2 | 07, 08 | L2-048 |
| 10 | Adapter contract, feed adapters and fixtures | D | [#18](https://github.com/QuinntyneBrown/fonti/issues/18) | 3 | 03, 08 | L2-011, L2-012, L2-014 |
| 11 | JSON API, CSV and sitemap adapters | D | [#19](https://github.com/QuinntyneBrown/fonti/issues/19) | 3 | 10 | L2-012 |
| 12 | Generated adapters with safety checks | D | [#20](https://github.com/QuinntyneBrown/fonti/issues/20) | 4 | 07, 10 | L2-013, L2-030 |
| 13 | Run a job and write its file | D | [#21](https://github.com/QuinntyneBrown/fonti/issues/21) | 3 | 10 | L2-015, L2-034 |
| 14 | Oggio's event format, mapping and filtering | D | [#22](https://github.com/QuinntyneBrown/fonti/issues/22) | 3 | 05, 13 | L2-020, L2-039, L2-040, L2-042, L2-049, L2-050 |
| 15 | Incremental fetching and repeatable jobs | D | [#23](https://github.com/QuinntyneBrown/fonti/issues/23) | 3 | 14 | L2-017, L2-019 |
| 16 | Batches, schedules and the worker | D | [#24](https://github.com/QuinntyneBrown/fonti/issues/24) | 3 | 13 | L2-016, L2-018 |
| 17 | Source health | D | [#25](https://github.com/QuinntyneBrown/fonti/issues/25) | 2 | 16 | L2-035 |
| 18 | Import events into a database | E | [#26](https://github.com/QuinntyneBrown/fonti/issues/26) | 3 | 14 | L2-021, L2-022 |
| 19 | Campaign plan, checkpoints and resume | F | [#27](https://github.com/QuinntyneBrown/fonti/issues/27) | 4 | 05, 07 | L2-044, L2-045 |
| 20 | Campaign budgets and pipeline | F | [#28](https://github.com/QuinntyneBrown/fonti/issues/28) | 3 | 09, 12, 16, 19 | L2-046, L2-047 |
| 21 | fonti serve, sign-in link and the app shell | G | [#29](https://github.com/QuinntyneBrown/fonti/issues/29) | 4 | 01, 02 | L2-051, L2-052, L2-027, L2-058 |
| 22 | Live updates and the dashboard | G | [#30](https://github.com/QuinntyneBrown/fonti/issues/30) | 3 | 16, 21 | L2-053, L2-057 |
| 23 | Sources screen and the source drawer | G | [#31](https://github.com/QuinntyneBrown/fonti/issues/31) | 4 | 06, 17, 21 | L2-055, L2-008, L2-035 |
| 24 | Source actions in the interface | G | [#32](https://github.com/QuinntyneBrown/fonti/issues/32) | 3 | 08, 12, 23 | L2-055, L2-009, L2-013, L2-014, L2-018, L2-025 |
| 25 | Jobs screen and run detail | G | [#33](https://github.com/QuinntyneBrown/fonti/issues/33) | 4 | 16, 22 | L2-054, L2-016, L2-034, L2-050 |
| 26 | Campaigns screens | G | [#34](https://github.com/QuinntyneBrown/fonti/issues/34) | 3 | 20, 22 | L2-056, L2-044, L2-045, L2-046 |
| 27 | Profiles and settings screens | G | [#35](https://github.com/QuinntyneBrown/fonti/issues/35) | 3 | 09, 21 | L2-038, L2-048, L2-024, L2-046 |
| 28 | Command-line output, help and exit codes | H | [#36](https://github.com/QuinntyneBrown/fonti/issues/36) | 2 | 16, 18 | L2-037 |
| 29 | Accessibility, responsive layout and performance | H | [#37](https://github.com/QuinntyneBrown/fonti/issues/37) | 3 | 24, 25, 26, 27 | L2-058, L2-059, L2-060, L2-032 |
