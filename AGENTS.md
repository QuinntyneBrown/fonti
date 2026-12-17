# Fonti

Fonti is a local-only data mining tool. An AI agent finds data sources for a topic (feeds, APIs, endpoints and websites that can be scraped) and stores them in a catalog. Each source has an adapter that runs as a job and writes a JSON file in Oggio's event import format. The first topic is events for people who are pregnant and new parents in the GTA. `fonti serve` opens a simple local web interface for sources, jobs and campaigns.

*Fonti* means "sources" in Italian.

## Definition of done

Every issue that changes software must meet the [definition of done](docs/definition-of-done.md) in order. Update the requirements, then the journeys. For UI work, confirm the Magic Patterns designs, then the HTML mocks, then the design system. Then write the detailed design. Implement with ATDD, starting from a failing Playwright or backend acceptance test.

## Testing rules

- The design system does not follow TDD and has no unit tests. This covers [`docs/design-system`](docs/design-system/README.md) and any component library built from it.
