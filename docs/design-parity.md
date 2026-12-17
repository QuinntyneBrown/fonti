# Design parity

How the mocks, the design system and the Angular components compare with the Magic Patterns design. The design is [Fonti Data Mining Hub](https://www.magicpatterns.com/os/x5xh1yNnzwQoHNnx86mf3S), design "Fonti Brand", screen "Wordmark & Logo". It is a brand sheet: it sets the logo, colours, type, top bar and terminal banner. It has no designs for the individual screens.

Mocks and components link the same files in [design-system](design-system/README.md), so a change there reaches all three.

## Status

| Part of the design | Where it lives | Status |
|---|---|---|
| Colour: Ink, Spring, Spring bright, Paper, Night | `tokens/tokens.css` | Matches |
| Mark, wordmark and lockups (horizontal, stacked, one colour) | `.mark` and `.wordmark` in `assets/components.css`, `fonti-logo`, `fonti-mark` | Matches |
| App icon and favicon | `assets/app-icon.svg`, `src/frontend/projects/fonti/public` | Matches |
| Type: Inter Tight, Inter, JetBrains Mono | `tokens/tokens.css`, `assets/fonts` | Matches |
| Top bar and connection indicator | `app-shell`, `server-line` | Not yet |
| Terminal banner of `fonti serve` | `Fonti.Cli` | Not yet: `fonti serve` is not built |

## Colour

| Design | Value | Tokens | Used for |
|---|---|---|---|
| Ink | `#12201E` | `--palette-ink` | Text, wordmark, mark strokes |
| Ink soft | `#2A3936` | `--palette-ink-hover` | Hovered ink |
| Muted | `#5D6B68` | `--palette-ink-soft` | Secondary text |
| Spring | `#0E7C70` | `--palette-spring` | Primary actions, the record square |
| Spring soft | `#D7EDE8` | `--palette-spring-wash` | Accent washes |
| Spring bright | `#3FC2AE` | `--palette-spring-bright` | The accent on dark, the connection dot |
| Paper | `#F6F5F0` | `--palette-paper` | Light background |
| Surface | `#FFFFFF` | `--palette-card` | Cards and inputs |
| Line | `#E2E0D8` | `--palette-line` | Dividers |
| Night | `#0C1514` | `--palette-night-900` | Dark background, app icon |
| Night raised, line, muted | `#15211F`, `#24332F`, `#93A39F` | `--palette-night-800`, `-line`, `-muted` | Dark cards, dividers, secondary text |

## Logo

| Design | Implementation |
|---|---|
| Mark on a 32-unit grid, 3-unit round strokes, 9 × 7.5 record with a 2-unit radius | The same path and rectangle in `.mark` |
| Wordmark at 0.9 of the mark, gap 0.32, tracking −4.5%, a record as the dot of the i | `.wordmark`, where the font size is the height of the mark |
| Stacked: letters at 0.72, gap 0.28 | `.wordmark--stacked` |
| One colour | `.wordmark--mono` |
| 24px mark in the app | `--font-size-wordmark`, in the side rail and the phone header |
| Night tile with a 24% corner radius and the mark at 62% | `assets/app-icon.svg`, `favicon.svg`, `favicon.ico` at 16, 32 and 48px |

## Type

| Design | Tokens | Used for |
|---|---|---|
| Inter Tight, semibold, −2.5% on headings, −4.5% on the wordmark | `--font-family-brand`, `--letter-spacing-tight`, `--letter-spacing-brand` | Wordmark, headings, large numbers |
| Inter, regular and medium | `--font-family-sans` | Interface and body text |
| JetBrains Mono | `--font-family-mono`, `.mono` | Hosts, run and source IDs, logs, JSON |

## Intentional differences

| Difference | Why |
|---|---|
| A “Local” flag beside the logo in the shell, not in the design | It says that the tool runs only on this computer |
| The sheet’s caption says “−4.5% tracking” for headings too, but its headings are drawn at −2.5% | The implementation follows what is drawn |
| Extra steps the design does not name: sand, spring deep, control edges, subtle text, and the success, warning and danger colours | The mocks need quiet panels, hover states, 3:1 control edges and status colours. Each is derived from the design's palette and passes WCAG 2.2 AA |
