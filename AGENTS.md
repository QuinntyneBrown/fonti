# Fonti

Fonti finds data sources for a topic: feeds, APIs, endpoints and websites that can be scraped for local use. It stores them in a catalog database. Each source has an adapter that runs a job against it and writes a JSON file that can be imported into a database.

*Fonti* means "sources" in Italian.

## Definition of done

Every issue that changes software must meet the [definition of done](docs/definition-of-done.md) in order. Update the requirements, then the journeys. For UI work, confirm the Magic Patterns designs, then the HTML mocks, then the design system. Then write the detailed design. Implement with ATDD, starting from a failing Playwright or backend acceptance test.

## Testing rules

- The design system does not follow TDD and has no unit tests. This covers [`docs/design-system`](docs/design-system/README.md) and any component library built from it.
