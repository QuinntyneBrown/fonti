# Contributing to Fonti

Thank you for helping improve Fonti. This guide explains how to propose a change and how contributions are licensed.

## Contents

- [Ways to contribute](#ways-to-contribute)
- [Before you start](#before-you-start)
- [How a change is made](#how-a-change-is-made)
- [Pull requests](#pull-requests)
- [Adding a source type or adapter](#adding-a-source-type-or-adapter)
- [Contribution licensing](#contribution-licensing)
- [Developer Certificate of Origin](#developer-certificate-of-origin)
- [Code of conduct](#code-of-conduct)

## Ways to contribute

- **Report a bug** with the [bug report template](.github/ISSUE_TEMPLATE/bug_report.md).
- **Suggest a feature** with the [feature request template](.github/ISSUE_TEMPLATE/feature_request.md).
- **Improve the documentation**, from the [requirements](docs/specs/) to the [mocks](docs/mocks/).
- **Write code**, such as a built-in adapter, a fix or a new screen.

Security problems are the exception. Never report them in a public issue: follow [SECURITY.md](SECURITY.md).

## Before you start

- Search the existing issues first. Comment on one before starting larger work, so that we can agree on the approach.
- Keep issues and pull requests public-safe. Use fictional examples, and leave out personal data, cookies, API keys and scraped content you aren't allowed to share.
- Respect the project's rules for collecting data. A change must not weaken robots.txt handling, rate limits, terms-of-use checks or local-only operation. It must never add a way around sign-ins, paywalls or bot checks.

## How a change is made

Every change that touches software follows the [definition of done](docs/definition-of-done.md), in order:

1. Add or update the requirements in [docs/specs](docs/specs/L1.md) (L1 and L2, with acceptance criteria).
2. Update the journeys when work starts.
3. For anything people can see: confirm the design, update the [HTML mocks](docs/mocks/), then update the design system.
4. Write or update the detailed design.
5. Implement in thin slices with acceptance test-driven development. Start each slice from a failing acceptance test that names the L2s it covers:

   ```text
   // Acceptance Test
   // Traces to: L2-012, L2-015, L2-020
   // Description: Run an RSS adapter against a recorded feed and write the JSON file
   ```

6. Close the loop: update the requirement statuses and the journeys, and make sure CI passes.

Adapters are tested against recorded fixtures, never against live sites in CI.

## Pull requests

- Branch from `main` and keep each pull request to one change.
- Run `node scripts/verify.mjs` before you push. [Verification](docs/verification.md) explains it and the rules for tests.
- Fill in the [pull request template](.github/pull_request_template.md), including its definition-of-done checklist. Mark a step N/A, with a reason, if it doesn't apply.
- Link the issue and the requirements the change implements.
- Sign off every commit (see the [Developer Certificate of Origin](#developer-certificate-of-origin)).
- A maintainer reviews every pull request. CI must pass before merging.

## Adding a source type or adapter

- Built-in adapters follow the adapter contract in [L2-011](docs/specs/L2.md). They make every request through Fonti's HTTP client, return items one at a time, and give each item a key that stays the same across runs.
- Include a recorded fixture with credentials removed, the expected items, and a test that runs offline.
- Map items to Oggio's event fields only from what the source states. Never invent a value.

## Contribution licensing

Fonti is licensed under the [MIT License](LICENSE). By contributing, you agree to license your contribution under the same terms: **inbound = outbound**. You keep the copyright in your contribution. No separate contributor license agreement is required; the Developer Certificate of Origin sign-off below records your agreement.

Only contribute work that you have the right to submit. If your employer has rights to your work, make sure you are allowed to contribute it.

## Developer Certificate of Origin

Every commit must carry a `Signed-off-by` line. It certifies that you wrote the change, or otherwise have the right to submit it under the project's license, as described in the [Developer Certificate of Origin 1.1](https://developercertificate.org/).

Add the line with `-s`:

```sh
git commit -s -m "Add the CSV adapter's key column option"
```

which appends:

```text
Signed-off-by: Your Name <your.address@example.com>
```

Use your real name and an email address you can be reached at. A pull request with unsigned commits can't be merged. To sign off commits you've already made, run `git rebase --signoff main` and force-push your branch.

## Code of conduct

Everyone taking part in this project agrees to follow the [code of conduct](CODE_OF_CONDUCT.md).
