---
name: Bug report
about: Report unexpected behaviour in a source, an adapter, a job or its JSON output.
labels: bug
---

<!--
This issue is public. Remove personal details, cookies, API keys and other secrets.
Do not paste scraped data that you are not allowed to share.
-->

## What happened?

<!-- Describe the task, the result you expected and what happened instead. -->

## Steps to reproduce

<!-- Start with the screen or command. Include the smallest example that shows the problem. -->

## Environment

<!--
Include the commit and operating system when relevant.
For a job, give the topic, the source and adapter, and whether it ran against a fixture or the live source.
-->

## Definition of done

<!-- Every software change follows docs/definition-of-done.md in this order. Mark UI-only steps N/A, with a reason, when nothing visible changes. -->

- [ ] Requirements added or updated in `docs/specs` with the engineering-requirements skill
- [ ] `docs/journeys.md` updated when work starts (journey, requirements, completion %)
- [ ] UI: designs confirmed in Magic Patterns before anything else starts (link them)
- [ ] UI: HTML mocks in `docs/mocks` match the Magic Patterns designs (writing-html-mocks skill)
- [ ] UI: design system updated with new or changed components (extracting-design-systems skill)
- [ ] Detailed design added or updated in `docs/detailed-designs` (writing-software-design-documents skill)
- [ ] Implemented with the implementing-incrementally skill using ATDD: a failing Playwright or backend acceptance test first, then the code
- [ ] Requirement statuses and `docs/journeys.md` completion updated at the end; CI passes
