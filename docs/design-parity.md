# Design parity

How the mocks, the design system and the Angular components compare with the Magic Patterns design. The design is [Fonti Data Mining Hub](https://www.magicpatterns.com/os/x5xh1yNnzwQoHNnx86mf3S), design "Fonti Brand", screen "Wordmark & Logo". It is a brand sheet: it sets the logo, colours, type, top bar and terminal banner. It has no designs for the individual screens.

Mocks and components link the same files in [design-system](design-system/README.md), so a change there reaches all three.

## Status

| Part of the design | Where it lives | Status |
|---|---|---|
| Colour: Ink, Spring, Spring bright, Paper, Night | `tokens/tokens.css` | Matches |
| Mark, wordmark and lockups | `assets/fonti.css`, `fonti-logo` | Not yet |
| App icon and favicon | `src/frontend/projects/fonti/public` | Not yet |
| Type: Inter Tight, Inter, JetBrains Mono | `tokens/tokens.css`, `assets/fonts` | Not yet |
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

## Intentional differences

| Difference | Why |
|---|---|
| Extra steps the design does not name: sand, spring deep, control edges, subtle text, and the success, warning and danger colours | The mocks need quiet panels, hover states, 3:1 control edges and status colours. Each is derived from the design's palette and passes WCAG 2.2 AA |
